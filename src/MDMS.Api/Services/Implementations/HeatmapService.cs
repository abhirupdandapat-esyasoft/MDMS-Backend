using MDMS.Api.Common.Analytics;
using MDMS.Api.Common.Exceptions;
using MDMS.Api.Data;
using MDMS.Api.DTOs.Analytics;
using MDMS.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Services.Implementations;

public sealed class HeatmapService
    : IHeatmapService
{
    private readonly ApplicationDbContext _context;

    private readonly ICurrentUserService _currentUser;

    public HeatmapService(
        ApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<HeatmapResult> GetAsync(
        string? range,
        int? year,
        int? month,
        CancellationToken ct = default)
    {
        var actor = _currentUser.GetRequired();

        if (!actor.IsEnterpriseAdmin)
        {
            throw new ForbiddenException(
                "Only enterprise administrators can access the heatmap.");
        }

        var now = DateTime.UtcNow;

        var today = DateOnly.FromDateTime(
            now.AddMinutes(330));

        var selectedRange =
            (range ?? "month")
                .Trim()
                .ToLowerInvariant();

        if (selectedRange is not ("month" or "year"))
        {
            throw new RequestValidationException(
                "Range must be month or year.");
        }

        var selectedYear =
            year ?? today.Year;

        var selectedMonth =
            month ?? today.Month;

        if (selectedYear < 1900 ||
            selectedYear > today.Year)
        {
            throw new RequestValidationException(
                "Invalid heatmap year.");
        }

        var monthly =
            selectedRange == "month";

        if (monthly)
        {
            if (selectedMonth < 1 ||
                selectedMonth > 12)
            {
                throw new RequestValidationException(
                    "Invalid heatmap month.");
            }

            if (selectedYear == today.Year &&
                selectedMonth > today.Month)
            {
                throw new RequestValidationException(
                    "Future months are not allowed.");
            }
        }

        var start = new DateOnly(
            selectedYear,
            monthly ? selectedMonth : 1,
            1);

        var end = monthly
            ? start.AddMonths(1)
            : start.AddYears(1);

        var startUtc = ToUtc(start);

        var endUtc = ToUtc(end);

        if (endUtc > now)
        {
            endUtc = now;
        }

        var buckets =
            HeatmapAggregator.GetBuckets(
                selectedRange,
                start);

        var zones = await _context.Zones
            .AsNoTracking()
            .Select(x => new
            {
                x.Id,
                x.Name
            })
            .ToListAsync(ct);

        var aggregates = await _context.Database
            .SqlQuery<HeatmapAggregate>(
                $"""
                SELECT
                    m."ZoneId" AS "ZoneId",

                    CASE
                        WHEN {monthly}
                        THEN (
                            r."Timestamp"
                            AT TIME ZONE 'Asia/Kolkata'
                        )::date

                        ELSE date_trunc(
                            'month',
                            r."Timestamp"
                            AT TIME ZONE 'Asia/Kolkata'
                        )::date
                    END AS "BucketDate",

                    SUM(r."ConsumptionKwh") AS "Units",

                    COUNT(*) AS "ReadingCount"

                FROM meter_readings r

                INNER JOIN meters m
                    ON m."Id" = r."MeterId"

                WHERE r."Timestamp" >= {startUtc}
                  AND r."Timestamp" < {endUtc}

                GROUP BY 1, 2
                """)
            .ToListAsync(ct);

        var readingsByZone =
            aggregates.ToLookup(
                x => x.ZoneId);

        var rows = zones
            .Select(zone =>
                HeatmapAggregator.BuildZone(
                    zone.Id,
                    zone.Name,
                    buckets,
                    readingsByZone[zone.Id]))
            .OrderByDescending(
                x => x.TotalUnits.HasValue)
            .ThenByDescending(
                x => x.TotalUnits)
            .ThenBy(
                x => x.ZoneName)
            .ToList();

        var maxCellUnits = aggregates
            .Select(x => x.Units)
            .DefaultIfEmpty(0m)
            .Max();

        var totalUnits = rows.Sum(
            x => x.TotalUnits ?? 0m);

        return new HeatmapResult(
            selectedRange,
            selectedYear,
            monthly ? selectedMonth : null,
            maxCellUnits,
            totalUnits,
            buckets
                .Select(HeatmapAggregator.FormatDate)
                .ToList(),
            rows);
    }

    private static DateTime ToUtc(
        DateOnly date)
    {
        return new DateTimeOffset(
            date.ToDateTime(TimeOnly.MinValue),
            TimeSpan.FromMinutes(330))
            .UtcDateTime;
    }
}