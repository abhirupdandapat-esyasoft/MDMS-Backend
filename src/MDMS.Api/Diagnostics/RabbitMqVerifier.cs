using MDMS.Api.Common.Messaging;
using MDMS.Api.Configuration;

using MDMS.Contracts.Commands;

using Microsoft.Extensions.Options;

using RabbitMQ.Client;

namespace MDMS.Api.Diagnostics;

public static class RabbitMqVerifier
{
    public static async Task<bool> RunAsync(
        IServiceProvider services)
    {
        var options = services
            .GetRequiredService<IOptions<RabbitMqOptions>>()
            .Value;

        if (!options.Enabled)
        {
            Console.WriteLine(
                "RabbitMQ is disabled.");

            return false;
        }

        using var timeout =
            new CancellationTokenSource(
                TimeSpan.FromSeconds(30));

        var token = timeout.Token;

        try
        {
            var connectionService =
                services.GetRequiredService<
                    IRabbitMqConnection>();

            var connection =
                await connectionService
                    .GetConnectionAsync(token);

            Console.WriteLine(
                "[OK] RabbitMQ connection established.");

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

            Console.WriteLine(
                "[OK] Command exchange and queue declared.");

            Console.WriteLine(
                "[OK] Dead-letter exchange and queue declared.");

            var diagnosticQueue =
                await channel.QueueDeclareAsync(
                    queue: string.Empty,

                    durable: false,

                    exclusive: true,

                    autoDelete: true,

                    arguments: null,

                    cancellationToken: token);

            var message =
                new MeterCommandMessage(
                    MessageId:
                        Guid.NewGuid().ToString(),

                    CommandId:
                        "diagnostic-command",

                    BulkRequestId:
                        "diagnostic-request",

                    MeterId:
                        "diagnostic-meter",

                    CommandType:
                        MeterCommandType.PingMeter,

                    CreatedAt:
                        DateTime.UtcNow);

            var body =
                CommandMessageSerializer
                    .SerializeToUtf8Bytes(message);

            var properties = new BasicProperties
            {
                ContentType = "application/json",

                ContentEncoding = "utf-8",

                Persistent = true,

                MessageId = message.MessageId,

                CorrelationId = message.BulkRequestId
            };

            await channel.BasicPublishAsync(
                exchange: string.Empty,

                routingKey: diagnosticQueue.QueueName,

                mandatory: true,

                basicProperties: properties,

                body: body,

                cancellationToken: token);

            Console.WriteLine(
                "[OK] Test message published and confirmed.");

            var received =
                await channel.BasicGetAsync(
                    queue: diagnosticQueue.QueueName,

                    autoAck: false,

                    cancellationToken: token);

            if (received is null)
            {
                Console.WriteLine(
                    "[FAILED] No message received.");

                return false;
            }

            var decoded =
                CommandMessageSerializer.Deserialize(
                    received.Body.Span);

            if (decoded != message)
            {
                await channel.BasicRejectAsync(
                    deliveryTag: received.DeliveryTag,

                    requeue: false,

                    cancellationToken: token);

                Console.WriteLine(
                    "[FAILED] Received message does not match.");

                return false;
            }

            await channel.BasicAckAsync(
                deliveryTag: received.DeliveryTag,

                multiple: false,

                cancellationToken: token);

            Console.WriteLine(
                "[OK] Test message received.");

            Console.WriteLine(
                "[OK] Message deserialization verified.");

            Console.WriteLine(
                "[OK] Message acknowledged.");

            Console.WriteLine();

            Console.WriteLine(
                "RabbitMQ verification completed successfully.");

            return true;
        }
        catch (Exception exception)
        {
            Console.WriteLine(
                $"[FAILED] {exception.GetType().Name}: " +
                exception.Message);

            return false;
        }
    }
}
