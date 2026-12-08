
using System.ComponentModel.DataAnnotations;

namespace MDMS.Api.DTOs.Billing;

public sealed record TariffDefinitionDto(
    string Version,
    string Currency,
    decimal Slab1Limit,
    decimal Slab2Limit,
    decimal Slab1Rate,
    decimal Slab2Rate,
    decimal Slab3Rate,
    decimal FixedCharge,
    decimal TaxRate,
    decimal LateFee,
    int DueDay
);

public sealed record TariffBreakdownDto(
    string TariffVersion,
    string Currency,
    decimal ConsumptionKwh,
    decimal Slab1Units,
    decimal Slab2Units,
    decimal Slab3Units,
    decimal Slab1Charge,
    decimal Slab2Charge,
    decimal Slab3Charge,
    decimal EnergyCharge,
    decimal FixedCharge,
    decimal TaxAmount,
    decimal LateFee,
    decimal TotalAmount
);

public sealed class CalculateTariffRequest
{
    [Required]
    [Range(typeof(decimal), "0", "1000000000")]
    public decimal? ConsumptionKwh { get; set; }

    public bool IsOverdue { get; set; }
}
