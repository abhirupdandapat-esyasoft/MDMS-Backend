using MDMS.Api.Authorization;
using MDMS.Api.Services.Interfaces;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace MDMS.Api.Hubs;

[Authorize]
public sealed class MeterHub : Hub
{
    private readonly ISessionService _sessionService;

    public MeterHub(
        ISessionService sessionService)
    {
        _sessionService = sessionService;
    }

    public override async Task OnConnectedAsync()
    {
        var principal = Context.User;

        var userId = principal?
            .FindFirst(AuthClaims.UserId)?
            .Value;

        var role = principal?
            .FindFirst(AuthClaims.Role)?
            .Value;

        var zoneId = principal?
            .FindFirst(AuthClaims.ZoneId)?
            .Value;

        var sessionClaim = principal?
            .FindFirst(AuthClaims.SessionId)?
            .Value;

        if (principal?.Identity?.IsAuthenticated != true ||
            string.IsNullOrWhiteSpace(userId) ||
            !Guid.TryParse(sessionClaim, out var sessionId))
        {
            Context.Abort();

            return;
        }

        var httpContext = Context.GetHttpContext();

        if (httpContext?.Items["MustChangePassword"]
            is true)
        {
            Context.Abort();

            return;
        }

        var sessionStatus =
            await _sessionService.GetStatusAsync(
                sessionId,
                userId,
                Context.ConnectionAborted);

        if (sessionStatus is null)
        {
            Context.Abort();

            return;
        }

        string groupName;

        switch (role)
        {
            case AuthClaims.EnterpriseAdmin:

                groupName = MeterHubGroups.Enterprise;

                break;

            case AuthClaims.ZoneAdmin
                when !string.IsNullOrWhiteSpace(zoneId):

                groupName =
                    MeterHubGroups.Zone(zoneId);

                break;

            case AuthClaims.EndUser
                when !string.IsNullOrWhiteSpace(zoneId):

                groupName =
                    MeterHubGroups.Customer(
                        zoneId,
                        userId);

                break;

            default:

                Context.Abort();

                return;
        }

        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            groupName,
            Context.ConnectionAborted);

        await base.OnConnectedAsync();
    }

    public override Task OnDisconnectedAsync(
        Exception? exception)
    {
        return base.OnDisconnectedAsync(exception);
    }
}