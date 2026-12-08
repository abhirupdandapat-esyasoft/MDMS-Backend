# Phase 3 - Billing Automation

## Overview

Billing automation uses a .NET BackgroundService and PostgreSQL.

No external scheduler is required.

## Configuration

BillingAutomation:Enabled
BillingAutomation:PollIntervalSeconds
BillingAutomation:ReminderDaysBeforeDue
BillingAutomation:RetryIntervalMinutes
BillingAutomation:CatchUpMonths

## Monthly Billing

The worker checks completed calendar months using Asia/Kolkata.

Execution history is stored in scheduled_job_executions.

Completed jobs are skipped.

Failed jobs are retried after the configured retry interval.

PostgreSQL advisory locks prevent concurrent monthly executions.

Individual bill generation is idempotent.

## Overdue Processing

An unpaid Phase 3 bill becomes overdue after its due date.

The official late fee is INR 25.

LateFeeAppliedAt and row locking prevent duplicate charges.

The final daily breakdown row is updated to preserve reconciliation.

Legacy bills are excluded from automatic financial modification.

## Payment Reminders

One in-app reminder is generated per bill within the configured
number of days before its due date.

## API

POST /api/billing/automation/run

POST /api/billing/automation/overdue

POST /api/billing/automation/reminders

Enterprise administrator authorization is required.

## Recovery

The worker executes immediately on startup.

Recent unfinished monthly jobs are retried.

The backend must be running for scheduled execution.

## Tests

dotnet test MDMS.slnx
