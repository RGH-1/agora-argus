# agora-argus

Two independent systems that talk only through RabbitMQ:

- **Agora**: a community forum with its own moderation (AI-assisted report checks)
- **Argus**: a health-monitoring and analytics platform that any app can plug into (Agora is its first client)

Architecture and messaging: [docs/architecture.md](docs/architecture.md) · [docs/messages.md](docs/messages.md)

Advanced Programming project, 2026–2027.

## Branches

- `main`: releases only
- `dev`: development (default branch)
- `feature/AA-<id>-<name>` / `fix/AA-<id>-<name>`: one per task, merged into `dev` through a pull request

## Setup and run (AA-54)

This guide supports two local workflows: **Docker Compose** runs the complete platform, while **local development** runs infrastructure in Docker and both web projects from Visual Studio or the .NET CLI.

### Prerequisites

For Docker Compose, install Git and Docker Desktop with the Linux-container engine running. Docker Desktop on Windows may require WSL 2. Verify the tools before continuing:

```powershell
git --version
docker --version
docker version
docker compose version
```

For local application development, also install the .NET 10 SDK and Visual Studio 2026 (or another IDE with .NET 10 support). Visual Studio's EF Core tooling is optional; the `dotnet ef` commands below work when the SDK tools are available.

```powershell
dotnet --list-sdks
```

Start Docker Desktop before running Compose.

### Docker Compose: full local demonstration

1. Clone and enter the repository:

   ```powershell
   git clone https://github.com/RGH-1/agora-argus.git agora-argus
   Set-Location agora-argus
   ```

2. Create your private configuration file and replace every password placeholder with a distinct strong local password:

   ```powershell
   Copy-Item .env.example .env
   ```

   `.env` is Git-ignored and must never be committed or shared. Configure these variables in it:

   | Variable | Used by |
   |---|---|
   | `RABBITMQ_USER`, `RABBITMQ_PASSWORD` | RabbitMQ and both applications |
   | `MSSQL_SA_PASSWORD` | SQL Server and both database connection strings |
   | `AGORA_ADMIN_PASSWORD`, `AGORA_MODERATOR_PASSWORD`, `AGORA_MEMBER_PASSWORD` | Agora development seeding |
   | `ARGUS_ADMIN_PASSWORD`, `ARGUS_OPERATOR_PASSWORD` | Argus development seeding |
   | `LLM_API_KEY` | Optional Gemini AI features in both applications |

   `LLM_API_KEY` may remain empty for a demonstration without Gemini. SQL Server's SA password and all Identity passwords must meet their respective complexity policies. If SQL Server already has a named volume, changing `MSSQL_SA_PASSWORD` in `.env` does not change the existing SA account; investigate the existing environment instead of deleting volumes as a workaround.

3. Build and start all four services:

   ```powershell
   docker compose up -d --build
   ```

4. Confirm startup and inspect application logs:

   ```powershell
   docker compose ps -a
   docker compose logs --tail=100 agora argus
   ```

   Restart only the web applications, without touching data volumes, with:

   ```powershell
   docker compose restart agora argus
   ```

   Compose uses the internal hostnames `sqlserver` and `rabbitmq`. They work only inside Docker networks; applications launched from Visual Studio use `localhost` instead.

| Service | Local address | Purpose |
|---|---|---|
| Agora | http://localhost:5001 | Community forum |
| Argus | http://localhost:5002 | Monitoring and analytics (unauthenticated requests redirect to login) |
| RabbitMQ Management | http://localhost:15672 | Broker administration UI |
| RabbitMQ AMQP | `localhost:5672` | Application message protocol, not the browser UI |
| SQL Server | `localhost,1433` | Local SQL Server endpoint |

RabbitMQ Management UI uses `RABBITMQ_USER` and `RABBITMQ_PASSWORD`. SQL Server uses SQL Authentication with user `sa` and `MSSQL_SA_PASSWORD`.

### Database initialization and development logins

In Compose, both applications run with `ASPNETCORE_ENVIRONMENT=Development`. Agora applies its migrations and runs its development seeder only in Development. Argus currently applies its migrations and runs its identity and metric seeders on every startup, without the same Development-only condition. The current repository contains 11 Agora migrations and 4 Argus migrations. Seeding is designed to be idempotent: a restart must not create duplicate roles, accounts, rules, or default metrics.

The following usernames and emails are seeded when the database is new. Agora accepts either username or email at login. Argus currently requires its username, so use `argus.admin` or `argus.operator`. Passwords come from the respective private `.env` or User Secrets configuration; the repository does not provide real credentials.

| Application | Role | Username | Email | Password variable |
|---|---|---|---|---|
| Agora | Admin | `agora.admin` | `admin@agora.local` | `AGORA_ADMIN_PASSWORD` |
| Agora | Moderator | `agora.moderator` | `moderator@agora.local` | `AGORA_MODERATOR_PASSWORD` |
| Agora | Member | `agora.member1` | `member1@agora.local` | `AGORA_MEMBER_PASSWORD` |
| Agora | Member | `agora.member2` | `member2@agora.local` | `AGORA_MEMBER_PASSWORD` |
| Argus | Admin | `argus.admin` | `admin@argus.local` | `ARGUS_ADMIN_PASSWORD` |
| Argus | Operator | `argus.operator` | `operator@argus.local` | `ARGUS_OPERATOR_PASSWORD` |

Agora seeds the `Admin`, `Moderator`, and `Member` roles plus four community rules. Argus seeds the `Admin` and `Operator` roles, client registrations, and default metric definitions. The historical fresh-deployment check recorded four Agora users, three Agora roles, four community rules, two Argus users, and two Argus roles; inspect the current database rather than assuming those counts never change.

For local development only, apply migrations explicitly when needed:

```powershell
dotnet ef database update --project src/Agora.Web --startup-project src/Agora.Web
dotnet ef database update --project src/Argus.Web --startup-project src/Argus.Web
```

If `dotnet ef` is unavailable, install the .NET 10-compatible CLI tool before using those manual commands:

```powershell
dotnet tool install --global dotnet-ef --version 10.*
```

### Local development: Visual Studio and User Secrets

1. If you previously started all four services with Docker Compose, stop only the Dockerized web applications first:

   ```powershell
   docker compose stop agora argus
   ```

   This leaves RabbitMQ, SQL Server, containers, and all named data volumes intact. It avoids duplicate Agora and Argus instances connecting to the same broker and databases.

2. Ensure only infrastructure is running:

   ```powershell
   docker compose up -d rabbitmq sqlserver
   ```

3. Configure User Secrets. Use `localhost,1433` and `localhost` for local processes, not Docker service names. Replace placeholders with private local values.

   ```powershell
   dotnet user-secrets set "ConnectionStrings:AgoraDb" "Server=localhost,1433;Database=AgoraDb;User Id=sa;Password=<sql-password>;TrustServerCertificate=True" --project src/Agora.Web
   dotnet user-secrets set "Argus:RabbitMq:Host" "localhost" --project src/Agora.Web
   dotnet user-secrets set "Argus:RabbitMq:Port" "5672" --project src/Agora.Web
   dotnet user-secrets set "Argus:RabbitMq:Username" "<rabbitmq-user>" --project src/Agora.Web
   dotnet user-secrets set "Argus:RabbitMq:Password" "<rabbitmq-password>" --project src/Agora.Web
   dotnet user-secrets set "DevelopmentSeed:AdminPassword" "<agora-admin-password>" --project src/Agora.Web
   dotnet user-secrets set "DevelopmentSeed:ModeratorPassword" "<agora-moderator-password>" --project src/Agora.Web
   dotnet user-secrets set "DevelopmentSeed:MemberPassword" "<agora-member-password>" --project src/Agora.Web
   dotnet user-secrets set "ConnectionStrings:ArgusDb" "Server=localhost,1433;Database=ArgusDb;User Id=sa;Password=<sql-password>;TrustServerCertificate=True" --project src/Argus.Web
   dotnet user-secrets set "RabbitMq:Host" "localhost" --project src/Argus.Web
   dotnet user-secrets set "RabbitMq:Port" "5672" --project src/Argus.Web
   dotnet user-secrets set "RabbitMq:Username" "<rabbitmq-user>" --project src/Argus.Web
   dotnet user-secrets set "RabbitMq:Password" "<rabbitmq-password>" --project src/Argus.Web
   dotnet user-secrets set "IdentitySeed:AdminPassword" "<argus-admin-password>" --project src/Argus.Web
   dotnet user-secrets set "IdentitySeed:OperatorPassword" "<argus-operator-password>" --project src/Argus.Web
   ```

   Gemini is optional locally too. Set `Llm:ApiKey` in either project only when testing AI functionality.

4. Open `agora-argus.slnx` in Visual Studio. Configure **Multiple startup projects** for `Agora.Web` and `Argus.Web`, normally using their HTTPS launch profiles:

   | Application | HTTPS | HTTP |
   |---|---|---|
   | Agora.Web | https://localhost:7179 | http://localhost:5222 |
   | Argus.Web | https://localhost:7009 | http://localhost:5258 |

   Running both projects starts their migrations/seeders as described above. Check Visual Studio output and RabbitMQ Management for successful connections and heartbeat activity.

### RabbitMQ verification

RabbitMQ is the only intended integration path between Agora and Argus; they keep separate databases. After Compose starts, open the Management UI and inspect **Connections**, **Channels**, **Exchanges**, **Queues**, and message rates. The implemented topology is documented in [docs/messages.md](docs/messages.md):

- Exchanges: `argus.ingest` (topic), `argus.outbound` (topic), and `argus.dlx` (direct).
- Queues: `argus.health`, `argus.analytics`, `argus.dead`, `agora.inbox`, and `agora.dead` (the `{clientId}` queues generalize for additional clients).
- Agora publishes `ClientStarted` and a `Heartbeat` every 10 seconds to `argus.ingest`; Argus consumes the health queue and can publish status changes to `agora.inbox` through `argus.outbound`.

Seeing a running broker proves only that RabbitMQ is available. To verify application messaging, start both web applications, wait for a heartbeat, then confirm a recent Agora connection/message rate or inspect Argus's registered `agora` client and its updated health state. Application logs also report published and consumed heartbeats.

### Troubleshooting

| Symptom | Safe checks and response |
|---|---|
| Docker Desktop pipe/engine error | Start Docker Desktop, select Linux containers, verify `docker version`, and confirm WSL 2 is available if Docker Desktop requires it. |
| A host port is already allocated | Run `docker compose ps -a` and inspect the process/container using ports 5001, 5002, 5672, 1433, or 15672. Stop only the conflicting service you own; do not remove unrelated containers. |
| SQL Server is unhealthy or login fails | Verify `MSSQL_SA_PASSWORD`, then run `docker compose logs --tail=100 sqlserver`. Existing SQL Server volumes retain prior credentials. |
| RabbitMQ authentication or DNS failure | Verify RabbitMQ values, then run `docker compose logs --tail=100 rabbitmq`, `docker compose logs --tail=100 agora`, and `docker compose logs --tail=100 argus`. Containers use `rabbitmq`; local processes use `localhost`. |
| Missing values or unchanged placeholders | Check the untracked `.env` file or relevant User Secrets keys. A new database cannot seed accounts without valid seed passwords. |
| EF migration/initialization error | Review `docker compose logs --tail=100 agora` and `docker compose logs --tail=100 argus`; for local runs, use the explicit migration commands above after fixing configuration. |
| A running container does not answer HTTP | Check `docker compose ps -a`, inspect its logs, and confirm the loopback URL/port table above. |

Stop the stack safely with `docker compose down`; it stops and removes containers and networks but preserves named database and RabbitMQ volumes. Do not use `docker compose down -v` or `docker volume prune` as routine troubleshooting.

### Fresh-clone verification checklist

On a machine without existing project volumes, clone the repository, create `.env` from `.env.example`, replace placeholders, and run `docker compose up -d --build`. Then confirm all four services in `docker compose ps -a`, open the three browser URLs above, sign in with the configured seeded accounts, and confirm an Agora heartbeat appears in Argus/RabbitMQ.

The following are optional developer validation checks; they require the .NET 10 SDK and are not required for Docker-only users:

```powershell
dotnet build
dotnet test --filter "Category!=Integration"
git diff --check
```

## Agora database foundation (AA-15)

Agora uses its own SQL Server database (`AgoraDb`) and ASP.NET Core Identity; it does not share Argus data. The database contains Identity users and roles plus forums, posts, flat comments, likes, reports, and community rules. `ApplicationUser` adds `DisplayName`, `Bio`, `IsPro`, and `IsBanned`.

The setup guide above documents local User Secrets, Development-only seeding, and migration commands.

### Isolated SQL Server integration checks

Start Docker SQL Server first (RabbitMQ is not needed for these tests):

```powershell
docker compose up -d sqlserver
```

Set `AGORA_SQLSERVER_INTEGRATION_CONNECTION` in your shell to a **server-level** SQL Server connection string held outside source control. Its account must be allowed to create and drop temporary databases; the tests create and remove only uniquely named `AgoraIntegration_*` databases, never `AgoraDb`.

```powershell
$env:AGORA_SQLSERVER_INTEGRATION_CONNECTION = "Server=tcp:127.0.0.1,1433;User Id=sa;Password=<local-password>;TrustServerCertificate=True"
dotnet test --filter "Category=Integration"
```

The variable is intentionally not stored in `appsettings*.json`, `.env.example`, or User Secrets. Without it, the SQL Server integration tests are reported as skipped. Run the full suite with `dotnet test`, or only the AA-46 checks with `dotnet test tests/Agora.Web.Tests/Agora.Web.Tests.csproj --filter "FullyQualifiedName~AgoraSqlServerMaintenanceIntegrationTests"`.

## Agora monitoring integration (AA-20)

Agora uses the shared `Argus.Client` SDK to announce startup, emit heartbeats every 10 seconds, and collect HTTP request metrics. Heartbeats include a real SQL Server connectivity check for `AgoraDb`; RabbitMQ outages are handled by the SDK's reconnecting connection and non-throwing sender, so normal Agora requests continue to work while messages are temporarily unavailable.

RabbitMQ configuration and local verification steps are documented in the setup guide above.


### Sending events and gauges (AA-24)

```csharp
// Program.cs: a gauge is read on every heartbeat (its service comes from a fresh scope, so a DbContext is fine)
builder.Services.AddArgus(builder.Configuration.GetSection("Argus"))
    .AddGauge("reports.pending", async (AgoraDbContext db) =>
        await db.Reports.CountAsync(report => report.Status == ReportStatus.Pending));

// Anywhere: inject IArgusTracker and send an event (Value defaults to 1)
await argus.TrackAsync("post.liked", dimension: forum.Name, targetId: post.Id.ToString(), targetLabel: post.Title);
await argus.TrackAsync("subscription.purchased", value: 4.99m);
```

`TrackAsync` never throws because of RabbitMQ: while the broker is down the event is logged and dropped. A gauge that throws is logged and left out of that heartbeat. Gauge names starting with `sys.` are reserved.


### Reacting to messages from Argus (AA-26)

```csharp
// Program.cs: each handler gets its service from a fresh scope (a DbContext is fine)
builder.Services.AddArgus(builder.Configuration.GetSection("Argus"))
    .OnMaintenanceModeChanged((MaintenanceState state, MaintenanceModeChanged message) => state.SetAsync(message.Enabled, message.Message))
    .OnHealthStatusChanged(async (AgoraDbContext db, HealthStatusChanged message) => { /* store it for the Argus panel */ });
```

The SDK consumes `<clientId>.inbox`. A handler that throws is retried, and after 3 failures the message goes to `<clientId>.dead`. Delivery is at least once, so a handler should skip a `MessageId` it has already seen. Message types without a handler are acknowledged and ignored.

### Agora handling Argus messages (AA-46)

Agora persists maintenance state, health-status history, and received insights in its own database. It registers the existing SDK inbox handlers for `MaintenanceModeChanged`, `HealthStatusChanged`, and `InsightPublished`; no second RabbitMQ consumer is used. Apply the `AddArgusMessageHandling` migration before relying on inbox delivery:

```powershell
dotnet ef database update --project src/Agora.Web --startup-project src/Agora.Web
```

When Argus starts maintenance for `agora`, every page receives a server-rendered banner and all business writes return HTTP 503 before their MVC action runs. Login and logout, reads, health checks, and SignalR remain available. The public `/hubs/maintenance` hub refreshes the banner for anonymous and authenticated browsers; it exposes no client-callable state-changing methods. Moderators and Admins can view persisted health changes and advisory insights at `/Moderation/Argus`.

Maintenance updates are processed in a serializable database transaction with the inbox de-duplication record. On SQL Server this locks the singleton state key/range, so concurrent consumers re-read the committed state before deciding whether an event is stale. A bounded retry handles a concurrent singleton initialization or transient update conflict, and SignalR is sent only after the transaction commits.

The Argus sender currently logs and drops an outbound notification when RabbitMQ is unavailable (there is no Argus outbound outbox). Consequently Agora reliably retains messages it successfully consumes, but cannot recover an event that Argus did not successfully publish. Test end-to-end by using Argus's Start/End maintenance controls for the `agora` client, then verify the banner, a blocked forum POST, the live OFF transition, and the Argus panel as a Moderator.


## Docker Compose implementation (AA-51)

The setup guide above covers the Compose workflow. Agora and Argus are on separate Docker bridge networks, while RabbitMQ and SQL Server connect to both; application messaging uses RabbitMQ. The DemoClient service is intentionally excluded by team decision.

## AI Integration (AA-3)

Agora uses the **Google Gemini API** (`gemini-3.5-flash-lite`) for AI-assisted moderation of reported posts. The AI provides recommendations, while moderators make the final decisions.

### Implementation

- **Service:** `src/Agora.Web/Services/GeminiClient.cs`
- **Tests:** `tests/Agora.Web.Tests/GeminiClientTests.cs`
- **API key:** Stored in ASP.NET Core User Secrets (`Llm:ApiKey`) for local development and supplied through an untracked `.env` file (`LLM_API_KEY`) for Docker. Never committed to GitHub.

### Automated Testing

Run the Gemini tests:

```powershell
dotnet test tests/Agora.Web.Tests/Agora.Web.Tests.csproj
```

To enable the live API test in PowerShell:

```powershell
$env:RUN_GEMINI_LIVE_TEST = "1"
dotnet test tests/Agora.Web.Tests/Agora.Web.Tests.csproj
Remove-Item Env:\RUN_GEMINI_LIVE_TEST
```

The live test is skipped by default to avoid unnecessary API requests.

### Free-Tier Rate Limits

Verified in Google AI Studio on November 21, 2026, for the **Default Gemini Project**:

| Metric | Limit |
|---|---:|
| Requests per minute (RPM) | 15 |
| Input tokens per minute (TPM) | 250,000 |
| Requests per day (RPD) | 500 |

Rate limits are project-specific and may change. Exceeding them can result in HTTP 429 responses.
