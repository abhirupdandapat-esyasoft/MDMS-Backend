using MDMS.Api.Configuration;
using MDMS.Api.Services.Interfaces;

using Microsoft.Extensions.Options;

namespace MDMS.Api.Services.Implementations;

public sealed class CommandOutboxBackgroundWorker
    : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;

    private readonly CommandOutboxOptions _options;

    private readonly RabbitMqOptions _rabbitMqOptions;

    private readonly ILogger<CommandOutboxBackgroundWorker>
        _logger;

    public CommandOutboxBackgroundWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<CommandOutboxOptions> options,
        IOptions<RabbitMqOptions> rabbitMqOptions,
        ILogger<CommandOutboxBackgroundWorker> logger)
    {
        _scopeFactory = scopeFactory;

        _options = options.Value;

        _rabbitMqOptions = rabbitMqOptions.Value;

        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        if (!_options.Enabled
            || !_rabbitMqOptions.Enabled)
        {
            _logger.LogInformation(
                "Command outbox dispatcher is disabled.");

            return;
        }

        _logger.LogInformation(
            "Command outbox dispatcher started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope =
                    _scopeFactory.CreateAsyncScope();

                var service = scope.ServiceProvider
                    .GetRequiredService<ICommandOutboxService>();

                var count = await service.DispatchAsync(
                    stoppingToken);

                if (count > 0)
                {
                    _logger.LogInformation(
                        "Published {Count} command messages.",
                        count);
                }
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Command outbox dispatch iteration failed.");
            }

            try
            {
                await Task.Delay(
                    TimeSpan.FromSeconds(
                        _options.PollIntervalSeconds),
                    stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }

        _logger.LogInformation(
            "Command outbox dispatcher stopped.");
    }
}
