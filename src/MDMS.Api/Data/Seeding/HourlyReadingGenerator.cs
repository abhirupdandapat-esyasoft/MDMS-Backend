
using MDMS.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Data.Seeding;

public static class HourlyReadingGenerator
{
    private const int BatchSize = 5000;

    private static readonly int[] HourWeights =
    {
        2, 2, 2, 2, 2, 3,
        5, 7, 6, 5, 4, 4,
        4, 4, 4, 5, 6, 8,
        9, 9, 8, 6, 4, 3
    };

    private static readonly int TotalWeight =
        HourWeights.Sum();

    public static IEnumerable<MeterReading> GenerateDay(
        string meterId,
        DateOnly date,
        decimal totalConsumption,
        decimal startingReading)
    {
        if (totalConsumption < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(totalConsumption));
        }

        totalConsumption = decimal.Round(
            totalConsumption, 4);

        var dayStart = SeedJson.LocalMidnightUtc(date);

        decimal distributed = 0;
        decimal cumulative = startingReading;

        for (int hour = 0; hour < 24; hour++)
        {
            decimal consumption;

            if (hour == 23)
            {
                consumption =
                    totalConsumption - distributed;
            }
            else
            {
                var share =
                    totalConsumption
                    * HourWeights[hour]
                    / TotalWeight;

                consumption =
                    decimal.Floor(share * 10000m)
                    / 10000m;
            }

            distributed += consumption;
            cumulative += consumption;

            yield return new MeterReading
            {
                MeterId = meterId,
                Timestamp = dayStart.AddHours(hour),
                ConsumptionKwh = consumption,
                CumulativeReading = cumulative
            };
        }
    }

    public static async Task SeedAsync(
        ApplicationDbContext context,
        List<Meter> meters,
        List<BillDay> billDays,
        List<Bill> bills,
        DateTime cutoff,
        CancellationToken ct)
    {
        var billLookup = bills.ToDictionary(
            x => x.Id);

        var daysByMeter = billDays
            .GroupBy(x => billLookup[x.BillId].MeterId)
            .ToDictionary(
                group => group.Key,
                group => group
                    .OrderBy(x => x.Date)
                    .ToList());

        var batch = new List<MeterReading>(BatchSize);

        long historicalCount = 0;
        long recentCount = 0;
        long insertedCount = 0;

        async Task FlushAsync()
        {
            if (batch.Count == 0)
                return;

            context.MeterReadings.AddRange(batch);

            await context.SaveChangesAsync(ct);

            insertedCount += batch.Count;

            context.ChangeTracker.Clear();

            batch.Clear();

            if (insertedCount % 50000 == 0)
            {
                Console.WriteLine(
                    $"Hourly readings inserted: {insertedCount}");
            }
        }

        async Task AddReadingAsync(MeterReading reading)
        {
            batch.Add(reading);

            if (batch.Count >= BatchSize)
            {
                await FlushAsync();
            }
        }

        var today = SeedJson.IndiaToday(cutoff);

        foreach (var meter in meters)
        {
            if (!daysByMeter.TryGetValue(
                meter.Id, out var days))
            {
                continue;
            }

            foreach (var day in days)
            {
                var startingReading =
                    day.Reading - day.ConsumptionKwh;

                foreach (var reading in GenerateDay(
                    meter.Id,
                    day.Date,
                    day.ConsumptionKwh,
                    startingReading))
                {
                    await AddReadingAsync(reading);

                    historicalCount++;
                }
            }

            if (!meter.IsActive)
                continue;

            var lastDay = days[^1];

            var averageConsumption = days.Average(
                x => x.ConsumptionKwh);

            var cumulative = lastDay.Reading;

            DateTime? lastReadingEnd = null;

            for (
                var date = lastDay.Date.AddDays(1);
                date <= today;
                date = date.AddDays(1))
            {
                var variation =
                    0.90m + (date.DayNumber % 7) * 0.04m;

                var dailyConsumption = decimal.Round(
                    averageConsumption * variation,
                    4);

                foreach (var reading in GenerateDay(
                    meter.Id,
                    date,
                    dailyConsumption,
                    cumulative))
                {
                    var readingEnd =
                        reading.Timestamp.AddHours(1);

                    if (readingEnd > cutoff)
                        break;

                    await AddReadingAsync(reading);

                    cumulative =
                        reading.CumulativeReading!.Value;

                    lastReadingEnd = readingEnd;

                    recentCount++;
                }
            }

            if (lastReadingEnd.HasValue
                && (!meter.LastReadingAt.HasValue
                    || lastReadingEnd.Value
                        >= meter.LastReadingAt.Value))
            {
                await context.Meters
                    .Where(x => x.Id == meter.Id)
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(
                                x => x.LastReading,
                                cumulative)
                            .SetProperty(
                                x => x.LastReadingAt,
                                lastReadingEnd)
                            .SetProperty(
                                x => x.UpdatedAt,
                                cutoff),
                        ct);
            }
        }

        await FlushAsync();

        Console.WriteLine(
            $"Historical hourly readings: {historicalCount}");

        Console.WriteLine(
            $"Recent simulated readings: {recentCount}");

        Console.WriteLine(
            $"Total hourly readings: {insertedCount}");
    }
}
