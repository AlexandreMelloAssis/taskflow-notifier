# TaskFlow Notifier

![CI](https://github.com/AlexandreMelloAssis/taskflow-notifier/actions/workflows/ci.yml/badge.svg)

A minimal .NET 8 worker service that demonstrates event-driven, decoupled architecture: it subscribes to task lifecycle events published by [taskflow-api](https://github.com/AlexandreMelloAssis/taskflow-api) over RabbitMQ and reacts to them — standing in for a notification/audit service in a small microservices setup.

## What it does

- Declares a durable queue bound to the `taskflow.events` topic exchange (the same exchange [taskflow-api](https://github.com/AlexandreMelloAssis/taskflow-api) publishes to)
- Binds with routing key pattern `task.*`, so it receives both `task.created` and `task.completed` events
- Logs each event it receives (a real implementation might send an email/Slack message, write to an audit trail, or update a read-model/analytics store)

## Why this exists

This project is intentionally small — its point is the *pattern*, not the payload:

- **Decoupling**: taskflow-api never knows this service exists. It publishes an event and moves on; if this consumer is down, the API is unaffected (see taskflow-api's README on messaging-as-a-side-channel).
- **Independent deployability**: this worker can be built, deployed, scaled, and restarted independently of the API and the web front end.
- **Topic exchange routing**: other consumers could bind to the same exchange with different routing key patterns (e.g., only `task.completed`, for a service that only cares about completions) without touching this code.

## Tech stack

- .NET 8 Worker Service (`BackgroundService` + Generic Host)
- RabbitMQ.Client
- Docker + Docker Compose

## Running

### Standalone (with its own RabbitMQ, for a quick look)

```bash
docker compose up --build
```

This starts the worker plus its own RabbitMQ instance. Without a producer, it will just sit and log that it's connected and listening — to see it actually process events, run it against [taskflow-api](https://github.com/AlexandreMelloAssis/taskflow-api)'s RabbitMQ instance instead (see below).

### Against taskflow-api's RabbitMQ

1. Start taskflow-api's stack: `docker compose up --build` in the [taskflow-api](https://github.com/AlexandreMelloAssis/taskflow-api) repo (this provisions RabbitMQ).
2. Run this worker locally, pointing at that broker:

   ```bash
   dotnet run
   ```

   By default it looks for RabbitMQ at `localhost:5672` (see `appsettings.json`), which matches the port taskflow-api's Docker Compose exposes.
3. Create or complete a task via taskflow-api (or [taskflow-web](https://github.com/AlexandreMelloAssis/taskflow-web)) and watch this service log the event.

## Related projects

- [taskflow-api](https://github.com/AlexandreMelloAssis/taskflow-api) — publishes the `task.created` / `task.completed` events this service consumes.
- [taskflow-web](https://github.com/AlexandreMelloAssis/taskflow-web) — Angular front end for taskflow-api.

## Possible next steps

- Replace the log statement with a real side effect (email, Slack webhook, audit log table)
- Add a dead-letter queue for messages that fail processing
- Add retry/backoff policy for the initial RabbitMQ connection instead of failing fast on startup
