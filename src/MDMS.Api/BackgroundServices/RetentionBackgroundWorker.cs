using MDMS.Api.Configuration;
using MDMS.Api.Services.Implementations;

using Microsoft.Extensions.Options;

namespace MDMS.Api.BackgroundServices;

public sealed class RetentionBackgroundWorker
    : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;

    private readonly RetentionOptions _options;

    private readonly ILogger<RetentionBackgroundWorker> _logger;

    public RetentionBackgroundWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<RetentionOptions> options,
        ILogger<RetentionBackgroundWorker> logger)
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
                "Retention worker disabled.");

            return;
        }

        _logger.LogInformation(
            "Retention worker started. DryRun={DryRun}",
            _options.DryRun);

        using var timer = new PeriodicTimer(
            TimeSpan.FromMinutes(
                _options.IntervalMinutes));

        try
        {
            do
            {
                try
                {
                    await using var scope =
                        _scopeFactory.CreateAsyncScope();

                    var service = scope.ServiceProvider
                        .GetRequiredService<RetentionService>();

                    var result = await service.RunAsync(
                        stoppingToken);

                    _logger.LogInformation(
                        "Retention result: {Result}",
                        result);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Retention cycle failed.");
                }
            }
            while (
                await timer.WaitForNextTickAsync(
                    stoppingToken));
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
        }
    }
}