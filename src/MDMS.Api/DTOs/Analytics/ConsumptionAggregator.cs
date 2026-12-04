using System.Globalization;
using MDMS.Api.DTOs.Analytics;

namespace MDMS.Api.Common.Analytics;

public sealed record ReadingBucket(
    string ZoneId,
    DateOnly Date,
    int Hour,
    decimal Units,
    int ReadingCount);

public sealed record ConsumptionPeriod(
    DateOnly From,
    DateOnly To);

public static class ConsumptionAggregator
{
    public static ConsumptionPeriod GetPeriod(
        string range,
        DateOnly date)
    {
        return range switch
        {
            "day" => new(date, date),

            "week" => new(
                date.AddDays(-6),
                date),

            "month" => new(
                new DateOnly(
                    date.Year, date.Month, 1),
                new DateOnly(
                    date.Year,
                    date.Month,
                    DateTime.DaysInMonth(
                        date.Year, date.Month))),

            "year" => new(
                new DateOnly(date.Year, 1, 1),
                new DateOnly(date.Year, 12, 31)),

            _ => throw new ArgumentException(
                "Invalid range.")
        };
    }

    public static DateOnly GetPreviousDate(
        string range,
        DateOnly date)
    {
        return range switch
        {
            "day" => date.AddDays(-1),
            "week" => date.AddDays(-7),
            "month" => date.AddMonths(-1),
            "year" => date.AddYears(-1),

            _ => throw new ArgumentException(
                "Invalid range.")
        };
    }

    public static string[] GetLabels(
        string range,
        ConsumptionPeriod period)
    {
        return range switch
        {
            "day" => Enumerable.Range(0, 24)
                .Select(hour => $"{hour:D2}:00")
                .ToArray(),

            "week" => Enumerable.Range(0, 7)
                .Select(i =>
                    period.From.AddDays(i)
                        .ToString(
                            "dd MMM",
                            CultureInfo.InvariantCulture))
                .ToArray(),

            "month" => Enumerable.Range(1, 5)
                .Select(i => $"Week {i}")
                .ToArray(),

            "year" => Enumerable.Range(1, 12)
                .Select(month =>
                    CultureInfo.InvariantCulture
                        .DateTimeFormat
                        .GetAbbreviatedMonthName(month))
                .ToArray(),

            _ => throw new ArgumentException(
                "Invalid range.")
        };
    }

    public static int GetBucketIndex(
        string range,
        ConsumptionPeriod period,
        ReadingBucket reading)
    {
        return range switch
        {
            "day" => reading.Hour,

            "week" =>
                reading.Date.DayNumber -
                period.From.DayNumber,

            "month" =>
                (reading.Date.Day - 1) / 7,

            "year" =>
                reading.Date.Month - 1,

            _ => throw new ArgumentException(
                "Invalid range.")
        };
    }

    public static (
        decimal[] Units,
        int[] Counts
    ) Aggregate(
        string range,
        ConsumptionPeriod period,
        IEnumerable<ReadingBucket> readings)
    {
        int size = GetLabels(
            range, period).Length;

        var units = new decimal[size];
        var counts = new int[size];

        foreach (var reading in readings)
        {
            if (reading.Date < period.From ||
                reading.Date > period.To)
            {
                continue;
            }

            int index = GetBucketIndex(
                range, period, reading);

            if (index < 0 || index >= size)
            {
                continue;
            }

            units[index] += reading.Units;

            counts[index] += reading.ReadingCount;
        }

        return (units, counts);
    }

    public static List<ConsumptionPoint> Compare(
        string range,
        DateOnly referenceDate,
        IEnumerable<ReadingBucket> readings)
    {
        var currentPeriod =
            GetPeriod(range, referenceDate);

        var previousPeriod =
            GetPeriod(
                range,
                GetPreviousDate(
                    range, referenceDate));

        var current = Aggregate(
            range, currentPeriod, readings);

        var previous = Aggregate(
            range, previousPeriod, readings);

        var labels = GetLabels(
            range, currentPeriod);

        var points = new List<ConsumptionPoint>();

        for (int i = 0; i < labels.Length; i++)
        {
            points.Add(new ConsumptionPoint(
                labels[i],
                current.Units[i],
                current.Counts[i],

                previous.Counts[i] > 0
                    ? previous.Units[i]
                    : null,

                previous.Counts[i]));
        }

        return points;
    }
}