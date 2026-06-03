# Time Tracking Service

ASP.NET Core 8 service for employee work-time tracking via NFC cards.

## Overview

The active solution contains three projects:

- `src/TimeTracking.Api`  
  Web API with classic `Program` / `Startup` / MVC controllers, request and response DTOs, services, repositories, Swagger, validation, and RabbitMQ publishing.
- `src/TimeTracking.EntityFramework`  
  EF Core / Npgsql persistence, entity models, entity configurations, and migrations.
- `tests/TimeTracking.Tests`  
  Moq-based unit tests for card flow, work-time logic, statistics, and outbox behavior.

Main implementation details:

- PostgreSQL persistence through EF Core code-first.
- RabbitMQ topic exchange publishing through `IMessageProducer`.
- Transactional outbox with background dispatch.
- JSON responses in `snake_case`.
- Swagger generation plus Swagger UI.
- Enum-based `period` request fields for history and statistics.

## Run

Start the full stack:

```bash
docker compose up --build
```

Useful URLs:

- API: [http://localhost:8080](http://localhost:8080)
- Swagger UI: [http://localhost:8080/swagger](http://localhost:8080/swagger)
- Swagger JSON: [http://localhost:8080/swagger/v1/swagger.json](http://localhost:8080/swagger/v1/swagger.json)
- RabbitMQ management UI: [http://localhost:15672](http://localhost:15672)

RabbitMQ default credentials:

- Username: `guest`
- Password: `guest`

Stop containers:

```bash
docker compose down
```

Rebuild and relaunch after code changes:

```bash
docker compose down
docker compose up --build
```

## Local Development

Run tests locally:

```bash
dotnet test TimeTracking.sln
```

Build locally:

```bash
dotnet build TimeTracking.sln
```

The API applies EF migrations on startup when `Database:MigrateOnStartup=true`.

## Configuration

Main configuration keys:

- `ConnectionStrings:Postgres`
- `RabbitMq:Enabled`
- `RabbitMq:HostName`
- `RabbitMq:Port`
- `RabbitMq:UserName`
- `RabbitMq:Password`
- `RabbitMq:VirtualHost`
- `RabbitMq:ExchangeName`
- `TimeTracking:TimeZoneId`
- `TimeTracking:DefaultStatisticsPeriod`
- `TimeTracking:MaxLimit`
- `TimeTracking:AllowMultipleSessionsPerDay`
- `TimeTracking:AllowedArrivalGraceMinutes`
- `TimeTracking:AllowedDepartureGraceMinutes`
- `Database:MigrateOnStartup`
- `Outbox:BatchSize`
- `Outbox:MaxRetries`
- `Outbox:PollIntervalSeconds`

Docker uses PostgreSQL at `postgres:5432`. Local appsettings use `localhost:5432`.

## API Notes

- All endpoints consume and return `application/json`.
- All current business endpoints are `POST`.
- `days` uses ISO weekday numbers: Monday `1` through Sunday `7`.
- `/card/touch` requires a card to be assigned first.
- `POST /card/assign` is the card create / assign flow.
- History and statistics support either:
  `period`, or
  explicit `from` and `to`
- The `period` field is an enum serialized as `snake_case` string values:
  `week`, `month`, `year`, `all`

Work exclusion wire values:

- `late_arrival`
- `early_departure`
- `full_day`
- `vacation`
- `day_off`

## Endpoints

### Cards

`POST /card/assign`

```json
{ "user_id": 1, "card_uid": "04-a1-b2-c3" }
```

`POST /card/touch`

```json
{ "card_uid": "04-a1-b2-c3" }
```

`POST /card/delete`

```json
{ "card_uid": "04-a1-b2-c3" }
```

`POST /card/list_by_user`

```json
{ "user_id": 1 }
```

`POST /card/delete_all_by_user`

```json
{ "user_id": 1 }
```

### Work Time

`POST /work_time/set`

```json
{
  "user_id": 1,
  "start_time": "09:00",
  "end_time": "18:00",
  "days": [1, 2, 3, 4, 5],
  "free_schedule": false
}
```

`POST /work_time/get`

```json
{ "user_id": 1 }
```

`POST /work_time/add_exclusion`

```json
{
  "user_id": 1,
  "type_exclusion": "late_arrival",
  "start_datetime": "2026-06-03T09:00:00Z",
  "end_datetime": "2026-06-03T10:00:00Z"
}
```

`POST /work_time/get_exclusion`

```json
{ "user_id": 1 }
```

`POST /work_time/history_by_user`

```json
{ "user_id": 1, "period": "month", "limit": 100 }
```

`POST /work_time/history`

```json
{ "limit": 100, "period": "month" }
```

`POST /work_time/statistics_by_user`

```json
{ "user_id": 1, "period": "month" }
```

`POST /work_time/statistics`

```json
{ "limit": 100, "period": "month" }
```

Explicit date filtering example:

```json
{
  "limit": 100,
  "from": "2026-06-01T00:00:00Z",
  "to": "2026-07-01T00:00:00Z"
}
```

## Entity Framework

Persistence is isolated in `src/TimeTracking.EntityFramework`.

Create a migration:

```bash
dotnet ef migrations add MigrationName \
  --project src/TimeTracking.EntityFramework/TimeTracking.EntityFramework.csproj \
  --startup-project src/TimeTracking.EntityFramework/TimeTracking.EntityFramework.csproj \
  --context TimeTrackingDbContext
```

Apply migrations manually:

```bash
dotnet ef database update \
  --project src/TimeTracking.EntityFramework/TimeTracking.EntityFramework.csproj \
  --startup-project src/TimeTracking.EntityFramework/TimeTracking.EntityFramework.csproj \
  --context TimeTrackingDbContext
```

## Transactional Outbox

Write operations store business data and an `outbox_messages` row in the same EF transaction. `OutboxBackgroundService` publishes pending messages to RabbitMQ and marks them processed. Failed publishes increase `retry_count` until `Outbox:MaxRetries` is reached.

On cold Docker startup, the outbox worker tolerates the brief window before migrations create `outbox_messages`, then resumes polling normally.

## Events

Events are published to the configured RabbitMQ topic exchange using the event type as routing key:

- `card.assigned`
- `card.deleted`
- `card.deleted_all_by_user`
- `card.touched`
- `work_time.schedule_set`
- `work_time.exclusion_added`
