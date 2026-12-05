using System.Globalization;
using MDMS.Api.DTOs.Analytics;

namespace MDMS.Api.Common.Analytics;

public static class HeatmapAggregator
{
    public static List<DateOnly> GetBuckets(
        string range,
        DateOnly start)
    {
        var buckets = new List<DateOnly>();

        if (range == "month")
        {
            var days = DateTime.DaysInMonth(
                start.Year,
                start.Month);

            for (var i = 0; i < days; i++)
            {
                buckets.Add(start.AddDays(i));
            }
        }
        else
        {
            for (var i = 0; i < 12; i++)
            {
                buckets.Add(start.AddMonths(i));
            }
        }

        return buckets;
    }

    public static string FormatDate(DateOnly date)
    {
        return date.ToString(
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture);
    }

    public static HeatmapZoneDto BuildZone(
        string zoneId,
        string zoneName,
        IReadOnlyList<DateOnly> buckets,
        IEnumerable<HeatmapAggregate> readings)
    {
        var lookup = readings.ToDictionary(
            x => x.BucketDate);

        var cells = buckets.Select(date =>
        {
            if (lookup.TryGetValue(
                date,
                out var reading))
            {
                return new HeatmapCellDto(
                    FormatDate(date),
                    reading.Units,
                    reading.ReadingCount);
            }

            return new HeatmapCellDto(
                FormatDate(date),
                null,
                0);
        }).ToList();

        var readingCount = cells.Sum(
            x => x.ReadingCount);

        decimal? totalUnits =
            readingCount == 0
                ? null
                : cells.Sum(x => x.Units ?? 0m);

        return new HeatmapZoneDto(
            zoneId,
            zoneName,
            totalUnits,
            readingCount,
            cells);
    }
}