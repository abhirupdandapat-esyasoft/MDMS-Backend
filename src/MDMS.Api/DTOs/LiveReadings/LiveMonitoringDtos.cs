namespace MDMS.Api.DTOs.LiveReadings;

public sealed record LiveMeterOptionDto(
    string Id,
    string MeterNumber,
    string ZoneId,
    string TariffCategory,
    bool IsActive,
    decimal LastReading,
    DateTime? LastReadingAt);

public sealed record LiveMonitoringPointDto(
    string MeterId,
    string MeterNumber,
    string ZoneId,
    DateTime Timestamp,
    decimal ConsumptionKwh,
    decimal? CumulativeReading,
    decimal? PowerKw,
    bool? IsSimulated,
    bool? IsSpike);

public sealed record LiveMonitoringResponse(
    LiveMeterOptionDto Meter,
    IReadOnlyList<LiveMonitoringPointDto> Readings,
    DateTime ServerTime,
    int WindowMinutes,
    int Limit);