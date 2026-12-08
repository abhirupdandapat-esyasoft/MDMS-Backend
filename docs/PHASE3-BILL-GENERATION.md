# Phase 3 - Monthly Bill Generation

## Billing Period

Bills are generated for completed calendar months.

Billing calendar timezone: Asia/Kolkata.
Database timestamps are stored in UTC.

The billing period end is used as the bill date.
The due date is the 12th of the following month.

## Generation Flow

1. Fetch active meters.
2. Check whether a bill already exists.
3. Retrieve actual PostgreSQL meter readings.
4. Aggregate interval consumption by local calendar date.
5. Validate daily reading availability.
6. Calculate monthly charges using ITariffService.
7. Persist Bill and BillDay records.
8. Create customer notification and audit log.
9. Commit the transaction.

## Duplicate Prevention

- PostgreSQL meter row lock.
- Existing bill lookup.
- Unique meter and billing period index.

## Missing Data

A missing reading day is not treated as zero consumption.

Generation fails for that meter and continues for others.

Partial-day interval completeness is not yet enforced.

## API

POST /api/billing/generate

Enterprise administrator access is required.

Request:

{
"year": 2026,
"month": 11
}

## CLI

dotnet run --project src/MDMS.Api/MDMS.Api.csproj -- --generate-bills 2026-11

## PowerShell

powershell -ExecutionPolicy Bypass -File scripts/generate-bills.ps1 -Month 2026-11

## Financial Calculation

All bill amounts are calculated using the central tariff engine.

Daily costs reconcile exactly with the monthly total.

## Notifications

An in-app notification is created in the same transaction.

External email and SMS delivery are handled separately.

## Automated Tests

dotnet test MDMS.slnx
