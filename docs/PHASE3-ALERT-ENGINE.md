# Phase 3 - Automatic Alert Engine

## Overview

The backend periodically evaluates active electricity
meters using persisted readings and zone-specific
thresholds.

## Rules

- High consumption: rolling consumption exceeds
  the zone's maximum threshold.
- Low consumption: rolling consumption is below
  the minimum threshold with sufficient history.
- Abnormal reading frequency: reading count exceeds
  the configured maximum within the frequency window.
- Inactive meter: no reading has been received
  for the configured number of days.

## Defaults

- Evaluation interval: 15 seconds
- Consumption window: 24 hours
- Minimum history: 20 hours
- Frequency window: 15 seconds
- Batch size: 100 meters
- Critical consumption multiplier: 2

## Duplicate prevention

Unresolved alerts are identified by MeterId and RuleKey.

Existing Open or Acknowledged alerts are updated
rather than duplicated.

The PostgreSQL filtered unique index provides
database-level duplicate protection.

## API

GET /api/alert-engine/status

POST /api/alert-engine/evaluate

Both endpoints require Enterprise Admin authorization.

## Testing

AlertRuleEvaluatorTests contains 13 unit tests.

## Limitations

Evaluation is periodic rather than directly triggered
by every individual reading.

Very short frequency bursts may be missed between
evaluation cycles.

Historical coverage is estimated using reading
timestamps and does not guarantee complete readings.

Resolved alerts may reopen as new alerts if the
underlying rule remains violated.

Notification delivery and enhanced alert lifecycle
management are implemented in subsequent chunks.

No new database migration is required.
