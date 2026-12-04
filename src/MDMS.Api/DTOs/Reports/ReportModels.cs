using System.ComponentModel.DataAnnotations;

namespace MDMS.Api.DTOs.Reports;

public sealed class ConsumptionReportRequest
{
    [Required]
    public DateOnly? From { get; set; }

    [Required]
    public DateOnly? To { get; set; }

    [Required]
    [MaxLength(100)]
    public List<string> MeterIds { get; set; } = [];
}

public sealed record ReportDay(
    DateOnly Date,
    decimal Units,
    int ReadingCount);

public sealed record ConsumptionReportResult(
    string ZoneId,
    DateOnly From,
    DateOnly To,
    string[] MeterIds,
    int MeterCount,
    decimal TotalConsumption,
    List<ReportDay> Days);