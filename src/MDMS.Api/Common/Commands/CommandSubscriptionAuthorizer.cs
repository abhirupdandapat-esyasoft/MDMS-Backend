using MDMS.Api.Data;
using MDMS.Api.Enums;
using MDMS.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Common.Commands;

public sealed class CommandSubscriptionAuthorizer(
    ApplicationDbContext db,
    ISessionService sessions)
{
    public async Task<bool> CanViewAsync(
        CommandSubscription subscription,
        CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(subscription.SessionId, out var sessionId))
            return false;

        var user = await db.Users.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == subscription.UserId, cancellationToken);

        if (user is null || !user.IsActive || user.MustChangePassword ||
            await sessions.GetStatusAsync(sessionId, user.Id, cancellationToken) is null)
            return false;

        var request = await db.BulkCommandRequests.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == subscription.RequestId, cancellationToken);
        if (request is null)
            return false;

        if (subscription.Role == "enterprise" && user.Role == UserRole.EnterpriseAdmin)
            return true;

        if (subscription.Role != "zone" || user.Role != UserRole.ZoneAdmin ||
            string.IsNullOrWhiteSpace(user.ZoneId) ||
            user.ZoneId != subscription.ZoneId || request.ZoneId != user.ZoneId)
            return false;

        var zoneActive = await db.Zones.AsNoTracking()
            .AnyAsync(x => x.Id == user.ZoneId && x.IsActive, cancellationToken);
        var permission = await db.RolePermissions.AsNoTracking()
            .Where(x => x.Role == UserRole.ZoneAdmin &&
                x.PermissionKey == "bulk-commands.view")
            .Select(x => (bool?)x.IsAllowed)
            .SingleOrDefaultAsync(cancellationToken);
        if (!zoneActive || permission == false)
            return false;

        return !await db.MeterCommands.AsNoTracking().AnyAsync(x =>
            x.BulkCommandRequestId == request.Id &&
            (x.ZoneId != user.ZoneId || x.Meter.ZoneId != user.ZoneId),
            cancellationToken);
    }
}
