
namespace MDMS.Api.Models;

public class AuditLog
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    public string? ActorId { get; set; }

    public string? ZoneId { get; set; }

    public string Action { get; set; } = string.Empty;

    public string ResourceType { get; set; } = string.Empty;

    public string ResourceId { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Result { get; set; } = string.Empty;

    public string? OldValues { get; set; }

    public string? NewValues { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public User? Actor { get; set; }

    public Zone? Zone { get; set; }
}
