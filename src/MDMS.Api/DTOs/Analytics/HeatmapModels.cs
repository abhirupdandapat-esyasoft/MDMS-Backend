namespace MDMS.Api.DTOs.Analytics;

public sealed record HeatmapCellDto(
    string Date,
    decimal? Units,
    long ReadingCount);

public sealed record HeatmapZoneDto(
    string ZoneId,
    string ZoneName,
    decimal? TotalUnits,
    long ReadingCount,
    List<HeatmapCellDto> Cells);

public sealed record HeatmapResult(
    string Range,
    int Year,
    int? Month,
    decimal MaxCellUnits,
    decimal TotalUnits,
    List<string> Buckets,
    List<HeatmapZoneDto> Zones);

public sealed class HeatmapAggregate
{
    public string ZoneId { get; set; } = string.Empty;

    public DateOnly BucketDate { get; set; }

    public decimal Units { get; set; }

    public long ReadingCount { get; set; }
}