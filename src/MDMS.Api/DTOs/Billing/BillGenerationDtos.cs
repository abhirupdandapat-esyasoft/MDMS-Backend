
using System.ComponentModel.DataAnnotations;

namespace MDMS.Api.DTOs.Billing;

public sealed class GenerateBillsRequest
{
    [Range(2000, 2100)]
    public int Year { get; set; }

    [Range(1, 12)]
    public int Month { get; set; }
}

public sealed record BillGenerationItemDto(
    string MeterId,
    string MeterNumber,
    string Status,
    string? BillId,
    decimal? Amount,
    string? Reason
);

public sealed record BillGenerationResultDto(
    DateOnly PeriodStart,
    DateOnly PeriodEnd,
    int TotalMeters,
    int Generated,
    int Skipped,
    int Failed,
    decimal TotalGeneratedAmount,
    IReadOnlyList<BillGenerationItemDto> Results
);
