# Notification Outbox Worker

## Processing model
- An opt-in ASP.NET Core hosted worker polls PostgreSQL at a configurable interval.
- Each claim is a short transaction using `FOR UPDATE SKIP LOCKED`; the row is moved to `Processing` before the provider call.
- A batch is bounded to 20 claims per poll.
- Processing claims older than five minutes are eligible for recovery after a worker interruption.
- The provider remains fake-only. A successful fake response means accepted by the test adapter, not delivered to a real recipient.
- Retry state and attempt history are persisted by the existing dispatcher.

## Configuration
- `Notifications:WorkerEnabled` defaults to `false`; explicitly enable it in a controlled non-production environment.
- `Notifications:PollIntervalSeconds` is clamped to 1–60 seconds.
- Apply SQL script `007_notification_worker.sql` after `006_notification_outbox.sql`.

## Reliability boundaries
- PostgreSQL row locking prevents two workers from claiming the same available row concurrently.
- A worker crash after the fake provider accepts but before the database state is committed can cause a later retry. Delivery remains at-least-once, not exactly-once.
- The five-minute stale-claim timeout is a recovery heuristic; it must exceed the maximum provider execution timeout when real adapters are eventually approved.
- PostgreSQL concurrency and crash-recovery integration tests remain required before production use.
