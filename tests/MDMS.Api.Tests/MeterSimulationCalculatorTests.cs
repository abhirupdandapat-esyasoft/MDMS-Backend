using MDMS.Api.Common.Simulation;
using MDMS.Api.Configuration;

using Xunit;

namespace MDMS.Api.Tests;

public sealed class MeterSimulationCalculatorTests
{
    private readonly MeterSimulatorOptions _options =
        new();

    [Fact]
    public void CalculateEnergyKwh_ConvertsPowerCorrectly()
    {
        var result =
            MeterSimulationCalculator.CalculateEnergyKwh(
                2.4m,
                15);

        Assert.Equal(0.0100m, result);
    }

    [Fact]
    public void CalculateEnergyKwh_RoundsToFourDecimals()
    {
        var result =
            MeterSimulationCalculator.CalculateEnergyKwh(
                1m,
                15);

        Assert.Equal(0.0042m, result);
    }

    [Fact]
    public void CalculateEnergyKwh_RejectsNegativePower()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () =>
                MeterSimulationCalculator
                    .CalculateEnergyKwh(-1m, 15));
    }

    [Fact]
    public void CalculateEnergyKwh_RejectsZeroInterval()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () =>
                MeterSimulationCalculator
                    .CalculateEnergyKwh(1m, 0));
    }

    [Fact]
    public void ResidentialDemand_IsHigherDuringEvening()
    {
        var nightPower =
            MeterSimulationCalculator.CalculatePowerKw(
                "Residential",
                2,
                _options,
                0.5,
                false);

        var eveningPower =
            MeterSimulationCalculator.CalculatePowerKw(
                "Residential",
                20,
                _options,
                0.5,
                false);

        Assert.True(eveningPower > nightPower);

        Assert.Equal(0.35m, nightPower);

        Assert.Equal(1.60m, eveningPower);
    }

    [Fact]
    public void CommercialDemand_IsHigherDuringBusinessHours()
    {
        var nightPower =
            MeterSimulationCalculator.CalculatePowerKw(
                "Commercial",
                2,
                _options,
                0.5,
                false);

        var daytimePower =
            MeterSimulationCalculator.CalculatePowerKw(
                "Commercial",
                12,
                _options,
                0.5,
                false);

        Assert.True(daytimePower > nightPower);

        Assert.Equal(4m, daytimePower);
    }

    [Fact]
    public void IndustrialDemand_UsesIndustrialBasePower()
    {
        var result =
            MeterSimulationCalculator.CalculatePowerKw(
                "Industrial",
                12,
                _options,
                0.5,
                false);

        Assert.Equal(10m, result);
    }

    [Fact]
    public void Spike_IncreasesPowerByFourTimes()
    {
        var normalPower =
            MeterSimulationCalculator.CalculatePowerKw(
                "Residential",
                20,
                _options,
                0.5,
                false);

        var spikePower =
            MeterSimulationCalculator.CalculatePowerKw(
                "Residential",
                20,
                _options,
                0.5,
                true);

        Assert.Equal(
            normalPower * 4m,
            spikePower);
    }

    [Fact]
    public void CumulativeReading_AddsIntervalConsumption()
    {
        var result =
            MeterSimulationCalculator
                .CalculateCumulativeReading(
                    1500m,
                    0.0100m);

        Assert.Equal(1500.0100m, result);
    }

    [Fact]
    public void CumulativeReading_RejectsNegativeConsumption()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () =>
                MeterSimulationCalculator
                    .CalculateCumulativeReading(
                        1500m,
                        -1m));
    }
}