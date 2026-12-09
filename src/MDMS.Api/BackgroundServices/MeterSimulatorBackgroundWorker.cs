using MDMS.Api.Configuration;
using MDMS.Api.Services.Interfaces;

using Microsoft.Extensions.Options;

namespace MDMS.Api.BackgroundServices;

public sealed class MeterSimulatorBackgroundWorker
    : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;

    private readonly MeterSimulatorOptions _options;

    private readonly ILogger<MeterSimulatorBackgroundWorker>
        _logger;

    public MeterSimulatorBackgroundWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<MeterSimulatorOptions> options,
        ILogger<MeterSimulatorBackgroundWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation(
                "Meter simulator is disabled.");

            return;
        }

        _logger.LogWarning(
            "DEMO MODE: Meter simulator enabled. " +
            "Synthetic readings will be written to PostgreSQL.");

        _logger.LogInformation(
            "Meter simulator started. Interval: {Interval}s, " +
            "Maximum meters per execution: {MaxMeters}",
            _options.IntervalSeconds,
            _options.MaxMetersPerTick);

        try
        {
            await RunOnceAsync(stoppingToken);

            using var timer = new PeriodicTimer(
                TimeSpan.FromSeconds(
                    _options.IntervalSeconds));

            while (await timer.WaitForNextTickAsync(
                stoppingToken))
            {
                await RunOnceAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
        }
        finally
        {
            _logger.LogInformation(
                "Meter simulator stopped.");
        }
    }

    private async Task RunOnceAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            await using var scope =
                _scopeFactory.CreateAsyncScope();

            var simulator = scope.ServiceProvider
                .GetRequiredService<IMeterSimulatorService>();

            var result =
                await simulator.GenerateReadingsAsync(
                    cancellationToken);

            if (!result.LockAcquired)
            {
                _logger.LogDebug(
                    "Meter simulation skipped because " +
                    "the simulator lock was unavailable.");

                return;
            }

            _logger.LogInformation(
                "Meter simulation completed. " +
                "Selected: {Selected}, " +
                "Generated: {Generated}, " +
                "Skipped: {Skipped}, " +
                "Spikes: {Spikes}, " +
                "Consumption: {Consumption} kWh",
                result.SelectedMeters,
                result.GeneratedReadings,
                result.SkippedMeters,
                result.Spikes,
                result.TotalConsumptionKwh);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Meter simulation failed. " +
                "The next scheduled execution will retry.");
        }
    }
}