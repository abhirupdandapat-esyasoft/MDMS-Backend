namespace MDMS.Api.Configuration;

public sealed class BillingAutomationOptions
{
    public const string SectionName =
        "BillingAutomation";

    public bool Enabled { get; set; }

    public int PollIntervalSeconds { get; set; } = 60;

    public int ReminderDaysBeforeDue { get; set; } = 3;

    public int RetryIntervalMinutes { get; set; } = 60;

    public int CatchUpMonths { get; set; } = 3;
}