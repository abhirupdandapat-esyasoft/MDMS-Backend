# Phase 3 - Enterprise Policies

## Retention

Enterprise settings define data retention and
audit log retention in calendar months.

The retention service supports bounded batch
deletion and dry-run execution.

Meter readings are protected when:

- They belong to the current or previous billing month.
- A corresponding historical bill does not exist.
- They are the latest cumulative reading before
  the deletion cutoff for a meter.

Bills, payments, receipts and bill-day records
are not deleted.

## Manual cleanup

Preview:

.\scripts\retention-cleanup.ps1

Apply:

.\scripts\retention-cleanup.ps1 -Apply

Back up the database before applying cleanup.

## Automatic cleanup

Retention**Enabled=true
Retention**DryRun=false
Retention\_\_IntervalMinutes=60

Automatic cleanup is disabled by default.

## Session policy

The backend retrieves the latest Enterprise
inactivity timeout from PostgreSQL.

The React frontend checks session status every
five seconds.

Only explicit user activity extends inactivity
expiry.

Background data polling does not extend sessions.

## Password reset

New reset tokens use the Enterprise-configured
password reset expiration duration.

## Display policy

GET /api/policies/display

Authenticated users can retrieve the Enterprise
timezone, default language and currency.

React uses Intl.NumberFormat and
Intl.DateTimeFormat for display formatting.

Calendar-only dates are not shifted between
timezones.

## Currency

MDMS currently supports INR billing only.

The official tariff and Razorpay settlement
currency remain INR.

## Limitations

Retention cleanup permanently deletes eligible
records.

Historical readings required for missing bills
are preserved.

Financial records are excluded from cleanup.

Existing user-selected language preferences
are retained.
