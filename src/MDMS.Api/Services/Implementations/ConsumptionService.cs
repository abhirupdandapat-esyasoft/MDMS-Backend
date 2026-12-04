using MDMS.Api.Authorization;
using MDMS.Api.Common.Analytics;
using MDMS.Api.Common.Exceptions;
using MDMS.Api.DTOs.Analytics;
using MDMS.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Services.Implementations;

public sealed class ConsumptionService
    : IConsumptionService
{
    private readonly ReadAccessScope _scope;

    public ConsumptionService(
        ReadAccessScope scope)
    {
        _scope = scope;
    }

    private static DateTime ToUtc(
        DateOnly date)
    {
        return date.ToDateTime(
                TimeOnly.MinValue,
                DateTimeKind.Utc)
            .AddMinutes(-330);
    }

    public async Task<ConsumptionResult> GetAsync(
        ConsumptionRequest request,
        CancellationToken ct = default)
    {
        var range = request.Range
            .Trim()
            .ToLowerInvariant();

        if (range is not
            ("day" or "week" or "month" or "year"))
        {
            throw new RequestValidationException(
                "Invalid consumption range.");
        }

        if (request.MeterIds is null ||
            request.MeterIds.Count > 100 ||
            request.MeterIds.Any(
                id => string.IsNullOrWhiteSpace(id)
                    || id.Length > 64))
        {
            throw new RequestValidationException(
                "Invalid meter selection.");
        }

        var ids = request.MeterIds
            .Distinct()
            .ToArray();

        var meters = _scope.Meters();

        var readings = _scope.MeterReadings();

        if (!string.IsNullOrWhiteSpace(
                request.ZoneId))
        {
            var allowedZone = await _scope.Zones()
                .AnyAsync(
                    x => x.Id == request.ZoneId,
                    ct);

            if (!allowedZone)
            {
                throw new ForbiddenException(
                    "Zone is outside your permitted scope.");
            }

            meters = meters.Where(
                x => x.ZoneId == request.ZoneId);

            readings = readings.Where(
                x => x.Meter.ZoneId ==
                    request.ZoneId);
        }

        if (ids.Length > 0)
        {
            var count = await meters.CountAsync(
                x => ids.Contains(x.Id), ct);

            if (count != ids.Length)
            {
                throw new ForbiddenException(
                    "One or more meters are unavailable.");
            }

            readings = readings.Where(
                x => ids.Contains(x.MeterId));
        }

        var today = DateOnly.FromDateTime(
            DateTime.UtcNow.AddMinutes(330));

        var latest = await readings.MaxAsync(
            x => (DateTime?)x.Timestamp,
            ct);

        var referenceDate =
            request.Date ??
            (latest.HasValue
                ? DateOnly.FromDateTime(
                    latest.Value.AddMinutes(330))
                : today);

        if (referenceDate.Year < 1900 ||
            referenceDate > today)
        {
            throw new RequestValidationException(
                "Invalid reference date.");
        }

        var current =
            ConsumptionAggregator.GetPeriod(
                range, referenceDate);

        var previous =
            ConsumptionAggregator.GetPeriod(
                range,
                ConsumptionAggregator.GetPreviousDate(
                    range, referenceDate));

        var startUtc = ToUtc(previous.From);

        var endUtc = ToUtc(
            current.To.AddDays(1));

        bool hourly = range == "day";

        var grouped = await readings
            .Where(x =>
                x.Timestamp >= startUtc &&
                x.Timestamp < endUtc)

            .GroupBy(x => new
            {
                x.Meter.ZoneId,

                Date = x.Timestamp
                    .AddMinutes(330).Date,

                Hour = hourly
                    ? x.Timestamp.AddMinutes(330).Hour
                    : 0
            })

            .Select(group => new
            {
                group.Key.ZoneId,
                group.Key.Date,
                group.Key.Hour,

                Units = group.Sum(
                    x => x.ConsumptionKwh),

                ReadingCount = group.Count()
            })

            .ToListAsync(ct);

        var buckets = grouped
            .Select(x => new ReadingBucket(
                x.ZoneId,
                DateOnly.FromDateTime(x.Date),
                x.Hour,
                x.Units,
                x.ReadingCount))
            .ToList();

        var points =
            ConsumptionAggregator.Compare(
                range,
                referenceDate,
                buckets);

        var zoneSummaries =
            new List<ZoneConsumptionSummary>();

        if (_scope.Actor.IsEnterpriseAdmin)
        {
            var zones = _scope.Zones();

            if (!string.IsNullOrWhiteSpace(
                    request.ZoneId))
            {
                zones = zones.Where(
                    x => x.Id == request.ZoneId);
            }

            var zoneList = await zones
                .OrderBy(x => x.Name)
                .Select(x => new
                {
                    x.Id,
                    x.Name
                })
                .ToListAsync(ct);

            var lookup = buckets.ToLookup(
                x => x.ZoneId);

            foreach (var zone in zoneList)
            {
                var zonePoints =
                    ConsumptionAggregator.Compare(
                        range,
                        referenceDate,
                        lookup[zone.Id]);

                var previousCount =
                    zonePoints.Sum(
                        x => x.PreviousReadingCount);

                zoneSummaries.Add(
                    new ZoneConsumptionSummary(
                        zone.Id,
                        zone.Name,

                        zonePoints.Sum(
                            x => x.Units),

                        previousCount > 0
                            ? zonePoints.Sum(
                                x => x.PreviousUnits ?? 0)
                            : null,

                        zonePoints.Sum(
                            x => x.ReadingCount),

                        previousCount,

                        zonePoints.Count(
                            x => x.ReadingCount > 0)));
            }
        }

        return new ConsumptionResult(
            range,
            referenceDate,
            current.From,
            current.To,
            points,
            zoneSummaries);
    }
}