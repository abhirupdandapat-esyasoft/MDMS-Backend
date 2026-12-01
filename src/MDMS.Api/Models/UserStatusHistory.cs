
namespace MDMS.Api.Models;

public class UserStatusHistory
{
    public long Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public string? ChangedById { get; set; }

    public bool IsActive { get; set; }

    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;

    public User User { get; set; } = null!;

    public User? ChangedBy { get; set; }
}
