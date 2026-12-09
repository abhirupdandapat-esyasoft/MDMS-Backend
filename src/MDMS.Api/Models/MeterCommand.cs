using MDMS.Contracts.Commands;

namespace MDMS.Api.Models;

public sealed class MeterCommand
{
    public string Id { get; set; } =
        Guid.NewGuid().ToString();

    public string BulkCommandRequestId { get; set; } =
        string.Empty;

    public string MeterId { get; set; } =
        string.Empty;

    public string ZoneId { get; set; } =
        string.Empty;

    public MeterCommandType CommandType { get; set; }

    public MeterCommandStatus Status { get; set; } =
        MeterCommandStatus.Pending;

    public int AttemptCount { get; set; }

    public int MaxAttempts { get; set; } = 3;

    public string? WorkerId { get; set; }

    public string? ProcessingToken { get; set; }

    public DateTime? LeaseExpiresAt { get; set; }

    public DateTime? NextAttemptAt { get; set; }

    public string? ResultJson { get; set; }

    public string? ErrorCode { get; set; }

    public string? ErrorMessage { get; set; }

    public DateTime CreatedAt { get; set; } =
        DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } =
        DateTime.UtcNow;

    public DateTime? QueuedAt { get; set; }

    public DateTime? StartedAt { get; set; }

    public DateTime? LastAttemptAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    public long? ExecutionDurationMs { get; set; }

    public BulkCommandRequest BulkCommandRequest
        { get; set; } = null!;

    public Meter Meter { get; set; } =
        null!;

    public Zone Zone { get; set; } =
        null!;

    public ICollection<CommandOutboxMessage> OutboxMessages
        { get; set; } =
            new List<CommandOutboxMessage>();
}
