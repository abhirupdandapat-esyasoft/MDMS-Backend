namespace MDMS.Api.DTOs.Alerts;

public sealed record AlertLifecycleDetails(
    string Id,
    string Status,
    bool IsAutomaticallyGenerated,
    string? RuleKey,
    decimal? ObservedValue,
    decimal? ThresholdValue,
    DateTime CreatedAt,
    DateTime? LastDetectedAt,
    DateTime? AcknowledgedAt,
    string? AcknowledgedById,
    DateTime? ResolvedAt,
    string? ResolvedById,
    string? ResolutionNote);