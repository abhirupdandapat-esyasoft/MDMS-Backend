namespace MDMS.Api.Common.Retention;

public sealed record RetentionResult(
    bool LockAcquired,
    bool DryRun,
    DateTime DataCutoff,
    DateTime AuditCutoff,
    long EligibleMeterReadings,
    long EligibleAuditLogs,
    int DeletedMeterReadings,
    int DeletedAuditLogs);