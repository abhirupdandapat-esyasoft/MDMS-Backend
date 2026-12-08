
using MDMS.Api.Common.Billing;
using MDMS.Api.DTOs.Billing;
using MDMS.Api.Services.Implementations;

using Xunit;

namespace MDMS.Api.Tests.Billing;

public sealed class TariffServiceTests
{
    private readonly TariffService _service = new();

    [Fact]
    public void Calculate_OfficialExample_ReturnsCorrectBreakdown()
    {
        var result = _service.Calculate(256m);

        Assert.Equal(100m, result.Slab1Units);
        Assert.Equal(100m, result.Slab2Units);
        Assert.Equal(56m, result.Slab3Units);

        Assert.Equal(350m, result.Slab1Charge);
        Assert.Equal(480m, result.Slab2Charge);
        Assert.Equal(336m, result.Slab3Charge);

        Assert.Equal(1166m, result.EnergyCharge);
        Assert.Equal(50m, result.FixedCharge);
        Assert.Equal(60.80m, result.TaxAmount);
        Assert.Equal(0m, result.LateFee);

        Assert.Equal(1276.80m, result.TotalAmount);
    }

    [Fact]
    public void Calculate_OfficialOverdueExample_ReturnsCorrectTotal()
    {
        var result = _service.Calculate(
            256m,
            true);

        Assert.Equal(25m, result.LateFee);
        Assert.Equal(60.80m, result.TaxAmount);
        Assert.Equal(1301.80m, result.TotalAmount);
    }

    [Theory]
    [InlineData(0, 5250)]
    [InlineData(1, 5618)]
    [InlineData(50, 23625)]
    [InlineData(99, 41633)]
    [InlineData(100, 42000)]
    [InlineData(101, 42504)]
    [InlineData(199, 91896)]
    [InlineData(200, 92400)]
    [InlineData(201, 93030)]
    [InlineData(256, 127680)]
    [InlineData(300, 155400)]
    [InlineData(500, 281400)]
    public void Calculate_SlabBoundaries_ReturnCorrectAmount(
        int units,
        int expectedPaise)
    {
        var result = _service.Calculate(units);

        Assert.Equal(
            (long)expectedPaise,
            BillingMoney.ToPaise(
                result.TotalAmount));
    }

    [Fact]
    public void Calculate_NegativeConsumption_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => _service.Calculate(-1m));
    }

    [Fact]
    public void Calculate_FractionalUnits_RoundsFinalAmount()
    {
        var result = _service.Calculate(100.1234m);

        Assert.Equal(
            420.62m,
            result.TotalAmount);

        Assert.Equal(
            result.TotalAmount,
            result.EnergyCharge +
            result.FixedCharge +
            result.TaxAmount +
            result.LateFee);
    }

    [Fact]
    public void Calculate_SlabCharges_ReconcileWithEnergyCharge()
    {
        var result = _service.Calculate(256.1234m);

        Assert.Equal(
            result.EnergyCharge,
            result.Slab1Charge +
            result.Slab2Charge +
            result.Slab3Charge);
    }

    [Fact]
    public void CalculateDueDate_NormalMonth_ReturnsNextMonth12th()
    {
        var result = _service.CalculateDueDate(
            new DateOnly(2026, 11, 30));

        Assert.Equal(
            new DateOnly(2026, 12, 12),
            result);
    }

    [Fact]
    public void CalculateDueDate_YearBoundary_ReturnsJanuary12th()
    {
        var result = _service.CalculateDueDate(
            new DateOnly(2026, 12, 31));

        Assert.Equal(
            new DateOnly(2027, 1, 12),
            result);
    }

    [Fact]
    public void CalculateDueDate_LeapYear_ReturnsFebruary12th()
    {
        var result = _service.CalculateDueDate(
            new DateOnly(2028, 1, 31));

        Assert.Equal(
            new DateOnly(2028, 2, 12),
            result);
    }

    [Fact]
    public void ShouldApplyLateFee_OnDueDate_ReturnsFalse()
    {
        var dueDate = new DateOnly(2026, 12, 12);

        Assert.False(
            _service.ShouldApplyLateFee(
                dueDate,
                dueDate,
                false));
    }

    [Fact]
    public void ShouldApplyLateFee_AfterDueDate_ReturnsTrue()
    {
        Assert.True(
            _service.ShouldApplyLateFee(
                new DateOnly(2026, 12, 12),
                new DateOnly(2026, 12, 13),
                false));
    }

    [Fact]
    public void ShouldApplyLateFee_BeforeDueDate_ReturnsFalse()
    {
        Assert.False(
            _service.ShouldApplyLateFee(
                new DateOnly(2026, 12, 12),
                new DateOnly(2026, 12, 11),
                false));
    }

    [Fact]
    public void ShouldApplyLateFee_PaidBill_ReturnsFalse()
    {
        Assert.False(
            _service.ShouldApplyLateFee(
                new DateOnly(2026, 12, 12),
                new DateOnly(2026, 12, 20),
                true));
    }

    [Fact]
    public void CalculateMonthly_DailyCosts_ReconcileWithTotal()
    {
        var days = CreateMonth(
            2026,
            11,
            8.1234m);

        var result = _service.CalculateMonthly(days);

        Assert.Equal(30, result.Days.Count);

        Assert.Equal(
            result.Breakdown.TotalAmount,
            result.Days.Sum(x => x.Cost));

        Assert.Equal(
            result.Breakdown.EnergyCharge,
            result.Days.Sum(x => x.EnergyCharge));

        Assert.Equal(
            result.Breakdown.FixedCharge,
            result.Days.Sum(x => x.FixedCharge));

        Assert.Equal(
            result.Breakdown.TaxAmount,
            result.Days.Sum(x => x.TaxAmount));

        Assert.All(
            result.Days,
            day => Assert.True(day.Cost >= 0m));
    }

    [Fact]
    public void CalculateMonthly_ZeroConsumption_ChargesOnlyFixedAndTax()
    {
        var days = CreateMonth(
            2026,
            11,
            0m);

        var result = _service.CalculateMonthly(days);

        Assert.Equal(
            52.50m,
            result.Breakdown.TotalAmount);

        Assert.Equal(
            50m,
            result.Days.Sum(x => x.FixedCharge));

        Assert.Equal(
            2.50m,
            result.Days.Sum(x => x.TaxAmount));

        Assert.Equal(
            52.50m,
            result.Days.Sum(x => x.Cost));
    }

    [Fact]
    public void CalculateMonthly_SlabCrossing_UsesCumulativeConsumption()
    {
        var days = CreateMonth(
            2026,
            11,
            0m);

        days[0] = days[0] with
        {
            ConsumptionKwh = 80m,
            Reading = 80m
        };

        days[1] = days[1] with
        {
            ConsumptionKwh = 40m,
            Reading = 120m
        };

        days[2] = days[2] with
        {
            ConsumptionKwh = 100m,
            Reading = 220m
        };

        for (var i = 3; i < days.Count; i++)
        {
            days[i] = days[i] with
            {
                Reading = 220m
            };
        }

        var result = _service.CalculateMonthly(days);

        Assert.Equal(
            280m,
            result.Days[0].EnergyCharge);

        Assert.Equal(
            166m,
            result.Days[1].EnergyCharge);

        Assert.Equal(
            504m,
            result.Days[2].EnergyCharge);

        Assert.Equal(
            950m,
            result.Breakdown.EnergyCharge);

        Assert.Equal(
            1050m,
            result.Breakdown.TotalAmount);
    }

    [Fact]
    public void CalculateMonthly_Overdue_AllocatesLateFeeOnce()
    {
        var days = CreateMonth(
            2026,
            11,
            10m);

        var result = _service.CalculateMonthly(
            days,
            true);

        Assert.Equal(
            25m,
            result.Days.Sum(x => x.LateFee));

        Assert.Single(
            result.Days.Where(x => x.LateFee > 0m));

        Assert.Equal(
            25m,
            result.Days[^1].LateFee);

        Assert.Equal(
            result.Breakdown.TotalAmount,
            result.Days.Sum(x => x.Cost));
    }

    [Fact]
    public void CalculateMonthly_LeapYear_Handles29Days()
    {
        var days = CreateMonth(
            2028,
            2,
            5m);

        var result = _service.CalculateMonthly(days);

        Assert.Equal(29, result.Days.Count);

        Assert.Equal(
            145m,
            result.Breakdown.ConsumptionKwh);

        Assert.Equal(
            result.Breakdown.TotalAmount,
            result.Days.Sum(x => x.Cost));
    }

    [Fact]
    public void CalculateMonthly_MissingDate_Throws()
    {
        var days = CreateMonth(
            2026,
            11,
            5m);

        days.RemoveAt(10);

        Assert.Throws<ArgumentException>(
            () => _service.CalculateMonthly(days));
    }

    [Fact]
    public void CalculateMonthly_DuplicateDate_Throws()
    {
        var days = CreateMonth(
            2026,
            11,
            5m);

        days[1] = days[1] with
        {
            Date = days[0].Date
        };

        Assert.Throws<ArgumentException>(
            () => _service.CalculateMonthly(days));
    }

    [Fact]
    public void CalculateMonthly_UnorderedDates_AreSorted()
    {
        var days = CreateMonth(
            2026,
            11,
            5m);

        days.Reverse();

        var result = _service.CalculateMonthly(days);

        Assert.Equal(
            new DateOnly(2026, 11, 1),
            result.Days[0].Date);

        Assert.Equal(
            new DateOnly(2026, 11, 30),
            result.Days[^1].Date);
    }

    [Fact]
    public void CalculateMonthly_FractionalRounding_AlwaysReconciles()
    {
        var random = new Random(42);

        for (var iteration = 0;
             iteration < 100;
             iteration++)
        {
            var days = CreateMonth(
                2026,
                11,
                0m);

            for (var i = 0; i < days.Count; i++)
            {
                days[i] = days[i] with
                {
                    ConsumptionKwh =
                        random.Next(0, 200000) / 10000m
                };
            }

            var result =
                _service.CalculateMonthly(days);

            Assert.Equal(
                result.Breakdown.TotalAmount,
                result.Days.Sum(x => x.Cost));

            Assert.All(
                result.Days,
                day =>
                {
                    Assert.True(day.EnergyCharge >= 0m);
                    Assert.True(day.FixedCharge >= 0m);
                    Assert.True(day.TaxAmount >= 0m);
                    Assert.True(day.Cost >= 0m);
                });
        }
    }

    [Fact]
    public void CalculateMonthly_EmptyInput_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => _service.CalculateMonthly(
                Array.Empty<DailyConsumptionInput>()));
    }

    private static List<DailyConsumptionInput> CreateMonth(
        int year,
        int month,
        decimal dailyConsumption)
    {
        var numberOfDays =
            DateTime.DaysInMonth(year, month);

        return Enumerable
            .Range(1, numberOfDays)
            .Select(day =>
                new DailyConsumptionInput(
                    new DateOnly(year, month, day),
                    day * dailyConsumption,
                    dailyConsumption))
            .ToList();
    }
}
