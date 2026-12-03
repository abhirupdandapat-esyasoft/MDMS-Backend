using System.ComponentModel.DataAnnotations;

namespace MDMS.Api.DTOs.Settings;

public sealed class UpdateProfileRequest
{
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = "";

    [Required]
    [EmailAddress]
    [MaxLength(254)]
    public string Email { get; set; } = "";

    [Required]
    [RegularExpression(@"\A\+?[0-9]{7,15}\z")]
    public string Phone { get; set; } = "";

    [MaxLength(128)]
    public string? CurrentPassword { get; set; }
}

public sealed class ChangePasswordRequest
{
    [Required]
    [MaxLength(128)]
    public string CurrentPassword { get; set; } = "";

    [Required]
    [StringLength(128, MinimumLength = 8)]
    public string NewPassword { get; set; } = "";

    [Required]
    [Compare(nameof(NewPassword))]
    public string ConfirmPassword { get; set; } = "";
}

public class NotificationPreferencesRequest
{
    [Required]
    public bool? EmailNotifications { get; set; }

    [Required]
    public bool? SmsNotifications { get; set; }
}

public sealed class UpdateZoneSettingsRequest
    : NotificationPreferencesRequest
{
    [Required]
    [Range(typeof(decimal), "0", "1000000000")]
    public decimal? HighConsumptionThreshold { get; set; }

    [Required]
    [Range(typeof(decimal), "0", "1000000000")]
    public decimal? LowConsumptionThreshold { get; set; }

    [Required]
    [Range(1, 100000)]
    public int? AbnormalReadingFrequency { get; set; }

    [Required]
    [Range(1, 3650)]
    public int? InactiveMeterDays { get; set; }
}

public sealed class UpdateEnterpriseSettingsRequest
    : NotificationPreferencesRequest
{
    [Required]
    [Range(1, 1200)]
    public int? DataRetentionMonths { get; set; }

    [Required]
    [Range(1, 1200)]
    public int? AuditRetentionMonths { get; set; }

    [Required]
    [Range(1, 1440)]
    public int? AutoLogoutMinutes { get; set; }

    [Required]
    [Range(1, 120)]
    public int? PasswordResetExpiryMinutes { get; set; }

    [Required]
    [MaxLength(100)]
    public string Timezone { get; set; } = "";

    [Required]
    [RegularExpression(@"\A(en|hi)\z")]
    public string Language { get; set; } = "";

    [Required]
    [RegularExpression(@"\A[A-Z]{3}\z")]
    public string Currency { get; set; } = "";
}

public sealed record SettingsWriteResult(
    string Message,
    bool RequiresLogin = false);