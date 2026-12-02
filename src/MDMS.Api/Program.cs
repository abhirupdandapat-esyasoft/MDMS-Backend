
using MDMS.Api.Common.Extensions;
using MDMS.Api.Data;
using MDMS.Api.Data.Seeding;
using MDMS.Api.Diagnostics;
using Microsoft.EntityFrameworkCore;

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

builder.Services.AddSwaggerGen();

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

app.MapControllers();

app.Run();
