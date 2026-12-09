using RabbitMQ.Client;

namespace MDMS.Api.Common.Messaging;

public interface IRabbitMqConnection
{
    Task<IConnection> GetConnectionAsync(
        CancellationToken cancellationToken = default);
}
