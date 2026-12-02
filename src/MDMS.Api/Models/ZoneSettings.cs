namespace MDMS.Api.Models;

public class ZoneSettings
{
    public string ZoneId { get; set; } = string.Empty;

    public decimal HighConsumptionThreshold { get; set; } = 500;

    public decimal LowConsumptionThreshold { get; set; } = 10;

    public int AbnormalReadingFrequency { get; set; } = 3;

    public int InactiveMeterDays { get; set; } = 7;

    public bool EmailNotifications { get; set; } = true;

    public bool SmsNotifications { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Zone Zone { get; set; } = null!;
}