using MDMS.Api.Common.Simulation;
using MDMS.Api.Configuration;
using MDMS.Api.Data;
using MDMS.Api.Models;
using MDMS.Api.Services.Interfaces;
using MDMS.Api.DTOs.LiveReadings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MDMS.Api.Services.Implementations;

public sealed class MeterSimulatorService
    : IMeterSimulatorService
{
    private readonly ApplicationDbContext _db;

    private readonly MeterSimulatorOptions _options;

    private readonly ILogger<MeterSimulatorService> _logger;

    private const long SimulatorLockKey = 73120012001L;

    private readonly IMeterReadingBroadcaster _broadcaster;

    public MeterSimulatorService(
    ApplicationDbContext db,
    IOptions<MeterSimulatorOptions> options,
    ILogger<MeterSimulatorService> logger,
    IMeterReadingBroadcaster broadcaster)
        {
            _db = db;
            _options = options.Value;
            _logger = logger;
            _broadcaster = broadcaster;
        }

    public async Task<MeterSimulationResult>
        GenerateReadingsAsync(
            CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            return new MeterSimulationResult(
                0, 0, 0, 0, 0m, false);
        }

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                cancellationToken);

        var lockAcquired = await _db.Database
            .SqlQuery<bool>(
                $"""
                SELECT pg_try_advisory_xact_lock(
                    {SimulatorLockKey}
                ) AS "Value"
                """)
            .SingleAsync(cancellationToken);

        if (!lockAcquired)
        {
            return new MeterSimulationResult(
                0, 0, 0, 0, 0m, false);
        }

        var now = DateTime.UtcNow;

        var intervalSeconds = _options.IntervalSeconds;

        var earliestAllowedReading =
            now.AddSeconds(-intervalSeconds);

        var localHour = now.AddMinutes(330).Hour;

        var meterIds = await _db.Meters
            .AsNoTracking()
            .Where(x =>
                x.IsActive &&
                (
                    x.LastReadingAt == null ||
                    x.LastReadingAt <= earliestAllowedReading
                ))
            .OrderBy(x => x.LastReadingAt.HasValue)
            .ThenBy(x => x.LastReadingAt)
            .ThenBy(x => x.Id)
            .Select(x => x.Id)
            .Take(_options.MaxMetersPerTick)
            .ToListAsync(cancellationToken);

        var generated = 0;

        var skipped = 0;

        var spikes = 0;

        decimal totalConsumption = 0m;

        var liveReadings =
            new List<LiveMeterReadingEnvelope>();

        foreach (var meterId in meterIds)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var lockedMeters = await _db.Meters
                .FromSqlInterpolated(
                    $"""
                    SELECT *
                    FROM meters
                    WHERE "Id" = {meterId}
                    FOR UPDATE SKIP LOCKED
                    """)
                .ToListAsync(cancellationToken);

            var meter = lockedMeters.SingleOrDefault();

            if (meter is null || !meter.IsActive)
            {
                skipped++;
                continue;
            }

            if (meter.LastReadingAt.HasValue &&
                meter.LastReadingAt.Value >
                    earliestAllowedReading)
            {
                skipped++;
                continue;
            }

            var latestReading = await _db.MeterReadings
                .AsNoTracking()
                .Where(x => x.MeterId == meter.Id)
                .OrderByDescending(x => x.Timestamp)
                .Select(x => new
                {
                    x.Timestamp,
                    x.CumulativeReading
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (latestReading is not null &&
                latestReading.Timestamp >
                    earliestAllowedReading)
            {
                skipped++;
                continue;
            }

            if (Random.Shared.NextDouble() <
                _options.GapProbability)
            {
                skipped++;
                continue;
            }

            var isSpike =
                Random.Shared.NextDouble() <
                _options.SpikeProbability;

            var variationSample =
                Random.Shared.NextDouble();

            var powerKw =
                MeterSimulationCalculator.CalculatePowerKw(
                    meter.TariffCategory,
                    localHour,
                    _options,
                    variationSample,
                    isSpike);

            var consumptionKwh =
                MeterSimulationCalculator.CalculateEnergyKwh(
                    powerKw,
                    intervalSeconds);

            var previousReading = Math.Max(
                meter.LastReading,
                latestReading?.CumulativeReading ?? 0m);

            var cumulativeReading =
                MeterSimulationCalculator
                    .CalculateCumulativeReading(
                        previousReading,
                        consumptionKwh);

            var reading = new MeterReading
            {
                MeterId = meter.Id,

                Timestamp = now,

                ConsumptionKwh = consumptionKwh,

                CumulativeReading = cumulativeReading
            };

            _db.MeterReadings.Add(reading);

            meter.LastReading = cumulativeReading;

            meter.LastReadingAt = now;

            meter.UpdatedAt = now;

            liveReadings.Add(
                new LiveMeterReadingEnvelope(
                    meter.OwnerId,
                    new LiveMeterReadingDto(
                        meter.Id,
                        meter.MeterNumber,
                        meter.ZoneId,
                        now,
                        consumptionKwh,
                        cumulativeReading,
                        powerKw,
                        true,
                        isSpike)));

            generated++;

            totalConsumption += consumptionKwh;

            if (isSpike)
            {
                spikes++;

                _logger.LogInformation(
                    "Simulated consumption spike for meter " +
                    "{MeterNumber}. Power: {PowerKw} kW, " +
                    "Consumption: {ConsumptionKwh} kWh",
                    meter.MeterNumber,
                    powerKw,
                    consumptionKwh);
            }
        }

        if (generated > 0)
{
    await _db.SaveChangesAsync(
        cancellationToken);
}

await transaction.CommitAsync(
    cancellationToken);

    if (liveReadings.Count > 0)
    {
        try
        {
            await _broadcaster.BroadcastAsync(
                liveReadings,
                cancellationToken);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "Meter readings were saved successfully, " +
                "but live broadcasting failed.");
        }
    }

    return new MeterSimulationResult(
        meterIds.Count,
        generated,
        skipped,
        spikes,
        totalConsumption,
        true);
        }
}