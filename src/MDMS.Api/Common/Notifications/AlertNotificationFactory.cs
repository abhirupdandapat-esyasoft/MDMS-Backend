using MDMS.Api.Data;
using MDMS.Api.Enums;
using MDMS.Api.Models;

using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Common.Notifications;

public static class AlertNotificationFactory
{
    public static async Task AddForNewAlertAsync(
        ApplicationDbContext context,
        Alert alert,
        CancellationToken ct = default)
    {
        var recipientIds = new HashSet<string>();

        if (!string.IsNullOrWhiteSpace(
            alert.MeterId))
        {
            var ownerId = await context.Meters
                .AsNoTracking()
                .Where(x =>
                    x.Id == alert.MeterId
                    && x.ZoneId == alert.ZoneId)
                .Select(x => x.OwnerId)
                .FirstOrDefaultAsync(ct);

            if (!string.IsNullOrWhiteSpace(ownerId))
            {
                var ownerEligible =
                    await context.Users.AnyAsync(
                        x =>
                            x.Id == ownerId
                            && x.IsActive
                            && x.Role == UserRole.EndUser
                            && x.ZoneId == alert.ZoneId,
                        ct);

                if (ownerEligible)
                {
                    recipientIds.Add(ownerId);
                }
            }
        }

        if (alert.Severity == AlertSeverity.Critical)
        {
            var zoneAdmins = await context.Users
                .AsNoTracking()
                .Where(x =>
                    x.Role == UserRole.ZoneAdmin
                    && x.ZoneId == alert.ZoneId
                    && x.IsActive)
                .Select(x => x.Id)
                .ToListAsync(ct);

            foreach (var adminId in zoneAdmins)
            {
                recipientIds.Add(adminId);
            }
        }

        foreach (var recipientId in recipientIds)
        {
            var existsLocally =
                context.Notifications.Local.Any(
                    x =>
                        x.UserId == recipientId
                        && x.AlertId == alert.Id
                        && x.Type == NotificationType.Alert);

            if (existsLocally)
            {
                continue;
            }

            var existsInDatabase =
                await context.Notifications.AnyAsync(
                    x =>
                        x.UserId == recipientId
                        && x.AlertId == alert.Id
                        && x.Type == NotificationType.Alert,
                    ct);

            if (existsInDatabase)
            {
                continue;
            }

            context.Notifications.Add(
                new Notification
                {
                    UserId = recipientId,

                    Title = alert.Title,

                    Message = alert.Message,

                    Type = NotificationType.Alert,

                    ReferenceId = alert.Id,

                    AlertId = alert.Id,

                    IsRead = false,

                    CreatedAt = DateTime.UtcNow
                });
        }
    }
}