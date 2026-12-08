
using MDMS.Api.DTOs.Billing;

namespace MDMS.Api.Services.Interfaces;

public interface ITariffService
{
    TariffDefinitionDto GetDefinition();

    TariffBreakdownDto Calculate(
        decimal consumptionKwh,
        bool isOverdue = false);

    decimal CalculateEnergyCharge(
        decimal consumptionKwh);

    DateOnly CalculateDueDate(
        DateOnly billDate);

    bool ShouldApplyLateFee(
        DateOnly dueDate,
        DateOnly asOfDate,
        bool isPaid);

    MonthlyTariffResultDto CalculateMonthly(
        IReadOnlyList<DailyConsumptionInput> days,
        bool isOverdue = false);
}
