namespace MDMS.Api.Configuration;

public sealed class SmsOptions
{
    public const string SectionName = "Sms";

    public bool Enabled { get; set; }

    public string ApiKey { get; set; } = string.Empty;

    public string DeviceId { get; set; } = string.Empty;

    public string AllowedRecipient { get; set; } = string.Empty;
}