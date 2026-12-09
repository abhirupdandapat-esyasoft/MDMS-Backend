using MDMS.Api.Common.Messaging;
using MDMS.Api.Configuration;
using MDMS.Api.Services.Interfaces;

using MDMS.Contracts.Commands;

using Microsoft.Extensions.Options;

using RabbitMQ.Client;

namespace MDMS.Api.Services.Implementations;

public sealed class RabbitMqMeterCommandPublisher
    : IMeterCommandPublisher
{
    private readonly IRabbitMqConnection _connection;

    private readonly RabbitMqOptions _options;

    private readonly ILogger<RabbitMqMeterCommandPublisher>
        _logger;

    public RabbitMqMeterCommandPublisher(
        IRabbitMqConnection connection,
        IOptions<RabbitMqOptions> options,
        ILogger<RabbitMqMeterCommandPublisher> logger)
    {
        _connection = connection;

        _options = options.Value;

        _logger = logger;
    }

    public async Task PublishAsync(
        MeterCommandMessage message,
        CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            throw new InvalidOperationException(
                "RabbitMQ integration is disabled.");
        }

        var body =
            CommandMessageSerializer.SerializeToUtf8Bytes(
                message);

        using var timeout =
            CancellationTokenSource
                .CreateLinkedTokenSource(
                    cancellationToken);

        timeout.CancelAfter(
            TimeSpan.FromSeconds(
                _options.PublishTimeoutSeconds));

        var token = timeout.Token;

        try
        {
            var connection =
                await _connection.GetConnectionAsync(token);

            var channelOptions =
                new CreateChannelOptions(
                    publisherConfirmationsEnabled: true,
                    publisherConfirmationTrackingEnabled: true);

            await using var channel =
                await connection.CreateChannelAsync(
                    channelOptions,
                    token);

            await RabbitMqTopology.DeclareAsync(
                channel,
                token);

            var properties = new BasicProperties
            {
                ContentType = "application/json",

                ContentEncoding = "utf-8",

                Persistent = true,

                MessageId = message.MessageId,

                CorrelationId = message.BulkRequestId,

                Type = message.CommandType.ToString(),

                AppId = "MDMS.Api",

                Timestamp = new AmqpTimestamp(
                    new DateTimeOffset(
                        message.CreatedAt)
                        .ToUnixTimeSeconds())
            };

            await channel.BasicPublishAsync(
                exchange:
                    CommandMessagingConstants.Exchange,

                routingKey:
                    CommandMessagingConstants.RoutingKey,

                mandatory: true,

                basicProperties: properties,

                body: body,

                cancellationToken: token);

            _logger.LogInformation(
                "RabbitMQ confirmed message {MessageId} " +
                "for command {CommandId}.",
                message.MessageId,
                message.CommandId);
        }
        catch (OperationCanceledException exception)
            when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException(
                "RabbitMQ publishing timed out.",
                exception);
        }
        catch (Exception exception)
            when (exception is not OperationCanceledException)
        {
            _logger.LogWarning(
                exception,
                "RabbitMQ publishing failed for " +
                "command {CommandId}.",
                message.CommandId);

            throw;
        }
    }
}
