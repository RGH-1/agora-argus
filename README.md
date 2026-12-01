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

Setup and run instructions will be added here.

## Agora database foundation (AA-15)

Agora uses its own SQL Server database (`AgoraDb`) and ASP.NET Core Identity; it does not share Argus data. The database contains Identity users and roles plus forums, posts, flat comments, likes, reports, and community rules. `ApplicationUser` adds `DisplayName`, `Bio`, `IsPro`, and `IsBanned`.

Set the local connection string and development seed passwords in the **Agora.Web** User Secrets store (never in source control):

```powershell
dotnet user-secrets set "ConnectionStrings:AgoraDb" "Server=tcp:127.0.0.1,1433;Database=AgoraDb;User Id=sa;Password=<your-local-sa-password>;TrustServerCertificate=True" --project src/Agora.Web
dotnet user-secrets set "DevelopmentSeed:AdminPassword" "<development-password>" --project src/Agora.Web
dotnet user-secrets set "DevelopmentSeed:ModeratorPassword" "<development-password>" --project src/Agora.Web
dotnet user-secrets set "DevelopmentSeed:MemberPassword" "<development-password>" --project src/Agora.Web
```

Development startup applies migrations and seeds data. The idempotent seed creates roles `Admin`, `Moderator`, and `Member`; accounts `agora.admin` (`admin@agora.local`), `agora.moderator` (`moderator@agora.local`), `agora.member1` (`member1@agora.local`), and `agora.member2` (`member2@agora.local`); and four community rules. It never runs outside Development.

Migration commands:

```powershell
dotnet ef database update --project src/Agora.Web --startup-project src/Agora.Web
dotnet ef migrations add <Name> --project src/Agora.Web --startup-project src/Agora.Web
```

Run non-integration tests with:

```powershell
dotnet test --filter "Category!=Integration"
```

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

Set the broker password in **Agora.Web** User Secrets; the tracked configuration deliberately contains no password. The local broker username defaults to `argus`, matching `.env.example`—use the username configured in your local untracked `.env` if it differs.

```powershell
dotnet user-secrets set "Argus:RabbitMq:Password" "<your-rabbitmq-password>" --project src/Agora.Web
```

For integration verification, start `rabbitmq` and `sqlserver` with Docker, then run Argus.Web and Agora.Web separately. Confirm the seeded `agora` ClientApps row in ArgusDb receives a recent heartbeat and becomes Healthy; browse Agora to produce metrics. Stop RabbitMQ while Agora remains running and confirm pages still work, then restart RabbitMQ and confirm subsequent heartbeats resume. The Argus homepage is intentionally only a placeholder; use database or message-level verification until its dashboard task is complete.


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


## Docker Compose local demonstration (AA-51)

The project uses Docker Compose to build and run Agora, Argus, RabbitMQ, and SQL Server 2022.

### Prerequisites
- Docker Desktop with Linux containers enabled
- Docker Compose

### Setup

1. Copy the environment template:

   ```powershell
   Copy-Item .env.example .env
   ```

2. Open the untracked `.env` file and configure `RABBITMQ_USER`. Replace every password placeholder with a unique, strong password:

   - `RABBITMQ_PASSWORD`
   - `MSSQL_SA_PASSWORD`
   - `AGORA_ADMIN_PASSWORD`
   - `AGORA_MODERATOR_PASSWORD`
   - `AGORA_MEMBER_PASSWORD`
   - `ARGUS_ADMIN_PASSWORD`
   - `ARGUS_OPERATOR_PASSWORD`

   SQL Server requires a sufficiently complex SA password. Seeded Identity accounts must also satisfy the application's password policy. Do not reuse the published demonstration credentials.

3. After configuring `.env`, build and start the complete platform:

   ```powershell
   docker compose up -d --build
   ```

4. Verify containers and inspect startup logs:

   ```powershell
   docker compose ps
   docker compose logs --tail=100 agora argus
   ```

### Service Connections

| Service | Address |
|---|---|
| RabbitMQ AMQP | localhost:5672 |
| RabbitMQ Management UI | http://localhost:15672 |
| SQL Server | tcp:127.0.0.1,1433 |
| Agora | http://localhost:5001 |
| Argus | http://localhost:5002 |

RabbitMQ Management uses the credentials from `.env`.

SQL Server uses SQL Authentication with username `sa`
and the password from `MSSQL_SA_PASSWORD`.
For local development, enable Trust Server Certificate.

### Data Persistence

RabbitMQ and SQL Server use named Docker volumes
to preserve their data between container restarts.

Restart only the web applications with:

```powershell
docker compose restart agora argus
```

Agora and Argus are connected to separate Docker bridge networks, while RabbitMQ and SQL Server are connected to both. Application messaging uses RabbitMQ. These networks are not intended to enforce strict network isolation. The original DemoClient component is intentionally excluded by team decision.

### Stopping Services

```powershell
docker compose down
```

This stops the services without deleting their volumes.

**Security:** `.env` is Git-ignored and must never be committed.
Only `.env.example` is included in the repository.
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
