using MDMS.Api.Common.Messaging;
using MDMS.Api.Configuration;
using MDMS.Api.Services.Interfaces;
using MDMS.Api.Services.Implementations;

namespace MDMS.Api.Common.Extensions;

public static class RabbitMqServiceCollectionExtensions
{
    public static IServiceCollection AddMdmsRabbitMq(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddOptions<RabbitMqOptions>()
            .Bind(
                configuration.GetSection(
                    RabbitMqOptions.SectionName))
            .Validate(
                options =>
                    !options.Enabled
                    || (
                        !string.IsNullOrWhiteSpace(
                            options.HostName)

                        && !string.IsNullOrWhiteSpace(
                            options.UserName)

                        && !string.IsNullOrWhiteSpace(
                            options.Password)

                        && !string.IsNullOrWhiteSpace(
                            options.VirtualHost)
                    ),

                "RabbitMQ connection settings are required.")
            .Validate(
                options =>
                    options.Port is >= 1 and <= 65535,

                "Invalid RabbitMQ port.")
            .Validate(
                options =>
                    options.ConnectionTimeoutSeconds
                        is >= 1 and <= 120,

                "Invalid RabbitMQ connection timeout.")
            .Validate(
                options =>
                    options.PublishTimeoutSeconds
                        is >= 1 and <= 120,

                "Invalid RabbitMQ publishing timeout.")
            .Validate(
                options =>
                    options.NetworkRecoveryIntervalSeconds
                        is >= 1 and <= 60,

                "Invalid RabbitMQ recovery interval.")
            .Validate(
                options =>
                    options.RequestedHeartbeatSeconds
                        is >= 5 and <= 120,

                "Invalid RabbitMQ heartbeat interval.")
            .Validate(
                options =>
                    options.PrefetchCount
                        is >= 1 and <= 100,

                "Invalid RabbitMQ prefetch count.")
            .ValidateOnStart();

        services.AddSingleton<
            IRabbitMqConnection,
            RabbitMqConnection>();

        services.AddSingleton<
            IMeterCommandPublisher,
            RabbitMqMeterCommandPublisher>();

        return services;
    }
}
