namespace MDMS.Api.Models;

public class EnterpriseSettings
{
    public int Id { get; set; } = 1;

    public int DataRetentionMonths { get; set; } = 24;

    public int AuditRetentionMonths { get; set; } = 12;

    public int SessionTimeoutMinutes { get; set; } = 30;

    public int PasswordResetExpiryMinutes { get; set; } = 30;

    public string DefaultLanguage { get; set; } = "en";

    public string TimeZone { get; set; } = "Asia/Kolkata";

    public string Currency { get; set; } = "INR";

    public bool EmailNotifications { get; set; } = true;

    public bool SmsNotifications { get; set; } = true;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}