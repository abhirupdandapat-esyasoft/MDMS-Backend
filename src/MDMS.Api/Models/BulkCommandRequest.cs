using MDMS.Contracts.Commands;

namespace MDMS.Api.Models;

public sealed class BulkCommandRequest
{
    public string Id { get; set; } =
        Guid.NewGuid().ToString();

    public string RequestNumber { get; set; } =
        string.Empty;

    public string RequestedById { get; set; } =
        string.Empty;

    public string? ZoneId { get; set; }

    public MeterCommandType CommandType { get; set; }

    public string IdempotencyKey { get; set; } =
        string.Empty;

    public string RequestHash { get; set; } =
        string.Empty;

    public int TotalCommands { get; set; }

    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; } =
        DateTime.UtcNow;

    public DateTime? StartedAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    public User RequestedBy { get; set; } =
        null!;

    public Zone? Zone { get; set; }

    public ICollection<MeterCommand> Commands
        { get; set; } =
            new List<MeterCommand>();
}
