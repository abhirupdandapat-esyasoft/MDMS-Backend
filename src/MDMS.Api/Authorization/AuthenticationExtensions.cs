
using System.Globalization;
using System.Threading.RateLimiting;
using MDMS.Api.Enums;
using MDMS.Api.Models;
using MDMS.Api.Repositories.Interfaces;
using MDMS.Api.Services.Implementations;
using MDMS.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace MDMS.Api.Authorization;

public static class AuthenticationExtensions
{
    public static IServiceCollection AddMdmsAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var jwt = JwtOptions.Load(configuration);

        services.AddSingleton(jwt);
        services.AddHttpContextAccessor();

services.AddScoped<
    ICurrentUserService,
    CurrentUserService>();

services.AddScoped<ReadAccessScope>();

        services.AddScoped<
            IPasswordHasher<User>,
            PasswordHasher<User>>();

        services.AddScoped<
            IJwtTokenService,
            JwtTokenService>();

        services.AddScoped<
            IAuthService,
            AuthService>();

        services.AddScoped<
            ISessionService,
            SessionService>();

        services.AddAuthentication(
                JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;

                options.IncludeErrorDetails = false;

                options.TokenValidationParameters =
                    new TokenValidationParameters
                    {
                        ValidateIssuer = true,

                        ValidIssuer = jwt.Issuer,

                        ValidateAudience = true,

                        ValidAudience = jwt.Audience,

                        ValidateLifetime = true,

                        RequireExpirationTime = true,

                        RequireSignedTokens = true,

                        ValidateIssuerSigningKey = true,

                        IssuerSigningKey =
                            new SymmetricSecurityKey(
                                jwt.SigningKey),

                        ValidAlgorithms = new[]
                        {
                            SecurityAlgorithms.HmacSha256
                        },

                        ClockSkew = TimeSpan.Zero,

                        NameClaimType = AuthClaims.Name,

                        RoleClaimType = AuthClaims.Role
                    };

                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var accessToken =
                            context.Request.Query["access_token"];

                        var path = context.HttpContext.Request.Path;

                        if (!string.IsNullOrEmpty(accessToken) &&
                            (path.StartsWithSegments("/hubs/meters") ||
                             path.StartsWithSegments("/hubs/commands")))
                        {
                            context.Token = accessToken.ToString();
                        }

                        return Task.CompletedTask;
                    },
                    OnTokenValidated = async context =>
                    {
                        var userId = context.Principal?
                            .FindFirst(AuthClaims.UserId)?
                            .Value;

                        var role = context.Principal?
                            .FindFirst(AuthClaims.Role)?
                            .Value;

                        var zoneId = context.Principal?
                            .FindFirst(AuthClaims.ZoneId)?
                            .Value;

                        

                        if (string.IsNullOrWhiteSpace(userId))
                        {
                            context.Fail("Invalid identity.");

                            return;
                        }

                        var unitOfWork =
                            context.HttpContext.RequestServices
                                .GetRequiredService<IUnitOfWork>();

                        var user = await unitOfWork.Users
                            .Query()
                            .Where(x => x.Id == userId)
                            .Select(x => new
                            {
                                x.IsActive,
                                x.Role,
                                x.ZoneId,
                                x.PasswordHash,
                                x.MustChangePassword
                            })
                            .SingleOrDefaultAsync(
                                context.HttpContext
                                    .RequestAborted);

                        if (user is null || !user.IsActive)
                        {
                            context.Fail(
                                "Account is no longer active.");

                            return;
                        }

                        

                        var passwordVersion = context.Principal?
                            .FindFirst(PasswordVersion.ClaimType)?.Value;

                        var currentPasswordVersion =
                            PasswordVersion.Create(user.PasswordHash);

                        if (!string.Equals(
                            passwordVersion,
                            currentPasswordVersion,
                            StringComparison.Ordinal))
                        {
                            context.Fail(
                                    "Session is no longer valid. Please sign in again.");

                            return;
                        }

                        if (user.Role != UserRole.EnterpriseAdmin
                                && string.IsNullOrWhiteSpace(user.ZoneId))
                        {
                            context.Fail(
                                    "No zone is assigned to this account.");

                            return;
                        }

                        if (user.Role != UserRole.EnterpriseAdmin)
                        {
                            var zoneActive = await unitOfWork
                            .GetRepository<Zone>()
                            .Query()
                            .AnyAsync(
                                x => x.Id == user.ZoneId
                                && x.IsActive,
                                context.HttpContext.RequestAborted);

                        if (!zoneActive)
                        {
                            context.Fail(
                                "Your assigned zone is inactive.");

                            return;
                        }
                        }

                        if (role != AuthClaims.RoleName(user.Role)
                            || zoneId != user.ZoneId)
                        {
                            context.Fail(
                                "Account permissions have changed.");

                            return;
                        }
                        context.HttpContext.Items["MustChangePassword"] =
                            user.MustChangePassword;

                        var sessionClaim = context.Principal?
                                        .FindFirst(AuthClaims.SessionId)?
                                        .Value;

                        if (!Guid.TryParse(
                                        sessionClaim,
                                        out var sessionId))
                        {
                            context.Fail("Invalid session.");

                            return;
                        }

                        var sessionService =
                            context.HttpContext.RequestServices
                            .GetRequiredService<ISessionService>();

                        var sessionStatus =
                            await sessionService.GetStatusAsync(
                            sessionId,
                            userId,
                            context.HttpContext.RequestAborted);

                        if (sessionStatus is null)
                        {
                            context.Fail(
                                "Your session has expired or been revoked.");

                            return;
                        }
                    }

                };
            });

services.AddAuthorization(options =>
{
    options.AddPolicy(
        AuthPolicies.CustomerOnly,
        policy =>
        {
            policy.RequireAuthenticatedUser();

            policy.RequireRole(
                AuthClaims.EndUser);
        });

    options.AddPolicy(
        AuthPolicies.ZoneAdminOnly,
        policy =>
        {
            policy.RequireAuthenticatedUser();

            policy.RequireRole(
                AuthClaims.ZoneAdmin);

            policy.RequireClaim(
                AuthClaims.ZoneId);
        });

    options.AddPolicy(
        AuthPolicies.EnterpriseOnly,
        policy =>
        {
            policy.RequireAuthenticatedUser();

            policy.RequireRole(
                AuthClaims.EnterpriseAdmin);
        });

    options.AddPolicy(
        AuthPolicies.Administrator,
        policy =>
        {
            policy.RequireAuthenticatedUser();

            policy.RequireRole(
                AuthClaims.ZoneAdmin,
                AuthClaims.EnterpriseAdmin);
        });
});
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode =
                StatusCodes.Status429TooManyRequests;

            options.AddPolicy("login", context =>
            {
                var ip = context.Connection
                    .RemoteIpAddress?
                    .ToString() ?? "unknown";

                return RateLimitPartition
                    .GetFixedWindowLimiter(
                        partitionKey: ip,
                        factory: _ =>
                            new FixedWindowRateLimiterOptions
                            {
                                PermitLimit = 10,

                                Window =
                                    TimeSpan.FromMinutes(1),

                                QueueLimit = 0,

                                AutoReplenishment = true
                            });
            });

            options.OnRejected = async (context, ct) =>
            {
                if (context.Lease.TryGetMetadata(
                    MetadataName.RetryAfter,
                    out var retryAfter))
                {
                    context.HttpContext.Response
                        .Headers["Retry-After"] =
                            Math.Ceiling(
                                retryAfter.TotalSeconds)
                            .ToString(
                                CultureInfo.InvariantCulture);
                }

                await context.HttpContext.Response
                    .WriteAsJsonAsync(
                        new ProblemDetails
                        {
                            Status = 429,

                            Title = "Too many requests",

                            Detail =
                                "Too many login attempts. "
                                + "Please try again later."
                        },
                        cancellationToken: ct);
            };

            options.AddFixedWindowLimiter(
                "receipt-verification",
                limiter =>
                {
                    limiter.PermitLimit = 60;

                    limiter.Window = TimeSpan.FromMinutes(1);

                    limiter.QueueLimit = 0;
                });
        });

        return services;
    }
}
