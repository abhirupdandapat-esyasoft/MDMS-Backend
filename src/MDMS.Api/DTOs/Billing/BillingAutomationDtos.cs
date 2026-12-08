namespace MDMS.Api.DTOs.Billing;

public sealed record OverdueProcessingResultDto(
    DateOnly AsOfDate,
    int Processed,
    int Skipped,
    int Failed,
    decimal TotalLateFees
);

public sealed record BillingAutomationResultDto(
    DateOnly AsOfDate,
    int MonthlyJobsExecuted,
    int MonthlyJobsSkipped,
    int MonthlyJobsFailed,
    OverdueProcessingResultDto OverdueProcessing,
    int RemindersCreated
);