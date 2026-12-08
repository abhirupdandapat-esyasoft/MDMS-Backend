namespace MDMS.Api.DTOs.Billing;

public sealed record BillingSummaryDto(
    int TotalBills,
    int PaidBills,
    int PendingBills,
    int OverdueBills,
    decimal TotalBilled,
    decimal TotalPaid,
    decimal Outstanding,
    decimal OverdueAmount,
    decimal TotalLateFees,
    decimal TotalConsumption
);

public sealed record BillFinancialDetailsDto(
    string Id,
    string BillNumber,
    string? TariffVersion,
    decimal? EnergyCharge,
    decimal? FixedCharge,
    decimal? TaxAmount,
    decimal LateFee,
    decimal Amount,
    DateTime? LateFeeAppliedAt
);

public sealed record BillingTrendDto(
    string Month,
    decimal Billed,
    decimal Paid,
    decimal Outstanding
);