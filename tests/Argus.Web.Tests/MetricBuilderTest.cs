using System.ComponentModel.DataAnnotations;
using Argus.Web.Data;
using Argus.Web.Data.Entities;
using Argus.Web.Data.Seeding;
using Argus.Web.Repositories;
using Argus.Web.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Argus.Web.Tests;

/// <summary>The metric builder's create, edit and delete, and its server-side checks, on the in-memory SQLite database.</summary>
public class MetricBuilderTests : IAsyncLifetime
{
    private const int Agora = 1, Demo = 2; // the seeded client apps

    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private ArgusDbContext _db = null!;
    private MetricService _service = null!;

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();
        _db = new ArgusDbContext(new DbContextOptionsBuilder<ArgusDbContext>().UseSqlite(_connection).Options);
        await _db.Database.EnsureCreatedAsync(); // seeds agora and demo
        _service = new MetricService(new MetricRepository(_db));

        // Agora has sent likes and posts; the demo client has sent orders.
        _db.DataPoints.AddRange(
            new DataPoint { ClientAppId = Agora, Name = "post.liked", Value = 1, TimestampUtc = DateTime.UtcNow },
            new DataPoint { ClientAppId = Agora, Name = "post.liked", Value = 1, TimestampUtc = DateTime.UtcNow },
            new DataPoint { ClientAppId = Agora, Name = "Post.Added", Value = 1, TimestampUtc = DateTime.UtcNow },
            new DataPoint { ClientAppId = Demo, Name = "order.placed", Value = 25, TimestampUtc = DateTime.UtcNow });
        await _db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    private static MetricDefinitionForm Form(string name = "Likes per forum", string source = "post.liked") => new()
    {
        Name = name,
        Source = source,
        Aggregation = MetricAggregation.Count,
        Bucket = TimeBucket.Hour,
        GroupBy = MetricGroupBy.Dimension,
        Chart = ChartType.Bar,
        AlertAbove = 50,
    };

    [Fact]
    public async Task Sources_are_the_distinct_names_this_client_sent()
    {
        Assert.Equal(["Post.Added", "post.liked"], await _service.GetSourcesAsync(Agora)); // once each, A to Z
        Assert.Equal(["order.placed"], await _service.GetSourcesAsync(Demo));
    }

    [Fact]
    public async Task Create_edit_and_delete_a_chart()
    {
        var created = await _service.CreateAsync(Agora, Form(name: "  Likes per forum  "));
        var stored = await _db.MetricDefinitions.AsNoTracking().SingleAsync(metric => metric.Id == created.Id);
        Assert.Equal(("Likes per forum", "post.liked", MetricAggregation.Count, TimeBucket.Hour, MetricGroupBy.Dimension, ChartType.Bar, 50m),
            (stored.Name, stored.Source, stored.Aggregation, stored.Bucket, stored.GroupBy, stored.Chart, stored.AlertAbove));

        var edited = Form(name: "Posts per day", source: "Post.Added");
        edited.Bucket = TimeBucket.Day;
        edited.AlertAbove = null;
        Assert.True(await _service.UpdateAsync(created.Id, edited));
        stored = await _db.MetricDefinitions.AsNoTracking().SingleAsync(metric => metric.Id == created.Id);
        Assert.Equal(("Posts per day", "Post.Added", TimeBucket.Day, (decimal?)null), (stored.Name, stored.Source, stored.Bucket, stored.AlertAbove));

        Assert.True(await _service.DeleteAsync(created.Id));
        Assert.False(await _db.MetricDefinitions.AnyAsync(metric => metric.Id == created.Id));
        Assert.False(await _service.UpdateAsync(created.Id, edited)); // gone
        Assert.False(await _service.DeleteAsync(created.Id));
    }

    [Fact]
    public async Task Data_the_client_never_sent_is_refused()
    {
        var ex = await Assert.ThrowsAsync<ValidationException>(() => _service.CreateAsync(Agora, Form(source: "order.placed"))); // the demo client's data
        Assert.Equal(nameof(MetricDefinitionForm.Source), ex.ValidationResult.MemberNames.Single());
    }

    [Fact]
    public async Task A_chart_keeps_its_data_even_before_any_has_arrived()
    {
        await new MetricSeeder(_db).SeedAsync(); // "Pro revenue per week" uses subscription.purchased, which Agora hasn't sent yet
        var revenue = await _db.MetricDefinitions.SingleAsync(metric => metric.Name == "Pro revenue per week");

        var form = Form(name: revenue.Name, source: revenue.Source);
        form.Bucket = TimeBucket.Day;
        Assert.True(await _service.UpdateAsync(revenue.Id, form));
    }

    [Fact]
    public async Task Names_are_unique_per_client()
    {
        await _service.CreateAsync(Agora, Form(name: "Likes"));
        await _service.CreateAsync(Demo, Form(name: "Likes", source: "order.placed")); // another client may use the same name

        var ex = await Assert.ThrowsAsync<ValidationException>(() => _service.CreateAsync(Agora, Form(name: " Likes ")));
        Assert.Equal(nameof(MetricDefinitionForm.Name), ex.ValidationResult.MemberNames.Single());
    }

    [Theory]
    [InlineData("aggregation")]
    [InlineData("bucket")]
    [InlineData("groupBy")]
    [InlineData("chart")]
    [InlineData("alert")]
    [InlineData("name")]
    public async Task Every_field_is_checked_on_the_server(string field)
    {
        var form = Form();
        switch (field)
        {
            case "aggregation": form.Aggregation = (MetricAggregation)99; break; // what a forged "Aggregation=99" binds to
            case "bucket": form.Bucket = (TimeBucket)99; break;
            case "groupBy": form.GroupBy = (MetricGroupBy)99; break;
            case "chart": form.Chart = (ChartType)99; break;
            case "alert": form.AlertAbove = 1e15m; break;
            case "name": form.Name = new string('x', 101); break;
        }

        await Assert.ThrowsAsync<ValidationException>(() => _service.CreateAsync(Agora, form));
        Assert.False(await _db.MetricDefinitions.AnyAsync());
    }
}