# Phase 3 - Live Meter Monitoring

## Overview

The MDMS React dashboards combine SignalR events
and periodic REST synchronization to display recent
electricity consumption readings.

## REST endpoints

GET /api/live-monitoring/meters

GET /api/live-monitoring/meters/{meterId}/readings

Supported query parameters:

- minutes: 1 to 60
- limit: 1 to 300

The meter options endpoint returns up to 500 meters
and supports meter-number search.

## Authorization

Existing ReadAccessScope queries are reused.

- Enterprise administrators can access all meters.
- Zone administrators can access authorized zone meters.
- Customers can access their own meters.

Unauthorized meter requests return HTTP 404.

## Frontend synchronization

- Initial REST history request.
- SignalR event processing.
- REST synchronization every 10 seconds after
  the previous request completes.
- Immediate synchronization after reconnection.
- Duplicate reading removal.
- Maximum 120 chart points.
- Stale-data detection after 45 seconds.

## Limitations

Power and simulated spike metadata are available
from live SignalR events but are not persisted in
the current meter_readings table.

Recent consumption is the sum of displayed points,
not necessarily the complete time-window total.

The simulator must only be used with demo data.

No new database migration is required.
