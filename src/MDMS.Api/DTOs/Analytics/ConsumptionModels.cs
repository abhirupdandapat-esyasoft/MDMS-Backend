using System.ComponentModel.DataAnnotations;

namespace MDMS.Api.DTOs.Analytics;

public sealed class ConsumptionRequest
{
    [Required]
    public string Range { get; set; } = "week";

    public DateOnly? Date { get; set; }

    public string? ZoneId { get; set; }

    [MaxLength(100)]
    public List<string> MeterIds { get; set; } = [];
}

public sealed record ConsumptionPoint(
    string Label,
    decimal Units,
    int ReadingCount,
    decimal? PreviousUnits,
    int PreviousReadingCount);

public sealed record ZoneConsumptionSummary(
    string ZoneId,
    string ZoneName,
    decimal Current,
    decimal? Previous,
    int ReadingCount,
    int PreviousReadingCount,
    int RecordedBuckets);

public sealed record ConsumptionResult(
    string Range,
    DateOnly ReferenceDate,
    DateOnly From,
    DateOnly To,
    List<ConsumptionPoint> Points,
    List<ZoneConsumptionSummary> Zones);