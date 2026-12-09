# Phase 3 - Bulk Meter Command Management

## Architecture

MDMS supports asynchronous meter command processing
using PostgreSQL, RabbitMQ and a separate .NET Worker.

## Projects

- MDMS.Api: REST API, authorization and publishing.
- MDMS.Contracts: Shared command contracts.
- MDMS.Worker: Background command execution (planned).

## Command types

- PingMeter
- RequestLatestReading

PingMeter simulates physical meter reachability.

RequestLatestReading retrieves the latest persisted
reading from the existing meter_readings table.

## Database

New tables:

- bulk_command_requests
- meter_commands
- command_outbox_messages

## Individual command lifecycle

Pending -> Queued -> Processing -> Succeeded/Failed

A command may return to Queued for a transient retry.

Pending may transition directly to Processing when
message consumption occurs before the publisher's
database status update.

## Parent request status

The parent status is derived from individual command
counts.

Possible statuses:

- Pending
- Processing
- Succeeded
- PartiallySucceeded
- Failed

## Transactional outbox

Bulk requests, individual commands and initial outbox
messages will be persisted in one database transaction.

Unpublished messages remain available for publishing
when RabbitMQ connectivity is restored.

Message delivery is at least once.

Worker-side idempotency is required.

## Security

Enterprise administrators may target eligible meters
across zones.

Zone administrators are restricted to their own zone.

Customers cannot submit bulk commands.

Dynamic permissions:

- commands.create
- commands.view
- commands.retry
- commands.export

## Recovery

Commands contain execution attempts, processing tokens
and lease expiry timestamps.

These fields support interrupted processing recovery
and protection against stale worker updates.

## Implementation progress

Chunk 21:
- Database foundation
- Shared contracts
- Entity configurations
- Lifecycle policy
- Command permission catalogue
- Unit tests

RabbitMQ integration and actual command execution
are implemented in subsequent chunks.

## Chunk 22 - RabbitMQ Integration

RabbitMQ runs locally using Docker.

### Start RabbitMQ

From the backend repository in PowerShell, set the broker credentials and use the same values for the API.

```powershell
$env:RABBITMQ_USERNAME = 'mdms'
$brokerPassword = Read-Host 'RabbitMQ password' -AsSecureString
$env:RABBITMQ_PASSWORD = [System.Net.NetworkCredential]::new('', $brokerPassword).Password

docker compose -f infrastructure/rabbitmq/compose.yml up -d --wait

@{
    'RabbitMq:Enabled' = 'true'
    'RabbitMq:UserName' = $env:RABBITMQ_USERNAME
    'RabbitMq:Password' = $env:RABBITMQ_PASSWORD
} | ConvertTo-Json -Compress | dotnet user-secrets set --project src/MDMS.Api/MDMS.Api.csproj
```

Use the existing broker password when reusing its persistent volume. RabbitMQ applies the Compose default credentials when the data directory is first initialized.

### Ports

- AMQP: localhost:5672
- Management Dashboard: localhost:15672

### Exchanges

- mdms.commands.exchange
- mdms.commands.dead-letter.exchange

Both exchanges are durable direct exchanges.

### Queues

- mdms.meter.commands
- mdms.meter.commands.dead-letter

Both queues are durable.

### Routing keys

- meter.command.execute
- meter.command.failed

### Message serialization

Shared MDMS.Contracts serializer uses:

- UTF-8 JSON
- camelCase property names
- string enum values
- UTC timestamps
- schema version validation

### Publishing

RabbitMQ.Client 7 asynchronous APIs.

The publisher uses:

- Shared TCP connection
- Independent publishing channels
- Publisher confirmations
- Persistent messages
- Mandatory routing
- Publishing timeouts
- Correlation IDs

### Verification

Run the Development-only diagnostic.

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet run --project src/MDMS.Api/MDMS.Api.csproj --no-launch-profile -- --test-rabbitmq
```

The diagnostic uses a temporary exclusive queue
to verify publishing, receiving and acknowledgement.

### Security

Credentials are stored in .NET User Secrets
or environment variables.

RabbitMQ ports are bound to localhost.

### Limitations

The bulk command API and transactional outbox
dispatcher are implemented in Chunk 23.

The separate consumer Worker is implemented
in Chunk 24.

RabbitMQ delivery is at least once.

Worker-side idempotency remains necessary.

## Chunk 23 - Bulk Command API and Transactional Outbox

### Endpoints

POST /api/bulk-commands

GET /api/bulk-commands

GET /api/bulk-commands/{requestId}

### Authorization

Enterprise administrators can submit commands.

Zone administrators require bulk-commands.create.

Zone administrators require bulk-commands.view
to access command history.

Customers cannot access administrative commands.

Zone-level requests are restricted to their own zone.

### Idempotency

The Idempotency-Key header is required.

A SHA-256 fingerprint identifies the command type
and normalized meter identifiers.

Repeated requests return the existing request.

Conflicting payloads return HTTP 409.

### Database transaction

The following records are persisted atomically:

- Bulk command request
- Individual meter commands
- Outbox messages
- Audit log

### Outbox publisher

The background dispatcher polls PostgreSQL.

Messages are claimed using conditional atomic updates.

A temporary lease prevents simultaneous ownership.

Messages are published using RabbitMQ publisher
confirmations.

PublishedAt is recorded after broker confirmation.

Failed publishing uses exponential retry backoff.

### Reliability

RabbitMQ outages do not prevent database submission.

Expired leases allow recovery after process failure.

Duplicate publication remains possible.

Worker-side idempotency is required.

### Development

Enable RabbitMq:Enabled and CommandOutbox:Enabled
using .NET User Secrets.

The separate consumer is implemented in Chunk 24.

## Chunk 24 - Separate Command Worker

MDMS.Worker is an independent .NET 10 Worker Service.

### Responsibilities

- Connect to RabbitMQ.
- Consume meter command messages.
- Validate message and database identifiers.
- Check meter and authorization scope.
- Execute simulated Ping Meter.
- Retrieve the latest stored meter reading.
- Persist command results.
- Derive parent bulk request status from persisted command states.
- Acknowledge messages after database commit.

### Reliability

Manual acknowledgement is enabled.

Completed commands are not executed again.

PostgreSQL transactions protect command results.

Advisory locks serialize commands belonging to
the same bulk request.

Malformed messages are rejected and dead-lettered.

Unexpected processing failures are requeued.

The Worker reconnects after RabbitMQ disconnection.

### Configuration

The Worker uses its own User Secrets.

It connects to the same PostgreSQL database
and RabbitMQ broker as MDMS.Api.

Set DOTNET_ENVIRONMENT to Development.

### Run

dotnet run --project src/MDMS.Worker/MDMS.Worker.csproj --no-launch-profile

### Limitations

Ping Meter uses simulated reachability.

No physical smart-meter protocol is implemented.

Processing status is transactional and may not
be externally visible before completion.

Bounded execution retries and persistent attempt
tracking are introduced in the next chunk.

## Chunk 25 - Command Reliability

### Execution Lifecycle

Each meter command maintains:

- AttemptCount
- StartedAt
- LastAttemptAt
- CompletedAt
- LeaseExpiresAt
- ProcessingToken
- ExecutionDurationMs

### Retry Policy

Maximum execution attempts: 3.

Execution timeout: 20 seconds.

Processing lease: 60 seconds.

Retry delays use exponential backoff.

Transient execution failures are retried.

Permanent business failures are recorded immediately.

Database persistence failures preserve message
recoverability through RabbitMQ redelivery.

### Transaction Boundaries

Transaction 1 claims the command and commits
the Processing state.

Execution occurs outside the claim transaction.

Transaction 2 verifies execution ownership,
persists results, updates the parent request
and records a completion audit event.

RabbitMQ acknowledgement occurs only after
safe database persistence.

### Interrupted Execution

Unacknowledged messages are redelivered.

Expired processing leases allow another
execution attempt.

Processing tokens prevent stale executions
from overwriting newer results.

### Duplicate Protection

Terminal commands are acknowledged without
being executed again.

### Limitations

Retry waiting currently occurs inside the
consumer callback.

A delayed retry queue may be introduced
for higher-throughput deployments.

Recovery depends on RabbitMQ retaining
and redelivering the original message.

Execution duration includes retry waiting
and interrupted execution time.
