# Message catalogue

Every message derives from `ArgusMessage` (`src/Argus.Contracts`) and is sent as JSON. The fields every message carries:

| Field | Meaning |
|---|---|
| `MessageId` | A new Guid per message. Consumers use it to skip duplicates. |
| `ClientId` | The client the message is from or for, e.g. `agora`. |
| `OccurredAt` | When it happened at the sender, in UTC. |

## Messages

| # | Message | Direction | Exchange | Routing key | Queue | Main fields | Sent by → handled by |
|---|---|---|---|---|---|---|---|
| 1 | `ClientStarted` | Client → Argus | `argus.ingest` | `health.started` | `argus.health` | `Version`, `Environment`, `MachineName` | SDK `ArgusHeartbeatService` → `HealthConsumer` |
| 2 | `Heartbeat` | Client → Argus | `argus.ingest` | `health.heartbeat` | `argus.health` | `DbHealthy`, `DbResponseMs`, `MemoryMb`, `UptimeSec`, `Requests`, `Errors`, `AvgResponseMs`, `Gauges` | SDK `ArgusHeartbeatService` (every 10 s, expires after 30 s) → `HealthConsumer` |
| 3 | `ClientStopping` | Client → Argus | `argus.ingest` | `health.stopping` | `argus.health` | `Reason` | SDK `ArgusHeartbeatService` on shutdown → `HealthConsumer` |
| 4 | `ErrorReported` | Client → Argus | `argus.ingest` | `health.error` | `argus.health` | `Message`, `ExceptionType`, `Path` | SDK `ArgusMetricsMiddleware` → `HealthConsumer` |
| 5 | `ActivityRecorded` | Client → Argus | `argus.ingest` | `analytics.activity` | `argus.analytics` | `EventType`, `Value`, `Dimension`, `TargetId`, `TargetLabel`, `ActorId` | `IArgusTracker.TrackAsync` → `AnalyticsConsumer` |
| 6 | `HealthStatusChanged` | Argus → client | `argus.outbound` | `{clientId}.health.status` | `{clientId}.inbox` | `OldStatus`, `NewStatus`, `Reason`, `IncidentId` | `HealthService` → SDK `ArgusInboxConsumer` → `OnHealthStatusChanged` |
| 7 | `MaintenanceModeChanged` | Argus → client | `argus.outbound` | `{clientId}.health.maintenance` | `{clientId}.inbox` | `Enabled`, `Message` | `ClientAppService` → SDK `ArgusInboxConsumer` → `OnMaintenanceModeChanged` |
| 8 | `InsightPublished` | Argus → client | `argus.outbound` | `{clientId}.insights.published` | `{clientId}.inbox` | `Title`, `Detail`, `Severity` (Info / Warning / Critical) | `InsightService` → SDK `ArgusInboxConsumer` → `OnInsightPublished` |

`HealthStatus` has the values Unknown, Healthy, Degraded, Down and Stopped. Maintenance isn't a status: it is a separate flag on the client app.

## Events Agora sends as `ActivityRecorded`

| `EventType` | When | `Dimension` / target |
|---|---|---|
| `user.registered` | A user signs up | the user is the actor |
| `Forum.Added`, `forum.approved`, `forum.rejected` | A forum is created, approved or rejected | the forum |
| `Post.Added` | A post is created | the forum / the post |
| `Comment.Added` | A comment is added | the forum / the post |
| `post.liked`, `post.unliked` | A like is added or removed | the forum / the post |
| `content.reported` | A post is reported | the forum / the post |
| `content.removed` | A post is removed (by its author or a moderator) | the forum / the post |
| `user.banned` | A moderator or admin bans a user | target is the banned user |
| `subscription.purchased` | A user buys Pro | `Value` is the price |

Argus needs no code for a new event name. It stores the event as a data point and adds a chart for it the first time it sees the name.

## Topology (`ArgusTopology`)

| Exchange | Type | Purpose |
|---|---|---|
| `argus.ingest` | topic | everything a client sends to Argus |
| `argus.outbound` | topic | everything Argus sends to a client; routing keys start with the `ClientId` |
| `argus.dlx` | direct | dead letters |

| Queue | Bound to | Binding key | On failure |
|---|---|---|---|
| `argus.health` | `argus.ingest` | `health.*` | → `argus.dead` |
| `argus.analytics` | `argus.ingest` | `analytics.*` | → `argus.dead` |
| `argus.dead` | `argus.dlx` | `argus.dead` | (end) |
| `{clientId}.inbox` | `argus.outbound` | `{clientId}.#` | → `{clientId}.dead` |
| `{clientId}.dead` | `argus.dlx` | `{clientId}.dead` | (end) |

All queues are durable **quorum** queues with a dead-letter exchange.

**Retries** are handled by `ArgusConsumer`, the base class of every consumer:
- A handler that throws gets its message republished to the back of the same queue, with an `x-retry-count` header + 1, and the original is acked.
- RabbitMQ 4 doesn't count nack-and-requeue as a failure, so the consumer counts the attempts itself.
- On the 3rd failure the message is nacked without requeue. The queue then dead-letters it through `argus.dlx` to its dead queue, where it can be inspected in the RabbitMQ Management UI.
- A message that can't be deserialized goes to the dead queue at once.
- `x-delivery-limit = 3` is a backstop on top of this.

## Delivery guarantees

- **At least once.** A consumer acks only after its handler succeeds. A crash before the ack means redelivery.
- **Duplicates are harmless.**
  - Argus records each processed `MessageId` in `ProcessedMessages`, in the same save as the data.
  - Agora stores each received event with a unique `MessageId`.
- **Saved, then sent.** Argus saves an incident, a maintenance switch or an insight before publishing it. A client never receives something Argus didn't store.
- **Sending never breaks the client.** `ArgusSender` logs and carries on when RabbitMQ is unreachable. The connection reconnects by itself.
