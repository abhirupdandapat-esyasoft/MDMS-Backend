namespace MDMS.Api.Configuration;

public sealed class NotificationDispatchOptions
{
    public const string SectionName =
        "NotificationDispatch";

    public bool Enabled { get; set; }

    public bool EmailEnabled { get; set; } = true;

    public bool SmsEnabled { get; set; } = true;

    public int IntervalSeconds { get; set; } = 15;

    public int BatchSize { get; set; } = 20;

    public int LookbackHours { get; set; } = 24;

    public string AllowedEmailRecipient { get; set; }
        = string.Empty;
}