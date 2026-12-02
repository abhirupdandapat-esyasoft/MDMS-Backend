
using MDMS.Api.Enums;

namespace MDMS.Api.Models;

public class Notification
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    public string UserId { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public NotificationType Type { get; set; }

    public string? ReferenceId { get; set; }

    public string? AlertId { get; set; }

    public bool IsRead { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? ReadAt { get; set; }

    public User User { get; set; } = null!;

    public Alert? Alert { get; set; }
}
