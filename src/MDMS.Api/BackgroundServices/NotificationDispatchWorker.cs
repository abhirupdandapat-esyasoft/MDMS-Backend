using MDMS.Api.Configuration;
using MDMS.Api.Services.Implementations;

using Microsoft.Extensions.Options;

namespace MDMS.Api.BackgroundServices;

public sealed class NotificationDispatchWorker
    : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;

    private readonly NotificationDispatchOptions _options;

    private readonly ILogger<NotificationDispatchWorker> _logger;

    public NotificationDispatchWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<NotificationDispatchOptions> options,
        ILogger<NotificationDispatchWorker> logger)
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
                "Automatic notification dispatcher disabled.");

            return;
        }

        _logger.LogInformation(
            "Notification dispatcher started. " +
            "Interval: {IntervalSeconds} seconds.",
            _options.IntervalSeconds);

        using var timer = new PeriodicTimer(
            TimeSpan.FromSeconds(
                _options.IntervalSeconds));

        try
        {
            do
            {
                try
                {
                    await using var scope =
                        _scopeFactory.CreateAsyncScope();

                    var service = scope.ServiceProvider
                        .GetRequiredService<
                            NotificationDispatchService>();

                    await service.RunAsync(
                        stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        "Notification dispatch cycle failed: " +
                        "{ErrorType}",
                        ex.GetType().Name);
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

        _logger.LogInformation(
            "Notification dispatcher stopped.");
    }
}