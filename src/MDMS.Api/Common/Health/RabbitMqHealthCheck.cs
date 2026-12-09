using MDMS.Api.Common.Messaging;
using MDMS.Api.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace MDMS.Api.Common.Health;

public sealed class RabbitMqHealthCheck(
    IRabbitMqConnection connection,
    IOptions<RabbitMqOptions> options) : IHealthCheck
{
    private readonly RabbitMqOptions _options = options.Value;

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
            return HealthCheckResult.Healthy("RabbitMQ integration is disabled.");

        try
        {
            var rabbitConnection = await connection.GetConnectionAsync(cancellationToken);
            return rabbitConnection.IsOpen
                ? HealthCheckResult.Healthy("RabbitMQ connection is open.")
                : HealthCheckResult.Degraded("RabbitMQ connection is unavailable.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            return HealthCheckResult.Degraded("RabbitMQ health check failed.");
        }
    }
}
