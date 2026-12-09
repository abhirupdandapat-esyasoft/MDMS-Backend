using MDMS.Api.Authorization;
using MDMS.Api.Common.Commands;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace MDMS.Api.Hubs;

[Authorize(Policy = AuthPolicies.Administrator)]
public sealed class BulkCommandHub(
    CommandSubscriptionRegistry registry,
    CommandSubscriptionAuthorizer authorizer) : Hub
{
    public async Task SubscribeRequest(string requestId)
    {
        if (string.IsNullOrWhiteSpace(requestId) || requestId.Length > 64)
            throw new HubException("Invalid command request.");

        var user = Context.User;
        var userId = user?.FindFirst(AuthClaims.UserId)?.Value;
        var role = user?.FindFirst(AuthClaims.Role)?.Value;
        var zoneId = user?.FindFirst(AuthClaims.ZoneId)?.Value;
        var sessionId = user?.FindFirst(AuthClaims.SessionId)?.Value;
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(role) ||
            string.IsNullOrWhiteSpace(sessionId))
            throw new HubException("Authentication required.");

        var subscription = new CommandSubscription(
            Context.ConnectionId, requestId, userId, role, zoneId, sessionId);
        if (!await authorizer.CanViewAsync(subscription, Context.ConnectionAborted))
            throw new HubException("Command request is not accessible.");

        await RemoveCurrentSubscription();
        await Groups.AddToGroupAsync(Context.ConnectionId,
            CommandHubGroups.Request(requestId), Context.ConnectionAborted);
        registry.Add(subscription);
        await Clients.Caller.SendAsync("CommandSubscriptionReady", requestId,
            Context.ConnectionAborted);
    }

    public Task UnsubscribeRequest() => RemoveCurrentSubscription();

    private async Task RemoveCurrentSubscription()
    {
        var current = registry.Get(Context.ConnectionId);
        registry.Remove(Context.ConnectionId);
        if (current is not null)
            await Groups.RemoveFromGroupAsync(Context.ConnectionId,
                CommandHubGroups.Request(current.RequestId), Context.ConnectionAborted);
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        registry.Remove(Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }
}
