namespace MDMS.Api.Configuration;

public sealed class SmtpOptions
{
    public const string SectionName = "Smtp";

    public string Host { get; set; } = "smtp.gmail.com";

    public int Port { get; set; } = 587;

    public string Email { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public string SenderName { get; set; } = "MDMS";

    public int TimeoutSeconds { get; set; } = 20;

    public string TestRecipient { get; set; } = string.Empty;
}