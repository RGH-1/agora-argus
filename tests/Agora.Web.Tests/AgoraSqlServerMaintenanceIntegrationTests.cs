using Agora.Web.Data;
using Agora.Web.Data.Entities;
using Agora.Web.Data.Seeding;
using Agora.Web.Services;
using Argus.Client;
using Argus.Contracts.Outbound;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Agora.Web.Tests;

/// <summary>
/// Opt-in regression coverage for the SQL Server IDENTITY behavior that SQLite cannot emulate.
/// Set AGORA_SQLSERVER_INTEGRATION_CONNECTION to a server-level test connection; this test creates
/// and drops only a uniquely named AgoraAA46Identity_* database, never AgoraDb.
/// </summary>
public sealed class AgoraSqlServerMaintenanceIntegrationTests
{
    [RequiresSqlServerIntegrationFact]
    [Trait("Category", "Integration")]
    public async Task Forward_migration_initializes_identity_singleton_and_maintenance_messages_remain_idempotent()
    {
        await using var database = await TemporarySqlServerDatabase.CreateAsync();
        var options = new DbContextOptionsBuilder<AgoraDbContext>().UseSqlServer(database.ConnectionString).Options;
        await using (var db = new AgoraDbContext(options))
        {
            await db.Database.MigrateAsync();
            var singleton = await db.MaintenanceStates.SingleAsync();
            Assert.Equal(1, singleton.Id);
            Assert.False(singleton.IsEnabled);

            var notifier = new Notifier();
            var handler = new AgoraArgusMessageHandler(db, new ArgusOptions { ClientId = "agora" }, notifier, NullLogger<AgoraArgusMessageHandler>.Instance);
            var on = new MaintenanceModeChanged { MessageId = Guid.NewGuid(), ClientId = "agora", OccurredAt = DateTimeOffset.UtcNow, Enabled = true };
            await handler.HandleMaintenanceModeChangedAsync(on);
            await handler.HandleMaintenanceModeChangedAsync(on);
            await handler.HandleMaintenanceModeChangedAsync(new MaintenanceModeChanged { MessageId = Guid.NewGuid(), ClientId = "agora", OccurredAt = on.OccurredAt.AddMinutes(1), Enabled = false });
            await handler.HandleMaintenanceModeChangedAsync(new MaintenanceModeChanged { MessageId = Guid.NewGuid(), ClientId = "agora", OccurredAt = on.OccurredAt.AddMinutes(-1), Enabled = true });
            Assert.Equal(2, notifier.Broadcasts);
        }

        await using var reloaded = new AgoraDbContext(options);
        Assert.False((await reloaded.MaintenanceStates.SingleAsync(item => item.Id == 1)).IsEnabled);
    }

    [RequiresSqlServerIntegrationFact]
    [Trait("Category", "Integration")]
    public async Task Fresh_database_seeder_uses_database_generated_rule_seed_state_identity_and_remains_idempotent()
    {
        await using var database = await TemporarySqlServerDatabase.CreateAsync();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["DevelopmentSeed:AdminPassword"] = "TestSeedPassword!1",
            ["DevelopmentSeed:ModeratorPassword"] = "TestSeedPassword!1",
            ["DevelopmentSeed:MemberPassword"] = "TestSeedPassword!1"
        }).Build());
        services.AddDbContext<AgoraDbContext>(options => options.UseSqlServer(database.ConnectionString));
        services.AddIdentityCore<ApplicationUser>().AddRoles<IdentityRole>().AddEntityFrameworkStores<AgoraDbContext>();
        services.AddScoped<DevelopmentDatabaseSeeder>();

        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AgoraDbContext>();
        await db.Database.MigrateAsync();
        var seeder = scope.ServiceProvider.GetRequiredService<DevelopmentDatabaseSeeder>();

        await seeder.SeedAsync();
        await seeder.SeedAsync();

        var marker = await db.RuleSeedStates.SingleAsync();
        Assert.True(marker.Id > 0);
        Assert.Equal(4, await db.Rules.CountAsync());
        Assert.Equal(4, await db.Users.CountAsync());
        Assert.Equal(3, await db.Roles.CountAsync());
    }

    private sealed class RequiresSqlServerIntegrationFactAttribute : FactAttribute
    {
        public RequiresSqlServerIntegrationFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TemporarySqlServerDatabase.ConnectionEnvironmentVariable)))
            {
                Skip = $"Set {TemporarySqlServerDatabase.ConnectionEnvironmentVariable} to run isolated SQL Server integration coverage.";
            }
        }
    }

    private sealed class TemporarySqlServerDatabase : IAsyncDisposable
    {
        public const string ConnectionEnvironmentVariable = "AGORA_SQLSERVER_INTEGRATION_CONNECTION";
        private readonly SqlConnection _master;
        private readonly string _databaseName;
        private bool _created;

        private TemporarySqlServerDatabase(SqlConnection master, string databaseName, string connectionString)
        {
            _master = master;
            _databaseName = databaseName;
            ConnectionString = connectionString;
        }

        public string ConnectionString { get; }

        public static async Task<TemporarySqlServerDatabase> CreateAsync()
        {
            var configuredConnection = Environment.GetEnvironmentVariable(ConnectionEnvironmentVariable);
            if (string.IsNullOrWhiteSpace(configuredConnection))
            {
                throw new InvalidOperationException($"{ConnectionEnvironmentVariable} was unavailable after test discovery.");
            }

            var databaseName = $"AgoraIntegration_{Guid.NewGuid():N}";
            var testBuilder = new SqlConnectionStringBuilder(configuredConnection) { InitialCatalog = databaseName };
            var masterBuilder = new SqlConnectionStringBuilder(configuredConnection) { InitialCatalog = "master" };
            var master = new SqlConnection(masterBuilder.ConnectionString);
            try
            {
                await master.OpenAsync();
                await using var create = master.CreateCommand();
                create.CommandText = $"CREATE DATABASE [{databaseName}]";
                await create.ExecuteNonQueryAsync();
                var database = new TemporarySqlServerDatabase(master, databaseName, testBuilder.ConnectionString) { _created = true };
                return database;
            }
            catch (SqlException exception)
            {
                await master.DisposeAsync();
                throw new InvalidOperationException(
                    $"Could not create an isolated SQL Server integration database (SQL Server error {exception.Number}). " +
                    $"Verify that {ConnectionEnvironmentVariable} reaches SQL Server and its account can CREATE and DROP databases.", exception);
            }
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                if (_created)
                {
                    await using var drop = _master.CreateCommand();
                    drop.CommandText = $"ALTER DATABASE [{_databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{_databaseName}]";
                    await drop.ExecuteNonQueryAsync();
                }
            }
            finally
            {
                await _master.DisposeAsync();
            }
        }
    }

    private sealed class Notifier : IPublicMaintenanceNotifier
    {
        public int Broadcasts { get; private set; }
        public Task StatusChangedAsync(MaintenanceStatus status) { Broadcasts++; return Task.CompletedTask; }
    }
}
