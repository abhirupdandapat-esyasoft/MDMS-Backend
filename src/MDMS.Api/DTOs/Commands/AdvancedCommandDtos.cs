using System.ComponentModel.DataAnnotations;

namespace MDMS.Api.DTOs.Commands;

public sealed class RetryBulkCommandDto
{
    [MaxLength(500)]
    public List<string>? CommandIds { get; set; }
}

public sealed record CommandAnalyticsDto(
    string RequestId,
    int TotalCommands,
    int Pending,
    int Queued,
    int Processing,
    int Succeeded,
    int Failed,
    int Completed,
    int TotalAttempts,
    int RetriedCommands,
    decimal SuccessRate,
    decimal FailureRate,
    decimal CompletionRate,
    double AverageExecutionMilliseconds,
    double MaximumExecutionMilliseconds,
    DateTime? FirstStartedAt,
    DateTime? LastCompletedAt);

public sealed record CommandCsvResult(byte[] Content, string FileName);
