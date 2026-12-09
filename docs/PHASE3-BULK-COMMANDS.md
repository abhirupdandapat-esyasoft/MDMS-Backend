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
