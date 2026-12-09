using MDMS.Contracts.Commands;

using RabbitMQ.Client;

namespace MDMS.Api.Common.Messaging;

public static class RabbitMqTopology
{
    public static async Task DeclareAsync(
        IChannel channel,
        CancellationToken cancellationToken = default)
    {
        await channel.ExchangeDeclareAsync(
            exchange:
                CommandMessagingConstants.Exchange,

            type: ExchangeType.Direct,

            durable: true,

            autoDelete: false,

            cancellationToken: cancellationToken);

        await channel.ExchangeDeclareAsync(
            exchange:
                CommandMessagingConstants.DeadLetterExchange,

            type: ExchangeType.Direct,

            durable: true,

            autoDelete: false,

            cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(
            queue:
                CommandMessagingConstants.DeadLetterQueue,

            durable: true,

            exclusive: false,

            autoDelete: false,

            arguments: null,

            cancellationToken: cancellationToken);

        await channel.QueueBindAsync(
            queue:
                CommandMessagingConstants.DeadLetterQueue,

            exchange:
                CommandMessagingConstants.DeadLetterExchange,

            routingKey:
                CommandMessagingConstants.DeadLetterRoutingKey,

            cancellationToken: cancellationToken);

        var queueArguments =
            new Dictionary<string, object?>
            {
                ["x-dead-letter-exchange"] =
                    CommandMessagingConstants.DeadLetterExchange,

                ["x-dead-letter-routing-key"] =
                    CommandMessagingConstants.DeadLetterRoutingKey
            };

        await channel.QueueDeclareAsync(
            queue:
                CommandMessagingConstants.Queue,

            durable: true,

            exclusive: false,

            autoDelete: false,

            arguments: queueArguments,

            cancellationToken: cancellationToken);

        await channel.QueueBindAsync(
            queue:
                CommandMessagingConstants.Queue,

            exchange:
                CommandMessagingConstants.Exchange,

            routingKey:
                CommandMessagingConstants.RoutingKey,

            cancellationToken: cancellationToken);
    }
}
