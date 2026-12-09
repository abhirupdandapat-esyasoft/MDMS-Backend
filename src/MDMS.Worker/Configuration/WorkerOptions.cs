namespace MDMS.Worker.Configuration;

public sealed class WorkerOptions
{
    public const string SectionName = "CommandWorker";

    public bool Enabled { get; set; } = true;

    public int ReconnectDelaySeconds { get; set; } = 5;

    public int ShutdownTimeoutSeconds { get; set; } = 30;

    public int PingFreshnessMinutes { get; set; } = 60;
}
