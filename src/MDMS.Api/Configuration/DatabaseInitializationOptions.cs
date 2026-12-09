namespace MDMS.Api.Configuration;

public sealed class DatabaseInitializationOptions
{
    public const string SectionName = "DatabaseInitialization";

    public bool ApplyMigrationsOnStartup { get; set; }

    public int StartupTimeoutSeconds { get; set; } = 120;
}
