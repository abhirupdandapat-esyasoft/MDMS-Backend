# MDMS Phase 3 Backend Baseline

## Architecture

- ASP.NET Core .NET 10 Web API
- PostgreSQL
- Entity Framework Core
- JWT authentication
- Repository and Unit of Work
- Service-based business logic

## Existing Integrations

- Gmail SMTP using MailKit
- TextBee SMS
- CsvHelper
- PDFsharp-MigraDoc
- Swagger

## Phase 3 Planned Integrations

- Razorpay Test Mode
- SignalR
- Automatic billing engine
- Meter reading simulator
- Automatic alert engine
- Scheduled background jobs
- Dynamic permissions
- Financial and consumption analytics

## Verification

Run from the repository root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verify-backend.ps1 -CheckDatabase -RunArchitectureChecks
```

## Development Rules

- Preserve existing Phase 2 API contracts.
- Do not expose API secrets.
- Do not delete existing migrations.
- Back up the database before schema changes.
- Validate authorization on the backend.
- Use transactions for financial operations.
- Avoid duplicate business logic.
- Do not use real payment credentials or real money.

## Verification Status

Record local build, database, architecture and regression
test results before beginning Phase 3 implementation.
