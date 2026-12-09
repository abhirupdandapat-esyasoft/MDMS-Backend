namespace MDMS.Contracts.Commands;

public sealed record PingMeterResult(
    string MeterId,

    string MeterNumber,

    bool Reachable,

    bool Simulated,

    int LatencyMs,

    DateTime CheckedAt,

    DateTime? LastReadingAt);

public sealed record LatestMeterReadingResult(
    string MeterId,

    string MeterNumber,

    long ReadingId,

    decimal ConsumptionKwh,

    decimal? CumulativeReading,

    DateTime ReadingTimestamp,

    DateTime RetrievedAt);
