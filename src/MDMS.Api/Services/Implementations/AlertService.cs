using MDMS.Api.Authorization;
using MDMS.Api.Common.Exceptions;
using MDMS.Api.Data;
using MDMS.Api.Enums;
using MDMS.Api.Models;
using MDMS.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Services.Implementations;

public sealed class AlertService
    : IAlertService
{
    private readonly ApplicationDbContext _context;
    private readonly ReadAccessScope _scope;

    public AlertService(
        ApplicationDbContext context,
        ReadAccessScope scope)
    {
        _context = context;
        _scope = scope;
    }

    public async Task ResolveAsync(
        string id,
        CancellationToken ct = default)
    {
        var actor = _scope.Actor;

        if (!actor.IsZoneAdmin
            && !actor.IsEnterpriseAdmin)
        {
            throw new ForbiddenException(
                "Administrator access is required.");
        }

        await using var transaction =
            await _context.Database
                .BeginTransactionAsync(ct);

        var alert = await _scope.Alerts()
            .Where(x => x.Id == id)
            .Select(x => new
            {
                x.Id,
                x.ZoneId,
                x.Title,
                x.Status
            })
            .FirstOrDefaultAsync(ct);

        if (alert is null)
        {
            throw new NotFoundException(
                "Alert not found.");
        }

        var now = DateTime.UtcNow;

        var affected = await _scope.Alerts()
            .Where(x =>
                x.Id == id
                && x.Status != AlertStatus.Resolved)

            .ExecuteUpdateAsync(
                setters => setters

                    .SetProperty(
                        x => x.Status,
                        AlertStatus.Resolved)

                    .SetProperty(
                        x => x.ResolvedAt,
                        (DateTime?)now),

                ct);

        if (affected == 0)
        {
            await transaction.CommitAsync(ct);
            return;
        }

        _context.Notifications.Add(
            new Notification
            {
                UserId = actor.UserId,

                Title = "Alert resolved",

                Message =
                    $"The alert '{alert.Title}' "
                    + "has been resolved successfully.",

                Type = NotificationType.Alert,

                ReferenceId = alert.Id,

                AlertId = alert.Id,

                IsRead = false,

                CreatedAt = now
            });

        _context.AuditLogs.Add(
            new AuditLog
            {
                ActorId = actor.UserId,

                ZoneId = alert.ZoneId,

                Action = "Resolve",

                ResourceType = "Alert",

                ResourceId = alert.Id,

                Description =
                    $"Resolved alert '{alert.Title}'.",

                Result = "Success",

                CreatedAt = now
            });

        await _context.SaveChangesAsync(ct);

        await transaction.CommitAsync(ct);
    }
}