using System.Text.Json;

using MDMS.Api.Common.Messaging;
using MDMS.Api.Configuration;

using MDMS.Contracts.Commands;

using MDMS.Worker.Configuration;
using MDMS.Worker.Models;
using MDMS.Worker.Services;

using Microsoft.Extensions.Options;

using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace MDMS.Worker.Consumers;

public sealed class MeterCommandConsumer
    : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;

    private readonly RabbitMqOptions _rabbitOptions;

    private readonly WorkerOptions _workerOptions;

    private readonly ILogger<MeterCommandConsumer> _logger;

    public MeterCommandConsumer(
        IServiceScopeFactory scopeFactory,
        IOptions<RabbitMqOptions> rabbitOptions,
        IOptions<WorkerOptions> workerOptions,
        ILogger<MeterCommandConsumer> logger)
    {
        _scopeFactory = scopeFactory;

        _rabbitOptions = rabbitOptions.Value;

        _workerOptions = workerOptions.Value;

        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        if (!_workerOptions.Enabled
            || !_rabbitOptions.Enabled)
        {
            _logger.LogInformation(
                "Meter command consumer is disabled.");

            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ConsumeAsync(stoppingToken);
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
                    "RabbitMQ consumer connection failed.");
            }

            try
            {
                await Task.Delay(
                    TimeSpan.FromSeconds(
                        _workerOptions.ReconnectDelaySeconds),
                    stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }

        _logger.LogInformation(
            "Meter command consumer stopped.");
    }

    private async Task ConsumeAsync(
        CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _rabbitOptions.HostName,

            Port = _rabbitOptions.Port,

            UserName = _rabbitOptions.UserName,

            Password = _rabbitOptions.Password,

            VirtualHost = _rabbitOptions.VirtualHost,

            ClientProvidedName = _rabbitOptions.ClientProvidedName,

            AutomaticRecoveryEnabled = false,

            ConsumerDispatchConcurrency = 1,

            RequestedHeartbeat =
                TimeSpan.FromSeconds(
                    _rabbitOptions.RequestedHeartbeatSeconds),

            RequestedConnectionTimeout =
                TimeSpan.FromSeconds(
                    _rabbitOptions.ConnectionTimeoutSeconds)
        };

        await using var connection =
            await factory.CreateConnectionAsync(
                stoppingToken);

        await using var channel =
            await connection.CreateChannelAsync(
                cancellationToken: stoppingToken);

        await RabbitMqTopology.DeclareAsync(
            channel,
            stoppingToken);

        await channel.BasicQosAsync(
            prefetchSize: 0,

            prefetchCount:
                _rabbitOptions.PrefetchCount,

            global: false,

            cancellationToken: stoppingToken);

        var disconnected =
            new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);

        connection.ConnectionShutdownAsync +=
            (_, _) =>
            {
                disconnected.TrySetResult(true);

                return Task.CompletedTask;
            };

        channel.ChannelShutdownAsync +=
            (_, _) =>
            {
                disconnected.TrySetResult(true);

                return Task.CompletedTask;
            };

        using var deliveryCancellation =
            CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        var deliveryToken = deliveryCancellation.Token;

        var consumer =
            new AsyncEventingBasicConsumer(channel);

        consumer.UnregisteredAsync += (_, _) =>
        {
            disconnected.TrySetResult(true);
            return Task.CompletedTask;
        };

        consumer.ReceivedAsync += async (_, delivery) =>
        {
            try
            {
                await HandleDeliveryAsync(
                    channel,
                    delivery,
                    deliveryToken);
            }
            catch (OperationCanceledException) when (deliveryToken.IsCancellationRequested)
            {
                // Closing the channel returns any unacknowledged delivery to RabbitMQ.
            }
            catch (Exception exception)
            {
                _logger.LogWarning(
                    exception,
                    "Delivery handling interrupted.");

                disconnected.TrySetResult(true);
            }
        };

        var consumerTag =
            await channel.BasicConsumeAsync(
                queue:
                    CommandMessagingConstants.Queue,

                autoAck: false,

                consumer: consumer,

                cancellationToken: stoppingToken);

        _logger.LogInformation(
            "Consuming queue {Queue} with prefetch {Prefetch}.",
            CommandMessagingConstants.Queue,
            _rabbitOptions.PrefetchCount);

        try
        {
            await disconnected.Task.WaitAsync(stoppingToken);
            _logger.LogWarning("RabbitMQ consumer disconnected.");
        }
        finally
        {
            await deliveryCancellation.CancelAsync();

            if (channel.IsOpen)
            {
                using var timeout =
                    new CancellationTokenSource(
                        TimeSpan.FromSeconds(5));

                try
                {
                    await channel.BasicCancelAsync(
                        consumerTag,
                        cancellationToken: timeout.Token);
                }
                catch (Exception exception)
                {
                    _logger.LogWarning(
                        exception,
                        "Consumer cancellation interrupted.");
                }
            }
        }
    }

    private async Task HandleDeliveryAsync(
        IChannel channel,
        BasicDeliverEventArgs delivery,
        CancellationToken cancellationToken)
    {
        MeterCommandMessage message;

        try
        {
            message =
                CommandMessageSerializer.Deserialize(
                    delivery.Body.Span);
        }
        catch (Exception exception)
            when (exception is JsonException
                or ArgumentException)
        {
            _logger.LogWarning(
                exception,
                "Invalid RabbitMQ message rejected.");

            await channel.BasicRejectAsync(
                deliveryTag: delivery.DeliveryTag,
                requeue: false,
                cancellationToken: cancellationToken);

            return;
        }

        CommandDeliveryResult result;

        try
        {
            await using var scope =
                _scopeFactory.CreateAsyncScope();

            var processor = scope.ServiceProvider
                .GetRequiredService<ICommandProcessor>();

            result = await processor.ProcessAsync(
                message,
                cancellationToken);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            return;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Unable to safely persist command {CommandId}.",
                message.CommandId);

            await Task.Delay(
                TimeSpan.FromSeconds(
                    _workerOptions.ReconnectDelaySeconds),
                cancellationToken);

            await channel.BasicNackAsync(
                deliveryTag: delivery.DeliveryTag,
                multiple: false,
                requeue: true,
                cancellationToken: cancellationToken);

            return;
        }

        switch (result.Outcome)
        {
            case CommandDeliveryOutcome.Completed:

            case CommandDeliveryOutcome.AlreadyCompleted:

                await channel.BasicAckAsync(
                    deliveryTag: delivery.DeliveryTag,
                    multiple: false,
                    cancellationToken: cancellationToken);

                _logger.LogInformation(
                    "Acknowledged command {CommandId}: {Outcome}.",
                    message.CommandId,
                    result.Outcome);

                break;

            case CommandDeliveryOutcome.InvalidMessage:

                await channel.BasicRejectAsync(
                    deliveryTag: delivery.DeliveryTag,
                    requeue: false,
                    cancellationToken: cancellationToken);

                break;

            case CommandDeliveryOutcome.Retry:

            case CommandDeliveryOutcome.LeaseBusy:

                var delay = Math.Clamp(
                    result.RetryAfterSeconds,
                    1,
                    600);

                _logger.LogInformation(
                    "Command {CommandId} will be redelivered after {Delay}s.",
                    message.CommandId,
                    delay);

                await Task.Delay(
                    TimeSpan.FromSeconds(delay),
                    cancellationToken);

                await channel.BasicNackAsync(
                    deliveryTag: delivery.DeliveryTag,
                    multiple: false,
                    requeue: true,
                    cancellationToken: cancellationToken);

                break;

            default:

                throw new InvalidOperationException(
                    "Unsupported command delivery outcome.");
        }
    }
}
