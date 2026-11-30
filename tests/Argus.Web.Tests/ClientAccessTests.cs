using System.Security.Claims;
using Argus.Web.Data;
using Argus.Web.Data.Entities;
using Argus.Web.Repositories;
using Argus.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Argus.Web.Tests;

/// <summary>AA-69: Admins see every client app, Operators only the ones an Admin assigned them.</summary>
public class ClientAccessTests : IAsyncLifetime
{
    private const int Agora = 1, Demo = 2; // the seeded client apps

    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private ArgusDbContext _db = null!;
    private ClientAppService _service = null!;

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();
        _db = new ArgusDbContext(new DbContextOptionsBuilder<ArgusDbContext>().UseSqlite(_connection).Options);
        await _db.Database.EnsureCreatedAsync(); // seeds agora and demo
        _db.Users.AddRange(new IdentityUser { Id = "night", UserName = "night.shift" }, new IdentityUser { Id = "new", UserName = "new.one" });
        await _db.SaveChangesAsync();
        _service = new ClientAppService(new ClientAppRepository(_db), new FakeClientNotifier());
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    private static ClaimsPrincipal User(string id, string role) =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id), new Claim(ClaimTypes.Role, role)], "test"));

    [Fact]
    public async Task An_admin_sees_every_client_and_an_operator_only_the_assigned_ones()
    {
        await _service.SetAssignmentsAsync("night", [Agora]);

        Assert.Equal(["agora", "demo"], (await _service.GetVisibleAsync(User("admin", ArgusRoles.Admin))).Select(app => app.ClientId));
        Assert.Equal(["agora"], (await _service.GetVisibleAsync(User("night", ArgusRoles.Operator))).Select(app => app.ClientId));
        Assert.Empty(await _service.GetVisibleAsync(User("new", ArgusRoles.Operator))); // nothing assigned yet
        Assert.Empty(await _service.GetVisibleAsync(new ClaimsPrincipal(new ClaimsIdentity()))); // no user id at all
    }

    [Fact]
    public async Task Another_clients_id_is_not_found_for_an_operator()
    {
        await _service.SetAssignmentsAsync("night", [Agora]);

        Assert.NotNull(await _service.GetVisibleByClientIdAsync(User("night", ArgusRoles.Operator), "agora"));
        Assert.Null(await _service.GetVisibleByClientIdAsync(User("night", ArgusRoles.Operator), "demo"));
        Assert.NotNull(await _service.GetVisibleByClientIdAsync(User("admin", ArgusRoles.Admin), "demo"));
    }

    [Fact]
    public async Task Saving_replaces_the_set_and_ignores_ids_that_are_not_client_apps()
    {
        await _service.SetAssignmentsAsync("night", [Agora, Demo]);
        await _service.SetAssignmentsAsync("night", [Demo, 999]);

        var assignments = await _service.GetAssignmentsAsync();
        Assert.Equal([Demo], assignments["night"]);
        Assert.False(assignments.ContainsKey("new"));
    }

    [Fact]
    public async Task Deleting_a_client_or_an_operator_removes_their_assignments()
    {
        var shop = await _service.CreateAsync("shop", "Shop");
        await _service.SetAssignmentsAsync("night", [Agora, shop.Id]);
        await _service.SetAssignmentsAsync("new", [Agora]);
        _db.ChangeTracker.Clear();

        await _service.DeleteAsync("shop");
        _db.Users.Remove(await _db.Users.SingleAsync(user => user.Id == "new"));
        await _db.SaveChangesAsync();

        Assert.Equal([("night", Agora)], (await _db.OperatorClientApps.ToListAsync()).Select(access => (access.UserId, access.ClientAppId)));
    }
}