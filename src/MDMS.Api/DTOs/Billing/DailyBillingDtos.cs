namespace MDMS.Api.DTOs.Billing;

public sealed record DailyConsumptionInput(
    DateOnly Date,
    decimal Reading,
    decimal ConsumptionKwh
);

public sealed record DailyTariffBreakdownDto(
    DateOnly Date,
    decimal Reading,
    decimal ConsumptionKwh,
    decimal EnergyCharge,
    decimal FixedCharge,
    decimal TaxAmount,
    decimal LateFee,
    decimal Cost
);

public sealed record MonthlyTariffResultDto(
    TariffBreakdownDto Breakdown,
    IReadOnlyList<DailyTariffBreakdownDto> Days
);