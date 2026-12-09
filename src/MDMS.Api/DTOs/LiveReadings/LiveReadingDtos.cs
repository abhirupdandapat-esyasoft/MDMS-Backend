namespace MDMS.Api.DTOs.LiveReadings;

public sealed record LiveMeterReadingDto(
    string MeterId,
    string MeterNumber,
    string ZoneId,
    DateTime Timestamp,
    decimal ConsumptionKwh,
    decimal CumulativeReading,
    decimal PowerKw,
    bool IsSimulated,
    bool IsSpike);

public sealed record LiveMeterReadingEnvelope(
    string OwnerId,
    LiveMeterReadingDto Reading);