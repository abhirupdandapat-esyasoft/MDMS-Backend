namespace MDMS.Api.Configuration;

public sealed class AlertEngineOptions
{
    public const string SectionName = "AlertEngine";

    public bool Enabled { get; set; } = false;

    public int EvaluationIntervalSeconds { get; set; } = 15;

    public int ConsumptionWindowHours { get; set; } = 24;

    public int MinimumHistoryHours { get; set; } = 20;

    public int FrequencyWindowSeconds { get; set; } = 15;

    public int BatchSize { get; set; } = 100;

    public decimal CriticalConsumptionMultiplier
    {
        get;
        set;
    } = 2m;
}