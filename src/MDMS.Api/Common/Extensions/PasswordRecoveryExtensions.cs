using System.Threading.RateLimiting;

using MDMS.Api.BackgroundServices;
using MDMS.Api.Services.Interfaces;
using MDMS.Api.Services.Implementations;

using Microsoft.AspNetCore.RateLimiting;

namespace MDMS.Api.Common.Extensions;

public static class PasswordRecoveryExtensions
{
    public static IServiceCollection AddPasswordRecovery(
        this IServiceCollection services)
    {
        services.AddScoped<
            IPasswordResetService,
            PasswordResetService>();

        services.AddSingleton<PasswordResetQueue>();

        services.AddHostedService<PasswordResetWorker>();

        services.Configure<RateLimiterOptions>(options =>
        {
            options.AddPolicy(
                "password-forgot",
                context => RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString()
                        ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 5,
                        Window = TimeSpan.FromMinutes(10),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }));

            options.AddPolicy(
                "password-reset",
                context => RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString()
                        ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 20,
                        Window = TimeSpan.FromMinutes(10),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }));
        });

        return services;
    }
}