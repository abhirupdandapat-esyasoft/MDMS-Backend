
using MDMS.Api.Enums;

namespace MDMS.Api.Models;

public class UserSettings
{
    public string UserId { get; set; } = string.Empty;

    public ThemeMode Theme { get; set; } = ThemeMode.System;

    public string Language { get; set; } = "en";

    public bool EmailNotifications { get; set; } = true;

    public bool SmsNotifications { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public User User { get; set; } = null!;
}
