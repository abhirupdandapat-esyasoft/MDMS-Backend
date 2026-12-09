namespace MDMS.Api.Configuration;

public sealed class RetentionOptions
{
    public const string SectionName = "Retention";

    public bool Enabled { get; set; } = false;

    public bool DryRun { get; set; } = true;

    public int IntervalMinutes { get; set; } = 60;

    public int BatchSize { get; set; } = 5000;

    public int MaxBatchesPerRun { get; set; } = 10;
}