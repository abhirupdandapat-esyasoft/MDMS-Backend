# Phase 3 - Comprehensive Audit Trail

MDMS records important business and authentication
activities in the PostgreSQL audit_logs table.

## Recorded activities

- Successful login and logout
- Failed authentication attempts
- Customer creation and modification
- Account activation and deactivation
- Meter creation and modification
- Zone management
- CSV imports
- CSV and PDF exports
- Bill generation
- Verified payment settlement
- Alert acknowledgement and resolution
- Enterprise and zone settings changes

## Audit fields

- Actor ID
- Zone ID
- Action
- Resource type
- Resource ID
- Description
- Result
- Previous values
- New values
- UTC timestamp

## Transaction consistency

Successful business mutations and their audit
records are committed together where supported
by the existing business transaction.

Standalone authentication failures and export
events use an independent audit writer.

## Authorization

Only Enterprise Admins can retrieve the
enterprise audit trail.

## Security

Passwords, password hashes, access tokens,
session identifiers, API keys and payment
signatures must not be recorded.

## Filtering

The Enterprise audit page supports:

- Actor search
- Action
- Resource
- Result
- Date range
- Sorting
- Server-side pagination

## Exports

CSV and PDF exports use the selected filters.

Detailed JSON snapshots are available in the
authorized audit details interface.

## Retention

Enterprise-configured audit retention is
implemented separately in Phase 3 Chunk 19.
