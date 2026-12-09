using MDMS.Api.Configuration;
using MDMS.Api.Services.Interfaces;

using Microsoft.Extensions.Options;

namespace MDMS.Api.Services.Implementations;

public sealed class AutomaticAlertBackgroundWorker
    : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;

    private readonly AlertEngineOptions _options;

    private readonly ILogger<
        AutomaticAlertBackgroundWorker> _logger;

    public AutomaticAlertBackgroundWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<AlertEngineOptions> options,
        ILogger<AutomaticAlertBackgroundWorker> logger)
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
                "Automatic alert engine is disabled.");

            return;
        }

        _logger.LogInformation(
            "Automatic alert engine started. " +
            "Evaluation interval: {Interval} seconds.",
            _options.EvaluationIntervalSeconds);

        using var timer = new PeriodicTimer(
            TimeSpan.FromSeconds(
                _options.EvaluationIntervalSeconds));

        try
        {
            await EvaluateOnceAsync(stoppingToken);

            while (
                await timer.WaitForNextTickAsync(
                    stoppingToken))
            {
                await EvaluateOnceAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation(
                "Automatic alert engine stopped.");
        }
    }

    private async Task EvaluateOnceAsync(
        CancellationToken ct)
    {
        try
        {
            await using var scope =
                _scopeFactory.CreateAsyncScope();

            var service = scope.ServiceProvider
                .GetRequiredService<
                    IAutomaticAlertService>();

            var result =
                await service.EvaluateAsync(ct);

            if (result.Skipped)
            {
                return;
            }

            _logger.LogInformation(
                "Alert evaluation completed. " +
                "Meters: {Meters}, " +
                "Violations: {Violations}, " +
                "Created: {Created}, " +
                "Updated: {Updated}, " +
                "Failed: {Failed}.",
                result.MetersEvaluated,
                result.RulesViolated,
                result.AlertsCreated,
                result.ExistingAlertsUpdated,
                result.FailedMeters);
        }
        catch (OperationCanceledException)
            when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Automatic alert evaluation cycle failed.");
        }
    }
}