namespace MDMS.Api.Models;

public sealed class CommandOutboxMessage
{
    public string Id { get; set; } =
        Guid.NewGuid().ToString();

    public string MeterCommandId { get; set; } =
        string.Empty;

    public string MessageType { get; set; } =
        "meter.command.execute";

    public string PayloadJson { get; set; } =
        string.Empty;

    public int PublishAttempts { get; set; }

    public DateTime CreatedAt { get; set; } =
        DateTime.UtcNow;

    public DateTime AvailableAt { get; set; } =
        DateTime.UtcNow;

    public DateTime? LastAttemptAt { get; set; }

    public DateTime? PublishedAt { get; set; }

    public string? PublisherId { get; set; }

    public string? PublishToken { get; set; }

    public DateTime? LeaseExpiresAt { get; set; }

    public string? LastError { get; set; }

    public MeterCommand MeterCommand { get; set; } =
        null!;
}
