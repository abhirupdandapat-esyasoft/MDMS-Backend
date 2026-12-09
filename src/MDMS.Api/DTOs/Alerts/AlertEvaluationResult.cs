namespace MDMS.Api.DTOs.Alerts;

public sealed record AlertEvaluationResult(
    DateTime EvaluatedAt,
    int MetersEvaluated,
    int RulesViolated,
    int AlertsCreated,
    int ExistingAlertsUpdated,
    int FailedMeters,
    bool Skipped);