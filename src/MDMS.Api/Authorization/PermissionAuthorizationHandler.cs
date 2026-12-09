using MDMS.Api.Services.Implementations;

using Microsoft.AspNetCore.Authorization;

namespace MDMS.Api.Authorization;

public sealed class PermissionAuthorizationHandler
    : AuthorizationHandler<PermissionRequirement>
{
    private readonly PermissionService _permissions;

    private readonly ILogger<
        PermissionAuthorizationHandler> _logger;

    public PermissionAuthorizationHandler(
        PermissionService permissions,
        ILogger<PermissionAuthorizationHandler> logger)
    {
        _permissions = permissions;
        _logger = logger;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        if (context.User.Identity?
            .IsAuthenticated != true)
        {
            return;
        }

        var roleClaim = context.User
            .FindFirst(AuthClaims.Role)?.Value;

        var role =
            PermissionCatalog.ParseRole(roleClaim);

        if (role is null)
        {
            return;
        }

        var ct = context.Resource is HttpContext http
            ? http.RequestAborted
            : CancellationToken.None;

        try
        {
            var allowed = await _permissions
                .IsAllowedAsync(
                    role.Value,
                    requirement.Permission,
                    ct);

            if (allowed)
            {
                context.Succeed(requirement);
            }
        }
        catch (OperationCanceledException)
            when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Permission validation failed for {Permission}",
                requirement.Permission);

            context.Fail();
        }
    }
}