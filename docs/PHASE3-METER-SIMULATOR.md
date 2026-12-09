# Phase 3 - Meter Reading Simulator

## Overview

The MDMS backend includes a hosted background service
that generates synthetic smart meter readings.

It is intended for development, testing and demonstration
environments only.

## Features

- Configurable 10 to 30 second reading intervals.
- Residential, commercial and industrial demand profiles.
- Time-of-day consumption patterns.
- Random power variation.
- Configurable consumption spikes.
- Simulated communication gaps.
- Active meter filtering.
- Cumulative readings.
- PostgreSQL persistence.
- Transaction-level advisory locking.
- Meter row locking.
- Duplicate timestamp protection.
- Automatic background execution.

## Start the simulator

From the MDMS-Backend root:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:MeterSimulator__Enabled = "true"
$env:MeterSimulator__IntervalSeconds = "15"

dotnet run --project src/MDMS.Api/MDMS.Api.csproj --launch-profile http
```

## Disable the simulator

Stop the backend and run:

```powershell
$env:MeterSimulator__Enabled = "false"

dotnet run --project src/MDMS.Api/MDMS.Api.csproj --launch-profile http
```

## Configuration

| Setting           | Default |
| ----------------- | ------- |
| Enabled           | false   |
| IntervalSeconds   | 15      |
| MaxMetersPerTick  | 100     |
| SpikeProbability  | 0.02    |
| GapProbability    | 0.03    |
| ResidentialBaseKw | 1.0     |
| CommercialBaseKw  | 4.0     |
| IndustrialBaseKw  | 10.0    |

## Energy calculation

Energy in kWh is calculated as:

Power in kW multiplied by interval seconds divided by 3600.

Each reading contains interval consumption and a cumulative
meter reading.

## Database

The simulator uses the existing meters and meter_readings
tables. No additional migration is required.

## Test commands

```powershell
dotnet test MDMS.slnx --filter "FullyQualifiedName~MeterSimulationCalculatorTests"
```

## Limitations

- Generated readings are synthetic, not physical meter data.
- Use only a dedicated demo or development database.
- Synthetic readings contribute to billing calculations.
- Missed intervals are not backfilled.
- Large meter populations may require a larger batch size.
- Live frontend updates and alert evaluation are implemented
  separately.
