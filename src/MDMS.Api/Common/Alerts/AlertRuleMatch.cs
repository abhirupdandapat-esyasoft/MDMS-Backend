using MDMS.Api.Enums;

namespace MDMS.Api.Common.Alerts;

public sealed record AlertRuleMatch(
    string RuleKey,
    string Type,
    string Title,
    string Message,
    AlertSeverity Severity,
    decimal ObservedValue,
    decimal ThresholdValue);