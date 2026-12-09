using MDMS.Api.Configuration;

using Microsoft.Extensions.Options;

using RabbitMQ.Client;

namespace MDMS.Api.Common.Messaging;

public sealed class RabbitMqConnection
    : IRabbitMqConnection, IAsyncDisposable
{
    private readonly RabbitMqOptions _options;

    private readonly ILogger<RabbitMqConnection> _logger;

    private readonly SemaphoreSlim _connectionLock =
        new(1, 1);

    private IConnection? _connection;

    private bool _disposed;

    public RabbitMqConnection(
        IOptions<RabbitMqOptions> options,
        ILogger<RabbitMqConnection> logger)
    {
        _options = options.Value;

        _logger = logger;
    }

    public async Task<IConnection> GetConnectionAsync(
        CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            throw new InvalidOperationException(
                "RabbitMQ integration is disabled.");
        }

        await _connectionLock.WaitAsync(
            cancellationToken);

        try
        {
            ObjectDisposedException.ThrowIf(
                _disposed,
                this);

            if (_connection is not null)
            {
                if (_connection.IsOpen)
                {
                    return _connection;
                }

                throw new InvalidOperationException(
                    "RabbitMQ connection is temporarily unavailable.");
            }

            var factory = new ConnectionFactory
            {
                HostName = _options.HostName,

                Port = _options.Port,

                UserName = _options.UserName,

                Password = _options.Password,

                VirtualHost = _options.VirtualHost,

                ClientProvidedName =
                    _options.ClientProvidedName,

                AutomaticRecoveryEnabled = true,

                TopologyRecoveryEnabled = true,

                RequestedConnectionTimeout =
                    TimeSpan.FromSeconds(
                        _options.ConnectionTimeoutSeconds),

                NetworkRecoveryInterval =
                    TimeSpan.FromSeconds(
                        _options.NetworkRecoveryIntervalSeconds),

                RequestedHeartbeat =
                    TimeSpan.FromSeconds(
                        _options.RequestedHeartbeatSeconds)
            };

            _logger.LogInformation(
                "Connecting to RabbitMQ at {Host}:{Port}",
                _options.HostName,
                _options.Port);

            _connection =
                await factory.CreateConnectionAsync(
                    cancellationToken);

            _logger.LogInformation(
                "RabbitMQ connection established.");

            return _connection;
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _connectionLock.WaitAsync();

        try
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            if (_connection is not null)
            {
                await _connection.DisposeAsync();

                _connection = null;
            }
        }
        finally
        {
            _connectionLock.Release();
        }
    }
}
