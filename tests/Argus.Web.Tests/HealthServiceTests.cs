using Argus.Contracts;
using Argus.Contracts.Analytics;
using Argus.Contracts.Health;
using Argus.Contracts.Outbound;
using Argus.Web.Data;
using Argus.Web.Data.Entities;
using Argus.Web.Data.Seeding;
using Argus.Web.Repositories;
using Argus.Web.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;

namespace Argus.Web.Tests;

public class HealthServiceTests : IAsyncLifetime
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private ArgusDbContext _db = null!;
    private HealthService _service = null!;
    private readonly FakeClientNotifier _notifier = new();
    private readonly FakeStatusBoardNotifier _board = new();

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();
        _db = new ArgusDbContext(new DbContextOptionsBuilder<ArgusDbContext>().UseSqlite(_connection).Options);
        await _db.Database.EnsureCreatedAsync(); // seeds agora and demo
        _service = new HealthService(new ClientAppRepository(_db), new HealthRepository(_db), new IncidentRepository(_db), _notifier, _board, NullLogger<HealthService>.Instance);
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task Heartbeat_marks_the_client_healthy_and_stores_its_numbers()
    {
        await _service.ProcessAsync(new Heartbeat
        {
            ClientId = "agora",
            Requests = 40,
            Errors = 1,
            AvgResponseMs = 40,
            MemoryMb = 180,
            UptimeSec = 60,
            DbHealthy = true,
            DbResponseMs = 3,
            Gauges = new() { ["reports.pending"] = 4 },
        });

        var agora = await _db.ClientApps.SingleAsync(app => app.ClientId == "agora");
        Assert.Equal(HealthStatus.Healthy, agora.Health);
        Assert.NotNull(agora.LastHeartbeatAtUtc);

        var points = await _db.DataPoints.ToDictionaryAsync(point => point.Name, point => point.Value);
        Assert.Equal(40, points["sys.requests"]);
        Assert.Equal(1, points["sys.db_healthy"]);
        Assert.Equal(4, points["reports.pending"]);
        Assert.Equal(8, points.Count);
    }

    [Fact]
    public async Task Start_and_stop_are_recorded()
    {
        await _service.ProcessAsync(new ClientStarted { ClientId = "agora", Version = "1.2.0" });
        var agora = await _db.ClientApps.SingleAsync(app => app.ClientId == "agora");
        Assert.Equal((HealthStatus.Healthy, "1.2.0"), (agora.Health, agora.Version));
        Assert.NotNull(agora.LastHeartbeatAtUtc);

        await _service.ProcessAsync(new ClientStopping { ClientId = "agora" });
        Assert.Equal(HealthStatus.Stopped, agora.Health);
    }

    [Fact]
    public async Task Error_report_becomes_an_error_event()
    {
        await _service.ProcessAsync(new ErrorReported
        {
            ClientId = "agora",
            Message = new string('x', 3000),
            ExceptionType = "System.InvalidOperationException",
            Path = "/forums/3",
        });

        var error = await _db.ErrorEvents.SingleAsync();
        Assert.Equal(2000, error.Message.Length); // cut to the column's size
        Assert.Equal("/forums/3", error.Path);
    }

    [Theory]
    [InlineData("ghost")] // not registered
    [InlineData("demo")]  // suspended below
    public async Task Unknown_or_suspended_client_is_ignored(string clientId)
    {
        (await _db.ClientApps.SingleAsync(app => app.ClientId == "demo")).IsSuspended = true;
        await _db.SaveChangesAsync();

        await _service.ProcessAsync(new Heartbeat { ClientId = clientId });
        await _service.ProcessAsync(new ErrorReported { ClientId = clientId, Message = "boom", ExceptionType = "X" });

        Assert.Empty(await _db.DataPoints.ToListAsync());
        Assert.Empty(await _db.ErrorEvents.ToListAsync());
        Assert.Empty(await _db.ProcessedMessages.ToListAsync());
    }

    [Fact]
    public async Task The_same_message_twice_is_stored_once()
    {
        var error = new ErrorReported { ClientId = "agora", Message = "boom", ExceptionType = "X" };

        await _service.ProcessAsync(error);
        await _service.ProcessAsync(error); // RabbitMQ redelivered it

        Assert.Single(await _db.ErrorEvents.ToListAsync());
        Assert.Single(await _db.ProcessedMessages.ToListAsync());
    }


    [Theory]
    [InlineData(29, HealthStatus.Healthy)] // still within agora's 30 s timeout
    [InlineData(31, HealthStatus.Down)]    // silent too long: crashed or killed
    public async Task Watchdog_marks_a_silent_client_down(int secondsLater, HealthStatus expected)
    {
        await _service.ProcessAsync(new Heartbeat { ClientId = "agora" });
        var agora = await _db.ClientApps.SingleAsync(app => app.ClientId == "agora");

        await _service.MarkSilentClientsDownAsync(agora.LastHeartbeatAtUtc!.Value.AddSeconds(secondsLater));

        Assert.Equal(expected, agora.Health);
    }

    [Fact]
    public async Task Watchdog_leaves_stopped_and_never_seen_clients_alone()
    {
        await _service.ProcessAsync(new ClientStarted { ClientId = "agora", Version = "1.0.0" });
        await _service.ProcessAsync(new ClientStopping { ClientId = "agora" });

        await _service.MarkSilentClientsDownAsync(DateTime.UtcNow.AddHours(1));

        var health = await _db.ClientApps.ToDictionaryAsync(app => app.ClientId, app => app.Health);
        Assert.Equal(HealthStatus.Stopped, health["agora"]); // said goodbye, so no Down
        Assert.Equal(HealthStatus.Unknown, health["demo"]);  // never heard from
    }

    [Fact]
    public async Task A_heartbeat_after_down_makes_the_client_healthy_again()
    {
        await _service.ProcessAsync(new Heartbeat { ClientId = "agora" });
        await _service.MarkSilentClientsDownAsync(DateTime.UtcNow.AddMinutes(1));
        var agora = await _db.ClientApps.SingleAsync(app => app.ClientId == "agora");
        Assert.Equal(HealthStatus.Down, agora.Health);

        await _service.ProcessAsync(new Heartbeat { ClientId = "agora" });

        Assert.Equal(HealthStatus.Healthy, agora.Health);
    }


    [Fact]
    public async Task Latest_heartbeat_numbers_are_returned_for_the_status_board()
    {
        Assert.Empty(await _service.GetLatestHeartbeatAsync(1)); // agora (Id 1) hasn't sent anything yet

        await _service.ProcessAsync(new Heartbeat { ClientId = "agora", MemoryMb = 100, OccurredAt = DateTimeOffset.UtcNow.AddSeconds(-10) });
        await _service.ProcessAsync(new Heartbeat
        {
            ClientId = "agora",
            MemoryMb = 180,
            DbHealthy = true,
            Gauges = new() { ["reports.pending"] = 4 },
        });

        var latest = await _service.GetLatestHeartbeatAsync(1);
        Assert.Equal(180, latest["sys.memory_mb"]);              // the newer heartbeat wins
        Assert.Equal(1, latest["sys.db_healthy"]);
        Assert.False(latest.ContainsKey("reports.pending"));     // gauges aren't board numbers
        Assert.Empty(await _service.GetLatestHeartbeatAsync(2)); // demo's numbers stay separate
    }


    [Theory]
    [InlineData(800, 0, 0)] // slow database: agora's limit is 500 ms
    [InlineData(10, 20, 2)] // 10% errors: agora's limit is 5%
    public async Task Slow_database_or_high_error_rate_is_degraded_and_opens_an_incident(double dbMs, int requests, int errors)
    {
        await _service.ProcessAsync(new Heartbeat { ClientId = "agora", DbHealthy = true, DbResponseMs = 3 });
        await _service.ProcessAsync(new Heartbeat { ClientId = "agora", DbHealthy = true, DbResponseMs = dbMs, Requests = requests, Errors = errors });

        var agora = await _db.ClientApps.SingleAsync(app => app.ClientId == "agora");
        Assert.Equal(HealthStatus.Degraded, agora.Health);
        var incident = await _db.Incidents.SingleAsync();
        Assert.Equal((IncidentStatus.Open, HealthStatus.Degraded), (incident.Status, incident.Cause));
    }

    [Fact]
    public async Task Recovery_closes_the_incident_and_degraded_then_down_keeps_one()
    {
        await _service.ProcessAsync(new Heartbeat { ClientId = "agora", DbHealthy = false });
        await _service.MarkSilentClientsDownAsync(DateTime.UtcNow.AddMinutes(1)); // Degraded → Down: same outage

        var incident = await _db.Incidents.SingleAsync();
        Assert.Equal("Database check failed", incident.Reason);

        await _service.ProcessAsync(new ClientStarted { ClientId = "agora", Version = "1.0.0" }); // restarted → Healthy

        Assert.Equal(IncidentStatus.Resolved, incident.Status);
        Assert.NotNull(incident.ResolvedAtUtc);
    }

    [Fact]
    public async Task Down_opens_an_incident_but_stopped_never_does()
    {
        await _service.ProcessAsync(new Heartbeat { ClientId = "agora" });
        await _service.ProcessAsync(new ClientStopping { ClientId = "agora" });
        await _service.MarkSilentClientsDownAsync(DateTime.UtcNow.AddHours(1));
        Assert.Empty(await _db.Incidents.ToListAsync());

        await _service.ProcessAsync(new ClientStarted { ClientId = "agora", Version = "1.0.0" });
        await _service.MarkSilentClientsDownAsync(DateTime.UtcNow.AddHours(1)); // crashed this time

        var incident = await _db.Incidents.SingleAsync();
        Assert.Equal(HealthStatus.Down, incident.Cause);
        Assert.Equal("No heartbeat for over 30 s", incident.Reason);
    }


    [Fact]
    public async Task Activity_becomes_a_data_point()
    {
        var occurred = DateTimeOffset.UtcNow.AddSeconds(-5);
        await _service.ProcessAsync(new ActivityRecorded
        {
            ClientId = "agora",
            EventType = "post.liked",
            Dimension = "Crypto Deals",
            TargetId = "42",
            TargetLabel = "First post",
            ActorId = "user-7",
            OccurredAt = occurred,
        });

        var point = await _db.DataPoints.SingleAsync();
        Assert.Equal(("post.liked", 1m, "Crypto Deals", "42", "First post", "user-7"),
            (point.Name, point.Value, point.Dimension, point.TargetId, point.TargetLabel, point.ActorId));
        Assert.Equal(occurred.UtcDateTime, point.TimestampUtc); // when it happened in the client
    }

    [Theory]
    [InlineData("sys.errors")] // reserved for heartbeat numbers
    [InlineData(" ")]
    public async Task Activity_with_an_invalid_name_is_dropped(string eventType)
    {
        await _service.ProcessAsync(new ActivityRecorded { ClientId = "agora", EventType = eventType });

        Assert.Empty(await _db.DataPoints.ToListAsync());
        Assert.Single(await _db.ProcessedMessages.ToListAsync()); // acked, not retried
    }


    [Fact]
    public async Task Every_status_change_is_sent_to_the_client_with_its_incident()
    {
        await _service.ProcessAsync(new Heartbeat { ClientId = "agora" });
        await _service.ProcessAsync(new Heartbeat { ClientId = "agora" }); // still Healthy: nothing new to tell
        await _service.MarkSilentClientsDownAsync(DateTime.UtcNow.AddMinutes(1));

        var changes = _notifier.Sent.Select(sent => (sent.ClientId, Change: (HealthStatusChanged)sent.Message)).ToList();
        Assert.Equal(2, changes.Count);
        Assert.Equal(("agora", HealthStatus.Unknown, HealthStatus.Healthy, (int?)null),
            (changes[0].ClientId, changes[0].Change.OldStatus, changes[0].Change.NewStatus, changes[0].Change.IncidentId));

        var incident = await _db.Incidents.SingleAsync();
        Assert.Equal((HealthStatus.Healthy, HealthStatus.Down, "No heartbeat for over 30 s", (int?)incident.Id),
            (changes[1].Change.OldStatus, changes[1].Change.NewStatus, changes[1].Change.Reason, changes[1].Change.IncidentId));
    }

    [Fact]
    public async Task A_new_event_or_gauge_gets_one_default_chart()
    {
        await _service.ProcessAsync(new ActivityRecorded { ClientId = "demo", EventType = "order.placed" });
        await _service.ProcessAsync(new ActivityRecorded { ClientId = "demo", EventType = "order.placed" }); // already charted
        await _service.ProcessAsync(new Heartbeat { ClientId = "demo", Gauges = new() { ["queue.length"] = 3 } });

        var charts = await _db.MetricDefinitions.OrderBy(chart => chart.Id)
            .Select(chart => new { chart.Name, chart.Source, chart.Aggregation, chart.Bucket, chart.Chart }).ToListAsync();
        Assert.Equal(2, charts.Count); // and no chart for the heartbeat's sys.* numbers
        Assert.Equal(new { Name = "order.placed", Source = "order.placed", Aggregation = MetricAggregation.Count, Bucket = TimeBucket.Day, Chart = ChartType.Line }, charts[0]);
        Assert.Equal(new { Name = "queue.length", Source = "queue.length", Aggregation = MetricAggregation.Latest, Bucket = TimeBucket.Minute, Chart = ChartType.NumberTile }, charts[1]);
    }

    [Fact]
    public async Task A_name_that_already_has_a_chart_gets_no_second_one()
    {
        await new MetricSeeder(_db).SeedAsync(); // Agora's defaults chart Post.Added and reports.pending
        var before = await _db.MetricDefinitions.CountAsync();

        await _service.ProcessAsync(new ActivityRecorded { ClientId = "agora", EventType = "Post.Added" });
        await _service.ProcessAsync(new Heartbeat { ClientId = "agora", Gauges = new() { ["reports.pending"] = 4 } });

        Assert.Equal(before, await _db.MetricDefinitions.CountAsync());
    }

    [Fact]
    public async Task Error_log_shows_the_clients_newest_errors_first_up_to_the_limit()
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var (clientId, message, minutesAgo) in new[] { ("agora", "oldest", 3), ("agora", "newest", 1), ("agora", "middle", 2), ("demo", "other client", 0) })
        {
            await _service.ProcessAsync(new ErrorReported
            {
                ClientId = clientId,
                Message = message,
                ExceptionType = "System.InvalidOperationException",
                Path = "/Forums",
                OccurredAt = now.AddMinutes(-minutesAgo),
            });
        }

        var errors = await _service.GetLatestErrorsAsync(clientAppId: 1, limit: 2);

        Assert.Equal(["newest", "middle"], errors.Select(error => error.Message));
        Assert.Equal(("System.InvalidOperationException", "/Forums"), (errors[0].ExceptionType, errors[0].Path));
    }

    [Fact]
    public async Task Status_changes_and_incidents_are_pushed_to_the_open_pages()
    {
        await _service.ProcessAsync(new Heartbeat { ClientId = "agora", DbHealthy = true });
        await _service.ProcessAsync(new Heartbeat { ClientId = "agora", DbHealthy = false }); // Degraded: opens an incident
        await _service.ProcessAsync(new Heartbeat { ClientId = "agora", DbHealthy = true });  // Healthy: resolves it

        var incident = await _db.Incidents.SingleAsync();
        Assert.Equal(
            [("agora", HealthStatus.Healthy, null, false), ("agora", HealthStatus.Degraded, incident.Id, false), ("agora", HealthStatus.Healthy, incident.Id, true)],
            _board.StatusChanges);
        Assert.Equal(3, _board.BoardChanges); // every heartbeat updates the card's numbers
    }

    [Fact]
    public async Task Events_and_errors_dont_reload_the_board()
    {
        await _service.ProcessAsync(new ActivityRecorded { ClientId = "agora", EventType = "post.liked" });
        await _service.ProcessAsync(new ErrorReported { ClientId = "agora", Message = "Boom", ExceptionType = "System.Exception" });

        Assert.Equal(0, _board.BoardChanges);
        Assert.Empty(_board.StatusChanges);
    }


    [Fact]
    public async Task A_deleted_automatic_chart_stays_deleted()
    {
        await _service.ProcessAsync(new ActivityRecorded { ClientId = "demo", EventType = "order.placed" }); // first time: gets a chart
        _db.MetricDefinitions.Remove(await _db.MetricDefinitions.SingleAsync()); // an operator deletes it in the metric builder
        await _db.SaveChangesAsync();

        await _service.ProcessAsync(new ActivityRecorded { ClientId = "demo", EventType = "order.placed" }); // not new any more

        Assert.False(await _db.MetricDefinitions.AnyAsync());
        Assert.Equal(2, await _db.DataPoints.CountAsync(point => point.Name == "order.placed")); // the data is still stored
    }


    [Fact]
    public async Task A_failed_save_keeps_neither_the_work_nor_the_MessageId_so_the_retry_does_it_once()
    {
        var error = new ErrorReported { ClientId = "agora", Message = "boom", ExceptionType = "X" };

        // 1st delivery: the database fails while saving (e.g. SQL Server is briefly unreachable).
        await using (var failing = new ArgusDbContext(new DbContextOptionsBuilder<ArgusDbContext>()
            .UseSqlite(_connection).AddInterceptors(new FailingSave()).Options))
        {
            await Assert.ThrowsAsync<DbUpdateException>(() => NewService(failing).ProcessAsync(error));
        }
        // Nothing half-done: no error row and no MessageId, so the message isn't wrongly marked as processed.
        Assert.Empty(await _db.ErrorEvents.ToListAsync());
        Assert.Empty(await _db.ProcessedMessages.ToListAsync());

        // 2nd delivery: the consumer's retry, in a new scope like in production. This time it works.
        await NewService(_db).ProcessAsync(error);

        // 3rd delivery: RabbitMQ delivers it once more (e.g. the ack was lost). Skipped.
        await using (var later = new ArgusDbContext(new DbContextOptionsBuilder<ArgusDbContext>().UseSqlite(_connection).Options))
        {
            await NewService(later).ProcessAsync(error);
        }

        Assert.Single(await _db.ErrorEvents.ToListAsync());
        Assert.Single(await _db.ProcessedMessages.ToListAsync());
    }

    private static HealthService NewService(ArgusDbContext db) =>
        new(new ClientAppRepository(db), new HealthRepository(db), new IncidentRepository(db),
            new FakeClientNotifier(), new FakeStatusBoardNotifier(), NullLogger<HealthService>.Instance);

    /// <summary>Makes every SaveChanges fail, like a database that went away mid-message.</summary>
    private sealed class FailingSave : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default) =>
            throw new DbUpdateException("Simulated database failure");
    }


    public static TheoryData<ArgusMessage> InvalidMessages => new()
    {
        new Heartbeat { ClientId = "agora", MemoryMb = 1e300 },                                  // doesn't fit decimal(18,4)
        new Heartbeat { ClientId = "agora", Requests = -5 },                                     // can't be negative
        new Heartbeat { ClientId = "agora", Gauges = new() { ["reports.pending"] = 1e15m } },   // too large to store
        new ActivityRecorded { ClientId = "agora", EventType = "post.liked", Value = 1e15m },
    };

    [Theory]
    [MemberData(nameof(InvalidMessages))]
    public async Task A_value_that_can_never_be_stored_is_refused_once_instead_of_dead_lettered(ArgusMessage message)
    {
        await _service.ProcessAsync(message); // no exception: the consumer acks it instead of retrying 3 times

        Assert.Empty(await _db.DataPoints.ToListAsync());
        Assert.Equal(HealthStatus.Unknown, (await _db.ClientApps.SingleAsync(app => app.ClientId == "agora")).Health);
        Assert.Single(await _db.ProcessedMessages.ToListAsync()); // a redelivery is skipped too
    }

    [Fact]
    public async Task Null_text_in_a_message_is_stored_as_empty_instead_of_crashing()
    {
        await _service.ProcessAsync(new ClientStarted { ClientId = "agora", Version = null! });
        await _service.ProcessAsync(new ErrorReported { ClientId = "agora", Message = null!, ExceptionType = null! });
        await _service.ProcessAsync(new Heartbeat { ClientId = "agora", Gauges = null! });

        var error = await _db.ErrorEvents.SingleAsync();
        Assert.Equal((string.Empty, string.Empty), (error.Message, error.ExceptionType));
        Assert.Equal(3, await _db.ProcessedMessages.CountAsync());
    }

    [Fact]
    public async Task A_message_without_a_MessageId_is_ignored()
    {
        await _service.ProcessAsync(new ErrorReported { MessageId = Guid.Empty, ClientId = "agora", Message = "boom", ExceptionType = "X" });

        Assert.Empty(await _db.ErrorEvents.ToListAsync());
        Assert.Empty(await _db.ProcessedMessages.ToListAsync());
    }
}