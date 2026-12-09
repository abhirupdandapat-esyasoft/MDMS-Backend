using MDMS.Api.Configuration;

namespace MDMS.Api.Common.Simulation;

public static class MeterSimulationCalculator
{
    public static decimal CalculatePowerKw(
        string? tariffCategory,
        int localHour,
        MeterSimulatorOptions options,
        double variationSample,
        bool spike)
    {
        var category = tariffCategory?
            .Trim()
            .ToLowerInvariant() ?? string.Empty;

        decimal basePower;

        decimal multiplier;

        if (category.Contains("industrial"))
        {
            basePower = options.IndustrialBaseKw;

            multiplier = localHour >= 6 && localHour < 22
                ? 1.0m
                : 0.40m;
        }
        else if (category.Contains("commercial"))
        {
            basePower = options.CommercialBaseKw;

            multiplier = localHour switch
            {
                >= 9 and < 18 => 1.0m,
                >= 18 and < 21 => 0.50m,
                _ => 0.15m
            };
        }
        else
        {
            basePower = options.ResidentialBaseKw;

            multiplier = localHour switch
            {
                >= 6 and < 9 => 1.10m,
                >= 18 and < 23 => 1.60m,
                >= 9 and < 18 => 0.65m,
                _ => 0.35m
            };
        }

        var variation =
            0.85m + (decimal)variationSample * 0.30m;

        var spikeMultiplier = spike
            ? 4.0m
            : 1.0m;

        var power =
            basePower
            * multiplier
            * variation
            * spikeMultiplier;

        return Math.Round(
            Math.Max(0m, power),
            4,
            MidpointRounding.AwayFromZero);
    }

    public static decimal CalculateEnergyKwh(
        decimal powerKw,
        int intervalSeconds)
    {
        if (powerKw < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(powerKw));
        }

        if (intervalSeconds <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(intervalSeconds));
        }

        return Math.Round(
            powerKw * intervalSeconds / 3600m,
            4,
            MidpointRounding.AwayFromZero);
    }

    public static decimal CalculateCumulativeReading(
        decimal previousReading,
        decimal consumptionKwh)
    {
        if (previousReading < 0 || consumptionKwh < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(consumptionKwh));
        }

        return Math.Round(
            previousReading + consumptionKwh,
            4,
            MidpointRounding.AwayFromZero);
    }
}