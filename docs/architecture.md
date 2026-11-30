# Architecture

Two independent systems that never call each other directly and never share a database. They talk **only through RabbitMQ**.

- **Agora** (`src/Agora.Web`): a community forum with moderation. It is Argus's first client.
- **Argus** (`src/Argus.Web`): a health-monitoring and analytics platform that any app can plug into.
- **Argus.Contracts** (`src/Argus.Contracts`): the shared message classes and the RabbitMQ topology. It is the only code both sides share.
- **Argus.Client** (`src/Argus.Client`): the SDK a client app adds with `AddArgus(...)`. It sends heartbeats, errors and activity, and receives Argus's messages.

## Diagram

```mermaid
flowchart LR
    subgraph agoranet["Docker network: agora-net"]
        Agora["Agora.Web<br/>forum + moderation<br/>+ Argus.Client SDK"]
    end

    subgraph argusnet["Docker network: argus-net"]
        Argus["Argus.Web<br/>status board, incidents,<br/>dashboards, insights"]
    end

    subgraph shared["On both networks"]
        subgraph mq["RabbitMQ"]
            ingest{{"argus.ingest<br/>(topic)"}}
            outbound{{"argus.outbound<br/>(topic)"}}
            dlx{{"argus.dlx<br/>(direct)"}}
            qhealth[["argus.health"]]
            qanalytics[["argus.analytics"]]
            qinbox[["agora.inbox"]]
            qdead[["argus.dead"]]
            qagoradead[["agora.dead"]]
        end
        subgraph sql["SQL Server"]
            AgoraDb[("AgoraDb")]
            ArgusDb[("ArgusDb")]
        end
    end

    Gemini(["Google Gemini API<br/>(HTTPS, outside Docker)"])
    Browser(["Browsers"])

    Agora -- "health.* / analytics.activity" --> ingest
    ingest -- "health.*" --> qhealth
    ingest -- "analytics.*" --> qanalytics
    qhealth --> Argus
    qanalytics --> Argus

    Argus -- "agora.health.status<br/>agora.health.maintenance<br/>agora.insights.published" --> outbound
    outbound -- "agora.#" --> qinbox
    qinbox --> Agora

    qhealth -. "after 3 failed deliveries" .-> dlx
    qanalytics -.-> dlx
    qinbox -.-> dlx
    dlx -.-> qdead
    dlx -.-> qagoradead

    Agora --- AgoraDb
    Argus --- ArgusDb
    Agora -- "AI report check" --> Gemini
    Argus -- "AI insights" --> Gemini
    Browser -- "HTTP + SignalR" --> Agora
    Browser -- "HTTP + SignalR" --> Argus
```

Every further client gets the same pair of queues: `{clientId}.inbox` and `{clientId}.dead`. The `demo` client app is seeded in Argus for that purpose.

## Who owns what

| Part | Owns | Never touches |
|---|---|---|
| Agora.Web | `AgoraDb`: users, forums, posts, comments, likes, reports, rules, and the Argus messages it received | `ArgusDb` |
| Argus.Web | `ArgusDb`: client apps, heartbeats, incidents, errors, data points, chart definitions, insights, operator accounts and assignments | `AgoraDb`, Agora's content |
| RabbitMQ | 3 exchanges and 4 queues per side (see [messages.md](messages.md)) | |
| Gemini | Called over HTTPS with an API key from user-secrets / `.env` | |

Each app has its own Identity database and its own login cookie, so logging in to one doesn't log you in to, or out of, the other.

## Main flows

1. **Startup.** The SDK declares the topology (`ArgusTopology`), then sends `ClientStarted`. Argus marks the client Healthy.
2. **Heartbeat.** Every 10 s the SDK sends a `Heartbeat`: the DB check, memory, uptime, requests, errors, average response time and gauges. Argus stores it and works out the status: Healthy, Degraded or Down.
3. **Silence.** `HealthWatchdog` checks every 10 s. A client whose heartbeats stopped becomes **Down** and an incident opens. A clean shutdown sends `ClientStopping` instead, so the client shows **Stopped**, not Down.
4. **Status change.** Argus saves the incident first, then:
   - pushes it to open Argus pages over SignalR, but only to the client's Operators and the Admins;
   - sends `HealthStatusChanged` to the client's inbox.
5. **Errors.** The SDK middleware catches unhandled exceptions and sends `ErrorReported`. Argus lists them on the Errors page.
6. **Analytics.** Agora calls `IArgusTracker.TrackAsync("post.liked", …)`, which sends `ActivityRecorded`. Argus stores a data point. Charts are built from data points with one generic query: count, sum, average, min or max, per bucket or grouped. New event names get a chart automatically.
7. **Maintenance.** An Operator switches it on in Argus, which sends `MaintenanceModeChanged`. Agora saves it and shows a banner to its users live.
8. **AI insights.** An Operator clicks Generate. Argus summarises the last 7 days, Gemini returns 3–5 suggestions as JSON, and Argus saves them and sends each one as `InsightPublished`. They are advisory only: Argus never acts on a client's content.

## Design decisions (for the oral)

- **Messaging, not HTTP between the systems.**
  - If Argus is down, Agora keeps working and its messages wait in the queue.
  - If RabbitMQ is down, the SDK logs "not sent" and Agora still works.
  - A missed heartbeat is acceptable: heartbeats expire after 30 s, so stale ones are never processed late.
- **Topic exchanges with routing keys.**
  - Argus binds `health.*` and `analytics.*`.
  - Each client binds `{clientId}.#`, so a client only ever receives its own messages.
- **Quorum queues, 3 attempts, then a dead queue.** A message that keeps failing (a "poison message") is parked for inspection instead of looping forever. The consumer counts attempts in a header.
- **Idempotent consumers.** Every message has a `MessageId`.
  - Argus records the processed ids (`ProcessedMessages`) and skips redeliveries.
  - Agora uses a unique `MessageId` per received event.
  - RabbitMQ delivers at least once, so duplicates are expected.
- **Both sides declare the same topology.** Declaring an existing exchange or queue with the same settings does nothing, so start order doesn't matter.
- **Layers.** Controllers → services (rules) → repositories (EF Core). Tests use SQLite in memory.
- **Access control.**
  - In Argus, Admins see every client and Operators only the clients assigned to them. This applies to every page, every id in a URL and every live update. "Not yours" is a 404, the same as "doesn't exist".
  - In Agora, the roles are Admin, Moderator and Member.
