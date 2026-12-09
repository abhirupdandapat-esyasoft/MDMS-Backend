
using MDMS.Api.Authorization;
using Microsoft.AspNetCore.Authorization;
using MDMS.Api.Common.Extensions;
using MDMS.Api.Common.Exports;
using MDMS.Api.Data;
using MDMS.Api.Data.Initialization;
using MDMS.Api.Data.Seeding;
using MDMS.Api.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using MDMS.Api.Hubs;
using MDMS.Api.Middleware;
using PdfSharp.Fonts;
using MDMS.Api.Services.Interfaces;
using MDMS.Api.Services.Implementations;
using MDMS.Api.BackgroundServices;
using MDMS.Api.Configuration;
using MDMS.Api.Common.Commands;
using MDMS.Api.Common.Health;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

var rabbitMqTestRequested = args.Contains(
    "--test-rabbitmq",
    StringComparer.OrdinalIgnoreCase);

if (rabbitMqTestRequested)
{
    if (args.Length != 1)
    {
        throw new InvalidOperationException(
            "Run --test-rabbitmq as a separate command.");
    }

    args = Array.Empty<string>();
}

var retentionRequested = args.Contains(
    "--retention-cleanup",
    StringComparer.OrdinalIgnoreCase);

if (retentionRequested)
{
    if (args.Length != 1)
    {
        throw new InvalidOperationException(
            "Specify only one execution mode.");
    }

    args = Array.Empty<string>();
}

var razorpayTestRequested = args.Contains(
    "--test-razorpay",
    StringComparer.OrdinalIgnoreCase);

if (razorpayTestRequested)
{
    if (args.Length != 1)
    {
        throw new InvalidOperationException(
            "Run --test-razorpay as a separate command.");
    }

    args = Array.Empty<string>();
}

string? billingMonth = null;

if (args.Contains(
    "--generate-bills",
    StringComparer.OrdinalIgnoreCase))
{
    if (args.Length != 2 ||
        !args[0].Equals(
            "--generate-bills",
            StringComparison.OrdinalIgnoreCase))
    {
        throw new InvalidOperationException(
            "Usage: --generate-bills YYYY-MM");
    }

    billingMonth = args[1];

    args = Array.Empty<string>();
}

var emailTestRequested = args.Contains(
    "--test-email",
    StringComparer.OrdinalIgnoreCase);

if (emailTestRequested)
{
    if (args.Length != 1)
    {
        throw new InvalidOperationException(
            "Run --test-email as a separate command.");
    }

    args = Array.Empty<string>();
}

var seedRequested = args.Contains(
    "--seed",
    StringComparer.OrdinalIgnoreCase);

var verifyRequested = args.Contains(
    "--verify-architecture",
    StringComparer.OrdinalIgnoreCase);

if (seedRequested && verifyRequested)
{
    throw new InvalidOperationException(
        "Specify only one execution mode.");
}

var applicationArgs = args
    .Where(x =>
        !x.Equals(
            "--seed",
            StringComparison.OrdinalIgnoreCase)
        &&
        !x.Equals(
            "--verify-architecture",
            StringComparison.OrdinalIgnoreCase))
    .ToArray();

var builder = WebApplication.CreateBuilder(
    applicationArgs);

GlobalFontSettings.UseWindowsFontsUnderWindows = true;
if (!OperatingSystem.IsWindows())
{
    GlobalFontSettings.FontResolver = new DejaVuFontResolver();
}

builder.Services.AddControllers();

builder.Services.AddSignalR(options =>
{
    options.EnableDetailedErrors = false;

    options.KeepAliveInterval =
        TimeSpan.FromSeconds(15);

    options.ClientTimeoutInterval =
        TimeSpan.FromSeconds(45);

    options.HandshakeTimeout =
        TimeSpan.FromSeconds(15);

    options.MaximumReceiveMessageSize =
        16 * 1024;
});

builder.Services.AddSingleton<CommandSubscriptionRegistry>();
builder.Services.AddScoped<CommandSubscriptionAuthorizer>();
builder.Services.AddHostedService<CommandStatusMonitor>();

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition(
        "Bearer",
        new OpenApiSecurityScheme
        {
            Name = "Authorization",

            Type = SecuritySchemeType.Http,

            Scheme = "bearer",

            BearerFormat = "JWT",

            In = ParameterLocation.Header,

            Description =
                "Enter the JWT access token."
        });

    options.AddSecurityRequirement(document =>
        new OpenApiSecurityRequirement
        {
            [
                new OpenApiSecuritySchemeReference(
                    "Bearer",
                    document)
            ] = []
        });
});

builder.Services.AddHealthChecks();

builder.Services
    .AddOptions<DatabaseInitializationOptions>()
    .Bind(builder.Configuration.GetSection(
        DatabaseInitializationOptions.SectionName))
    .Validate(
        options => options.StartupTimeoutSeconds is >= 10 and <= 600,
        "Database startup timeout must be between 10 and 600 seconds.")
    .ValidateOnStart();

var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "DefaultConnection is not configured.");
}

builder.Services.AddDbContext<ApplicationDbContext>(
    options =>
    {
        options.UseNpgsql(connectionString);
    });

builder.Services.AddScoped<DatabaseSeeder>();

builder.Services.AddApplicationServices();

builder.Services.AddSingleton<
    ITariffService,
    TariffService>();

builder.Services.AddScoped<
    IBillGenerationService,
    BillGenerationService>();

builder.Services
    .AddOptions<BillingAutomationOptions>()
    .Bind(
        builder.Configuration.GetSection(
            BillingAutomationOptions.SectionName))
    .Validate(
        x => x.PollIntervalSeconds >= 10
            && x.PollIntervalSeconds <= 3600,
        "Invalid billing poll interval.")
    .Validate(
        x => x.ReminderDaysBeforeDue >= 0
            && x.ReminderDaysBeforeDue <= 30,
        "Invalid payment reminder interval.")
    .Validate(
        x => x.RetryIntervalMinutes >= 1
            && x.RetryIntervalMinutes <= 1440,
        "Invalid billing retry interval.")
    .Validate(
        x => x.CatchUpMonths >= 1
            && x.CatchUpMonths <= 12,
        "Invalid billing catch-up interval.")
    .ValidateOnStart();

builder.Services.AddScoped<
    IBillingAutomationService,
    BillingAutomationService>();

builder.Services.AddHostedService<
    BillingBackgroundWorker>();

builder.Services
    .AddOptions<MeterSimulatorOptions>()
    .Bind(
        builder.Configuration.GetSection(
            MeterSimulatorOptions.SectionName))
    .Validate(
        x => x.IntervalSeconds >= 10 &&
             x.IntervalSeconds <= 30,
        "Meter simulation interval must be " +
        "between 10 and 30 seconds.")
    .Validate(
        x => x.MaxMetersPerTick >= 1 &&
             x.MaxMetersPerTick <= 1000,
        "Invalid maximum meters per simulation.")
    .Validate(
        x => x.SpikeProbability >= 0 &&
             x.SpikeProbability <= 1,
        "Invalid spike probability.")
    .Validate(
        x => x.GapProbability >= 0 &&
             x.GapProbability <= 1,
        "Invalid gap probability.")
    .Validate(
        x => x.ResidentialBaseKw > 0 &&
             x.ResidentialBaseKw <= 1000 &&
             x.CommercialBaseKw > 0 &&
             x.CommercialBaseKw <= 1000 &&
             x.IndustrialBaseKw > 0 &&
             x.IndustrialBaseKw <= 1000,
        "Invalid meter simulation power settings.")
    .ValidateOnStart();

builder.Services.AddScoped<
    IMeterReadingBroadcaster,
    MeterReadingBroadcaster>();

builder.Services.AddScoped<
    ILiveMonitoringService,
    LiveMonitoringService>();

builder.Services.AddScoped<
    IMeterSimulatorService,
    MeterSimulatorService>();

builder.Services.AddHostedService<
    MeterSimulatorBackgroundWorker>();

builder.Services.AddMdmsEmail(
    builder.Configuration);

builder.Services.AddMdmsSms(
    builder.Configuration);

builder.Services
    .AddOptions<NotificationDispatchOptions>()
    .Bind(
        builder.Configuration.GetSection(
            NotificationDispatchOptions.SectionName))
    .Validate(
        options =>
            options.IntervalSeconds is >= 5 and <= 300,
        "Notification interval must be 5-300 seconds.")
    .Validate(
        options =>
            options.BatchSize is >= 1 and <= 100,
        "Notification batch size must be 1-100.")
    .Validate(
        options =>
            options.LookbackHours is >= 1 and <= 168,
        "Notification lookback must be 1-168 hours.")
    .ValidateOnStart();

builder.Services.AddScoped<
    NotificationDispatchService>();

builder.Services.AddSingleton<AuditEventWriter>();

builder.Services.AddHostedService<
    NotificationDispatchWorker>();

builder.Services.AddMdmsRazorpay(
    builder.Configuration);

builder.Services.AddMdmsRabbitMq(
    builder.Configuration);

builder.Services
    .AddHealthChecks()
    .AddCheck(
        "self",
        () => HealthCheckResult.Healthy(),
        tags: new[] { "live" })
    .AddCheck<DatabaseHealthCheck>(
        "postgresql",
        failureStatus: HealthStatus.Unhealthy,
        tags: new[] { "ready" },
        timeout: TimeSpan.FromSeconds(5))
    .AddCheck<RabbitMqHealthCheck>(
        "rabbitmq",
        failureStatus: HealthStatus.Degraded,
        tags: new[] { "ready" },
        timeout: TimeSpan.FromSeconds(10));

builder.Services
    .AddOptions<CommandOutboxOptions>()
    .Bind(
        builder.Configuration.GetSection(
            CommandOutboxOptions.SectionName))
    .Validate(
        x => x.PollIntervalSeconds is >= 1 and <= 300,
        "Invalid outbox polling interval.")
    .Validate(
        x => x.BatchSize is >= 1 and <= 100,
        "Invalid outbox batch size.")
    .Validate(
        x => x.LeaseSeconds is >= 30 and <= 600,
        "Invalid outbox lease duration.")
    .Validate(
        x =>
            x.InitialRetrySeconds >= 1
            && x.MaximumRetrySeconds >= x.InitialRetrySeconds
            && x.MaximumRetrySeconds <= 3600,
        "Invalid outbox retry settings.")
    .ValidateOnStart();

builder.Services
    .AddOptions<CommandOutboxOptions>()
    .Validate(
        options =>
            options.LeaseSeconds >
            builder.Configuration.GetValue<int>(
                "RabbitMq:PublishTimeoutSeconds", 15) + 10,
        "Outbox lease must exceed publishing timeout.");

builder.Services.AddScoped<
    IBulkCommandService,
    BulkCommandService>();

builder.Services.AddScoped<
    IAdvancedCommandService,
    AdvancedCommandService>();

builder.Services.AddScoped<
    ICommandOutboxService,
    CommandOutboxService>();

builder.Services.AddHostedService<
    CommandOutboxBackgroundWorker>();

builder.Services.AddScoped<
    IRazorpayGateway,
    RazorpayGateway>();

builder.Services.AddScoped<
    IPaymentService,
    PaymentService>();

builder.Services.AddScoped<
    IPaymentHistoryService,
    PaymentHistoryService>();

builder.Services.AddScoped<PaymentSettlementService>();
    
builder.Services.AddPasswordRecovery();

builder.Services.AddMdmsAuthentication(
    builder.Configuration);

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? Array.Empty<string>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

builder.Services
    .AddOptions<AlertEngineOptions>()
    .Bind(
        builder.Configuration.GetSection(
            AlertEngineOptions.SectionName))
    .Validate(
        options =>
            options.EvaluationIntervalSeconds >= 5
            && options.EvaluationIntervalSeconds <= 3600,
        "Alert evaluation interval must be between " +
        "5 and 3600 seconds.")
    .Validate(
        options =>
            options.ConsumptionWindowHours >= 1
            && options.ConsumptionWindowHours <= 168,
        "Consumption window must be between " +
        "1 and 168 hours.")
    .Validate(
        options =>
            options.MinimumHistoryHours >= 1
            && options.MinimumHistoryHours <=
                options.ConsumptionWindowHours,
        "Minimum history must not exceed " +
        "the consumption window.")
    .Validate(
        options =>
            options.FrequencyWindowSeconds >= 1
            && options.FrequencyWindowSeconds <= 3600,
        "Invalid reading frequency window.")
    .Validate(
        options =>
            options.BatchSize >= 1
            && options.BatchSize <= 1000,
        "Invalid alert evaluation batch size.")
    .Validate(
        options =>
            options.CriticalConsumptionMultiplier > 1m,
        "Critical consumption multiplier must exceed 1.")
    .ValidateOnStart();

builder.Services.AddScoped<
    IAutomaticAlertService,
    AutomaticAlertService>();

builder.Services.AddHostedService<
    AutomaticAlertBackgroundWorker>();

builder.Services
    .AddOptions<RetentionOptions>()
    .Bind(
        builder.Configuration.GetSection(
            RetentionOptions.SectionName))
    .Validate(
        x => x.IntervalMinutes is >= 1 and <= 1440,
        "Invalid retention interval.")
    .Validate(
        x => x.BatchSize is >= 1 and <= 10000,
        "Invalid retention batch size.")
    .Validate(
        x => x.MaxBatchesPerRun is >= 1 and <= 100,
        "Invalid maximum retention batches.")
    .ValidateOnStart();

builder.Services.AddScoped<RetentionService>();

builder.Services.AddHostedService<
    RetentionBackgroundWorker>();

builder.Services.AddScoped<PermissionService>();

builder.Services.AddScoped<
    IAuthorizationHandler,
    PermissionAuthorizationHandler>();

builder.Services.AddAuthorization(options =>
{
    foreach (var permission in PermissionCatalog.All)
    {
        options.AddPolicy(
            RequirePermissionAttribute.Prefix
                + permission.Key,

            policy =>
            {
                policy.RequireAuthenticatedUser();

                policy.AddRequirements(
                    new PermissionRequirement(
                        permission.Key));
            });
    }
});

var app = builder.Build();

if (rabbitMqTestRequested)
{
    if (!app.Environment.IsDevelopment())
    {
        throw new InvalidOperationException(
            "RabbitMQ verification requires Development.");
    }

    var success =
        await RabbitMqVerifier.RunAsync(
            app.Services);

    Environment.ExitCode =
        success ? 0 : 1;

    await app.DisposeAsync();

    return;
}

if (retentionRequested)
{
    await using var scope =
        app.Services.CreateAsyncScope();

    var retentionService = scope.ServiceProvider
        .GetRequiredService<RetentionService>();

    var result = await retentionService.RunAsync();

    Console.WriteLine(
        System.Text.Json.JsonSerializer.Serialize(
            result,
            new System.Text.Json.JsonSerializerOptions
            {
                WriteIndented = true
            }));

    await app.DisposeAsync();

    return;
}

if (billingMonth is not null)
{
    if (!app.Environment.IsDevelopment())
    {
        throw new InvalidOperationException(
            "Manual bill generation command requires Development.");
    }

    Environment.ExitCode =
        await BillGenerationCommand.RunAsync(
            app.Services,
            billingMonth);

    return;
}

if (razorpayTestRequested)
{
    if (!app.Environment.IsDevelopment())
    {
        throw new InvalidOperationException(
            "Razorpay verification requires Development.");
    }

    await using var scope =
        app.Services.CreateAsyncScope();

    var success =
        await RazorpayVerifier.RunAsync(
            scope.ServiceProvider);

    Environment.ExitCode = success ? 0 : 1;

    return;
}

if (emailTestRequested)
{
    if (!app.Environment.IsDevelopment())
    {
        throw new InvalidOperationException(
            "Email verification requires Development.");
    }

    await using var scope =
        app.Services.CreateAsyncScope();

    var success = await EmailVerifier.RunAsync(
        scope.ServiceProvider);

    Environment.ExitCode = success ? 0 : 1;

    return;
}

if (seedRequested || verifyRequested)
{
    if (!app.Environment.IsDevelopment())
    {
        throw new InvalidOperationException(
            "This execution mode requires Development.");
    }

    await using var scope =
        app.Services.CreateAsyncScope();

    if (seedRequested)
    {
        var seeder = scope.ServiceProvider
            .GetRequiredService<DatabaseSeeder>();

        await seeder.SeedAsync();
    }
    else
    {
        await ArchitectureVerifier.RunAsync(
            scope.ServiceProvider);
    }

    return;
}

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRouting();

app.UseCors("FrontendPolicy");

app.UseRateLimiter();

app.UseAuthentication();

app.UseMiddleware<TemporaryPasswordMiddleware>();

app.UseAuthorization();

app.MapControllers();

app.MapHub<MeterHub>(
    "/hubs/meters",
    options =>
    {
        options.CloseOnAuthenticationExpiration = true;

        options.Transports =
            Microsoft.AspNetCore.Http.Connections
                .HttpTransportType.LongPolling;
    })
    .RequireAuthorization();

app.MapHub<BulkCommandHub>(
    "/hubs/commands",
    options =>
    {
        options.CloseOnAuthenticationExpiration = true;
        options.Transports =
            Microsoft.AspNetCore.Http.Connections.HttpTransportType.LongPolling;
    })
    .RequireAuthorization();

app.MapHealthChecks(
    "/health/live",
    new HealthCheckOptions
    {
        Predicate = registration => registration.Tags.Contains("live")
    })
    .AllowAnonymous();

app.MapHealthChecks(
    "/health/ready",
    new HealthCheckOptions
    {
        Predicate = registration => registration.Tags.Contains("ready"),
        ResultStatusCodes =
        {
            [HealthStatus.Healthy] = StatusCodes.Status200OK,
            [HealthStatus.Degraded] = StatusCodes.Status200OK,
            [HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable
        }
    })
    .AllowAnonymous();

await DatabaseInitializer.InitializeAsync(app.Services);

app.Run();



