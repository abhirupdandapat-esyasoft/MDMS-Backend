namespace MDMS.Api.Configuration;

public sealed class CommandOutboxOptions
{
    public const string SectionName =
        "CommandOutbox";

    public bool Enabled { get; set; }

    public int PollIntervalSeconds { get; set; } = 3;

    public int BatchSize { get; set; } = 20;

    public int LeaseSeconds { get; set; } = 60;

    public int InitialRetrySeconds { get; set; } = 5;

    public int MaximumRetrySeconds { get; set; } = 300;
}
