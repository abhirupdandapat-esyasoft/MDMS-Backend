namespace MDMS.Api.Services.Interfaces;

public sealed record MeterSimulationResult(
    int SelectedMeters,
    int GeneratedReadings,
    int SkippedMeters,
    int Spikes,
    decimal TotalConsumptionKwh,
    bool LockAcquired);

public interface IMeterSimulatorService
{
    Task<MeterSimulationResult> GenerateReadingsAsync(
        CancellationToken cancellationToken = default);
}