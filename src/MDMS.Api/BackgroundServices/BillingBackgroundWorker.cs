
using MDMS.Api.Configuration;
using MDMS.Api.Services.Interfaces;

using Microsoft.Extensions.Options;

namespace MDMS.Api.BackgroundServices;

public sealed class BillingBackgroundWorker
    : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly BillingAutomationOptions _options;
    private readonly ILogger<BillingBackgroundWorker> _logger;

    public BillingBackgroundWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<BillingAutomationOptions> options,
        ILogger<BillingBackgroundWorker> logger)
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
                "Billing automation is disabled.");

            return;
        }

        _logger.LogInformation(
            "Billing automation started.");

        using var timer = new PeriodicTimer(
            TimeSpan.FromSeconds(
                _options.PollIntervalSeconds));

        try
        {
            do
            {
                await ExecuteCycleAsync(stoppingToken);
            }
            while (
                await timer.WaitForNextTickAsync(
                    stoppingToken));
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation(
                "Billing automation stopped.");
        }
    }

    private async Task ExecuteCycleAsync(
        CancellationToken ct)
    {
        try
        {
            await using var scope =
                _scopeFactory.CreateAsyncScope();

            var service = scope.ServiceProvider
                .GetRequiredService<IBillingAutomationService>();

            var result = await service.RunAsync(ct);

            _logger.LogInformation(
                "Billing cycle completed. " +
                "Monthly jobs: {Jobs}, " +
                "Failed jobs: {FailedJobs}, " +
                "Overdue bills: {Overdue}, " +
                "Reminders: {Reminders}",
                result.MonthlyJobsExecuted,
                result.MonthlyJobsFailed,
                result.OverdueProcessing.Processed,
                result.RemindersCreated);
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
                "Billing automation cycle failed.");
        }
    }
}
