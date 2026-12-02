using MDMS.Api.Authorization;
using MDMS.Api.Common.Exceptions;
using MDMS.Api.Services.Interfaces;

namespace MDMS.Api.Services.Implementations;

public sealed class CurrentUserService
    : ICurrentUserService
{
    private readonly IHttpContextAccessor _accessor;

    public CurrentUserService(
        IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    public CurrentUser GetRequired()
    {
        var principal = _accessor
            .HttpContext?
            .User;

        if (principal?.Identity?.IsAuthenticated != true)
        {
            throw new AuthenticationFailedException(
                "Authentication is required.");
        }

        var userId = principal
            .FindFirst(AuthClaims.UserId)?
            .Value;

        var role = principal
            .FindFirst(AuthClaims.Role)?
            .Value;

        var zoneId = principal
            .FindFirst(AuthClaims.ZoneId)?
            .Value;

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new AuthenticationFailedException(
                "Invalid user identity.");
        }

        if (role is not (
            AuthClaims.EndUser
            or AuthClaims.ZoneAdmin
            or AuthClaims.EnterpriseAdmin))
        {
            throw new ForbiddenException(
                "Unsupported user role.");
        }

        if (role != AuthClaims.EnterpriseAdmin
            && string.IsNullOrWhiteSpace(zoneId))
        {
            throw new ForbiddenException(
                "No zone is assigned to this account.");
        }

        return new CurrentUser(
            userId,
            role,
            zoneId);
    }
}