namespace MDMS.Api.Configuration;

public sealed class MeterSimulatorOptions
{
    public const string SectionName = "MeterSimulator";

    public bool Enabled { get; set; } = false;

    public int IntervalSeconds { get; set; } = 15;

    public int MaxMetersPerTick { get; set; } = 100;

    public double SpikeProbability { get; set; } = 0.02;

    public double GapProbability { get; set; } = 0.03;

    public decimal ResidentialBaseKw { get; set; } = 1.0m;

    public decimal CommercialBaseKw { get; set; } = 4.0m;

    public decimal IndustrialBaseKw { get; set; } = 10.0m;
}