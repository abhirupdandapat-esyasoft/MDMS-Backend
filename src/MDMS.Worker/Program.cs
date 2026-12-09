using MDMS.Api.Configuration;
using MDMS.Api.Data;
using MDMS.Api.Services.Implementations;

using MDMS.Worker.Configuration;
using MDMS.Worker.Consumers;
using MDMS.Worker.Services;

using Microsoft.EntityFrameworkCore;

var builder = Host.CreateApplicationBuilder(args);

var connectionString =
    builder.Configuration.GetConnectionString(
        "DefaultConnection");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "PostgreSQL connection string is missing.");
}

builder.Services.AddDbContext<ApplicationDbContext>(
    options =>
    {
        options.UseNpgsql(connectionString);
    });

builder.Services
    .AddOptions<RabbitMqOptions>()
    .Bind(
        builder.Configuration.GetSection(
            RabbitMqOptions.SectionName))
    .Validate(
        x =>
            !x.Enabled

            || (
                !string.IsNullOrWhiteSpace(x.HostName)

                && !string.IsNullOrWhiteSpace(x.UserName)

                && !string.IsNullOrWhiteSpace(x.Password)

                && !string.IsNullOrWhiteSpace(x.VirtualHost)
            ),
        "RabbitMQ connection settings are required.")
    .Validate(
        x => x.Port is >= 1 and <= 65535,
        "Invalid RabbitMQ port.")
    .Validate(
        x => x.PrefetchCount is >= 1 and <= 100,
        "Invalid RabbitMQ prefetch count.")
    .Validate(
        x => x.ConnectionTimeoutSeconds is >= 1 and <= 120,
        "Invalid RabbitMQ connection timeout.")
    .Validate(
        x => x.RequestedHeartbeatSeconds is >= 5 and <= 120,
        "Invalid RabbitMQ heartbeat.")
    .ValidateOnStart();

builder.Services
    .AddOptions<WorkerOptions>()
    .Bind(
        builder.Configuration.GetSection(
            WorkerOptions.SectionName))
    .Validate(
        x => x.ReconnectDelaySeconds is >= 1 and <= 300,
        "Invalid reconnect delay.")
    .Validate(
        x => x.PingFreshnessMinutes is >= 1 and <= 1440,
        "Invalid ping freshness window.")
    .Validate(
        x => x.ShutdownTimeoutSeconds is >= 5 and <= 120,
        "Invalid shutdown timeout.")
    .Validate(
        x => x.MaxAttempts is >= 1 and <= 10,
        "Invalid maximum command attempts.")
    .Validate(
        x => x.RetryDelaySeconds is >= 1 and <= 60,
        "Invalid command retry delay.")
    .Validate(
        x => x.ExecutionTimeoutSeconds is >= 1 and <= 120,
        "Invalid command execution timeout.")
    .Validate(
        x => x.ProcessingLeaseSeconds >=
             x.ExecutionTimeoutSeconds + 15
             && x.ProcessingLeaseSeconds <= 600,
        "Processing lease must exceed execution timeout.")
    .ValidateOnStart();

builder.Services.Configure<HostOptions>(
    options =>
    {
        options.ShutdownTimeout =
            TimeSpan.FromSeconds(
                builder.Configuration.GetValue<int>(
                    "CommandWorker:ShutdownTimeoutSeconds",
                    30));
    });

builder.Services.AddScoped<
    IMeterCommandExecutor,
    MeterCommandExecutor>();

builder.Services.AddScoped<
    ICommandProcessor,
    CommandProcessor>();

builder.Services.AddScoped<PermissionService>();

builder.Services.AddHostedService<
    MeterCommandConsumer>();

var host = builder.Build();

await host.RunAsync();
