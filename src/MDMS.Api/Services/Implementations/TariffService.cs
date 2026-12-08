
using MDMS.Api.Common.Billing;
using MDMS.Api.DTOs.Billing;
using MDMS.Api.Services.Interfaces;

namespace MDMS.Api.Services.Implementations;

public sealed class TariffService : ITariffService
{
    public TariffDefinitionDto GetDefinition()
    {
        return new TariffDefinitionDto(
            OfficialTariff.Version,
            OfficialTariff.Currency,
            OfficialTariff.Slab1Limit,
            OfficialTariff.Slab2Limit,
            OfficialTariff.Slab1Rate,
            OfficialTariff.Slab2Rate,
            OfficialTariff.Slab3Rate,
            OfficialTariff.FixedCharge,
            OfficialTariff.TaxRate,
            OfficialTariff.LateFee,
            OfficialTariff.DueDay);
    }

    public TariffBreakdownDto Calculate(
        decimal consumptionKwh,
        bool isOverdue = false)
    {
        ValidateConsumption(consumptionKwh);

        var slabs = CalculateSlabs(consumptionKwh);

        var rawSlab1Charge =
            slabs.Slab1 * OfficialTariff.Slab1Rate;

        var rawSlab2Charge =
            slabs.Slab2 * OfficialTariff.Slab2Rate;

        var rawSlab3Charge =
            slabs.Slab3 * OfficialTariff.Slab3Rate;

        var rawEnergy =
            rawSlab1Charge +
            rawSlab2Charge +
            rawSlab3Charge;

        var fixedCharge =
            OfficialTariff.FixedCharge;

        var rawTax =
            (rawEnergy + fixedCharge) *
            OfficialTariff.TaxRate;

        var lateFee = isOverdue
            ? OfficialTariff.LateFee
            : 0m;

        var total = BillingMoney.Round(
            rawEnergy +
            fixedCharge +
            rawTax +
            lateFee);

        var energyCharge =
            BillingMoney.Round(rawEnergy);

        var slab1Charge =
            BillingMoney.Round(rawSlab1Charge);

        var slab2Charge =
            BillingMoney.Round(
                rawSlab1Charge + rawSlab2Charge)
            - slab1Charge;

        var slab3Charge =
            energyCharge -
            slab1Charge -
            slab2Charge;

        var taxAmount =
            total -
            energyCharge -
            fixedCharge -
            lateFee;

        return new TariffBreakdownDto(
            OfficialTariff.Version,
            OfficialTariff.Currency,
            consumptionKwh,
            slabs.Slab1,
            slabs.Slab2,
            slabs.Slab3,
            slab1Charge,
            slab2Charge,
            slab3Charge,
            energyCharge,
            fixedCharge,
            taxAmount,
            lateFee,
            total);
    }

    public decimal CalculateEnergyCharge(
        decimal consumptionKwh)
    {
        ValidateConsumption(consumptionKwh);

        var slabs = CalculateSlabs(consumptionKwh);

        return
            slabs.Slab1 * OfficialTariff.Slab1Rate +
            slabs.Slab2 * OfficialTariff.Slab2Rate +
            slabs.Slab3 * OfficialTariff.Slab3Rate;
    }

    public DateOnly CalculateDueDate(
        DateOnly billDate)
    {
        var nextMonth = billDate.AddMonths(1);

        return new DateOnly(
            nextMonth.Year,
            nextMonth.Month,
            OfficialTariff.DueDay);
    }

    public bool ShouldApplyLateFee(
        DateOnly dueDate,
        DateOnly asOfDate,
        bool isPaid)
    {
        return !isPaid && asOfDate > dueDate;
    }

    public MonthlyTariffResultDto CalculateMonthly(
        IReadOnlyList<DailyConsumptionInput> days,
        bool isOverdue = false)
    {
        ArgumentNullException.ThrowIfNull(days);

        if (days.Count == 0)
        {
            throw new ArgumentException(
                "At least one daily record is required.",
                nameof(days));
        }

        var orderedDays = days
            .OrderBy(x => x.Date)
            .ToArray();

        ValidateMonthlyDays(orderedDays);

        var totalConsumption = orderedDays
            .Sum(x => x.ConsumptionKwh);

        var breakdown = Calculate(
            totalConsumption,
            isOverdue);

        var dailyResults =
            new List<DailyTariffBreakdownDto>(
                orderedDays.Length);

        var cumulativeConsumption = 0m;

        var previousEnergy = 0m;
        var previousFixed = 0m;
        var previousTax = 0m;

        for (var i = 0; i < orderedDays.Length; i++)
        {
            var day = orderedDays[i];

            cumulativeConsumption +=
                day.ConsumptionKwh;

            var cumulativeRawEnergy =
                CalculateEnergyCharge(
                    cumulativeConsumption);

            var cumulativeRawFixed =
                OfficialTariff.FixedCharge *
                (i + 1) /
                orderedDays.Length;

            var cumulativeRawTax =
                (cumulativeRawEnergy +
                 cumulativeRawFixed) *
                OfficialTariff.TaxRate;

            var isLastDay =
                i == orderedDays.Length - 1;

            var cumulativeEnergy = isLastDay
                ? breakdown.EnergyCharge
                : BillingMoney.Round(
                    cumulativeRawEnergy);

            var cumulativeFixed = isLastDay
                ? breakdown.FixedCharge
                : BillingMoney.Round(
                    cumulativeRawFixed);

            var cumulativeTax = isLastDay
                ? breakdown.TaxAmount
                : Math.Min(
                    breakdown.TaxAmount,
                    BillingMoney.Round(
                        cumulativeRawTax));

            var dailyEnergy =
                cumulativeEnergy - previousEnergy;

            var dailyFixed =
                cumulativeFixed - previousFixed;

            var dailyTax =
                cumulativeTax - previousTax;

            var dailyLateFee = isLastDay
                ? breakdown.LateFee
                : 0m;

            var dailyCost =
                dailyEnergy +
                dailyFixed +
                dailyTax +
                dailyLateFee;

            dailyResults.Add(
                new DailyTariffBreakdownDto(
                    day.Date,
                    day.Reading,
                    day.ConsumptionKwh,
                    dailyEnergy,
                    dailyFixed,
                    dailyTax,
                    dailyLateFee,
                    dailyCost));

            previousEnergy = cumulativeEnergy;
            previousFixed = cumulativeFixed;
            previousTax = cumulativeTax;
        }

        if (dailyResults.Sum(x => x.Cost)
            != breakdown.TotalAmount)
        {
            throw new InvalidOperationException(
                "Daily billing reconciliation failed.");
        }

        return new MonthlyTariffResultDto(
            breakdown,
            dailyResults.AsReadOnly());
    }

    private static (
        decimal Slab1,
        decimal Slab2,
        decimal Slab3)
        CalculateSlabs(decimal consumptionKwh)
    {
        var slab1 = Math.Min(
            consumptionKwh,
            OfficialTariff.Slab1Limit);

        var slab2 = Math.Min(
            Math.Max(
                consumptionKwh -
                OfficialTariff.Slab1Limit,
                0m),
            OfficialTariff.Slab2Limit -
            OfficialTariff.Slab1Limit);

        var slab3 = Math.Max(
            consumptionKwh -
            OfficialTariff.Slab2Limit,
            0m);

        return (slab1, slab2, slab3);
    }

    private static void ValidateConsumption(
        decimal consumptionKwh)
    {
        if (consumptionKwh < 0m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(consumptionKwh),
                "Consumption cannot be negative.");
        }
    }

    private static void ValidateMonthlyDays(
        IReadOnlyList<DailyConsumptionInput> days)
    {
        var firstDate = days[0].Date;

        var expectedCount = DateTime.DaysInMonth(
            firstDate.Year,
            firstDate.Month);

        if (firstDate.Day != 1 ||
            days.Count != expectedCount)
        {
            throw new ArgumentException(
                "A complete calendar month is required.",
                nameof(days));
        }

        for (var i = 0; i < days.Count; i++)
        {
            var day = days[i];

            if (day.Date != firstDate.AddDays(i))
            {
                throw new ArgumentException(
                    "Daily records must contain every date exactly once.",
                    nameof(days));
            }

            ValidateConsumption(
                day.ConsumptionKwh);

            if (day.Reading < 0m)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(days),
                    "Meter reading cannot be negative.");
            }
        }
    }
}
