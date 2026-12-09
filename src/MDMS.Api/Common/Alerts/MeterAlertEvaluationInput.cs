namespace MDMS.Api.Common.Alerts;

public sealed record MeterAlertEvaluationInput(
    string MeterNumber,
    bool IsActive,
    DateTime InstalledAt,
    DateTime? LastReadingAt,
    DateTime EvaluationTime,
    decimal ConsumptionKwh,
    bool HasSufficientHistory,
    int RecentReadingCount,
    decimal HighConsumptionThreshold,
    decimal LowConsumptionThreshold,
    int AbnormalReadingFrequency,
    int InactiveMeterDays);