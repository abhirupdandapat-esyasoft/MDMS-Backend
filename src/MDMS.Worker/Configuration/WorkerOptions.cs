namespace MDMS.Worker.Configuration;

public sealed class WorkerOptions
{
    public const string SectionName = "CommandWorker";

    public bool Enabled { get; set; } = true;

    public int ReconnectDelaySeconds { get; set; } = 5;

    public int ShutdownTimeoutSeconds { get; set; } = 30;

    public int PingFreshnessMinutes { get; set; } = 60;

    public int MaxAttempts { get; set; } = 3;

    public int RetryDelaySeconds { get; set; } = 5;

    public int ProcessingLeaseSeconds { get; set; } = 60;

    public int ExecutionTimeoutSeconds { get; set; } = 20;
}
