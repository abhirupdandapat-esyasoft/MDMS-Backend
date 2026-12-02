
using MDMS.Api.Authorization;
using MDMS.Api.Common.Extensions;
using MDMS.Api.Data;
using MDMS.Api.Data.Seeding;
using MDMS.Api.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;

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

builder.Services.AddControllers();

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

var app = builder.Build();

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

app.UseAuthorization();

app.MapControllers();

app.Run();
