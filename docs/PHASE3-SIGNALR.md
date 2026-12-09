# Phase 3 - SignalR Live Meter Readings

## Overview

MDMS uses ASP.NET Core SignalR to deliver committed
meter readings to authenticated React clients.

## Endpoint

http://localhost:5000/hubs/meters

## Event

MeterReadingsReceived

The event contains an array of live meter reading DTOs.

## Authentication

The existing JWT authentication and session validation
services are reused.

Connections are assigned to server-controlled groups
based on authenticated user claims.

## Groups

- meters:enterprise
- meters:zone:{zoneId}
- meters:customer:{zoneId}:{userId}

Clients cannot request arbitrary group memberships.

## Transport

Long Polling is currently enforced to reuse existing
HTTP authentication and session validation.

The connection is closed when authentication expires.

WebSocket support requires additional server-side
connection revocation controls.

## Start backend

```powershell
$env:MeterSimulator__Enabled = "true"
$env:MeterSimulator__IntervalSeconds = "15"

dotnet run --project src/MDMS.Api/MDMS.Api.csproj --launch-profile http
```

## Start frontend

```powershell
npm install
npm run dev
```

## Delivery behavior

Meter readings are broadcast only after the database
transaction commits.

Readings are grouped into batches for each authorized
recipient group.

Failed broadcasts do not roll back committed readings.

## Limitations

- SignalR messages are not a durable event queue.
- Missed readings are not automatically replayed.
- REST synchronization will be added separately.
- A single backend instance is assumed for broadcasting.
- Multi-instance deployment requires a SignalR backplane
  or another shared event distribution mechanism.
- Permission changes may have a short propagation delay.
