using MDMS.Api.Enums;

namespace MDMS.Api.Models;

public class ScheduledJobExecution
{
    public string Id { get; set; } =
        Guid.NewGuid().ToString();

    public string JobName { get; set; } =
        string.Empty;

    public string ExecutionKey { get; set; } =
        string.Empty;

    public ScheduledJobStatus Status { get; set; } =
        ScheduledJobStatus.Running;

    public int AttemptCount { get; set; } = 1;

    public int ProcessedCount { get; set; }

    public string? ErrorMessage { get; set; }

    public DateTime StartedAt { get; set; } =
        DateTime.UtcNow;

    public DateTime? CompletedAt { get; set; }

    public DateTime? LeaseExpiresAt { get; set; }

    public string? WorkerId { get; set; }
}