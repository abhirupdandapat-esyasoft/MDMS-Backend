using MDMS.Api.Enums;

namespace MDMS.Api.Models;

public class RolePermission
{
    public UserRole Role { get; set; }

    public string PermissionKey { get; set; } =
        string.Empty;

    public bool IsAllowed { get; set; }

    public string? UpdatedById { get; set; }

    public DateTime UpdatedAt { get; set; } =
        DateTime.UtcNow;

    public User? UpdatedBy { get; set; }
}