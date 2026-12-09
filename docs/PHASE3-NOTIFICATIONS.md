# Phase 3 - Automatic Notifications

MDMS generates in-app notifications for billing,
payments and automatic meter alerts.

A background dispatcher delivers eligible notifications
through Gmail SMTP and TextBee SMS.

## Supported Events

- Monthly bill generation
- Payment due reminders
- Overdue bills
- Successful payments
- Automatic meter alerts
- Critical zone alerts
- Alert resolution

## Configuration

NotificationDispatch**Enabled=true
NotificationDispatch**EmailEnabled=true
NotificationDispatch**SmsEnabled=true
NotificationDispatch**IntervalSeconds=15
NotificationDispatch**BatchSize=20
NotificationDispatch**LookbackHours=24

The approved email recipient must be configured
through user secrets or environment variables.

SMTP credentials and TextBee credentials must
never be committed to Git.

## Preferences

Automatic external delivery requires enabled
enterprise, zone and user notification preferences.

Inactive accounts and inactive zones are excluded.

## Duplicate Protection

The dispatcher uses a PostgreSQL advisory lock
to prevent overlapping dispatcher instances.

Existing notification delivery attempts are checked
before making another external request.

## Delivery Status

Sent indicates provider acceptance.

Failed indicates a recorded unsuccessful or
unconfirmed delivery attempt.

Pending indicates an attempt without a final
recorded outcome.

Recorded failed and pending attempts are not
automatically resent.

## SMS Restrictions

The approved Indian mobile number restriction,
one-minute cooldown and daily limit of 20 attempts
are retained.

## Deployment

The backend must remain running for background
notification processing.

Gmail SMTP connectivity depends on the hosting
provider allowing outbound SMTP connections.
