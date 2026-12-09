using System.Text.Json;

using MDMS.Api.Authorization;
using MDMS.Api.Common.Alerts;
using MDMS.Api.Common.Exceptions;
using MDMS.Api.Data;
using MDMS.Api.DTOs.Alerts;
using MDMS.Api.Enums;
using MDMS.Api.Models;
using MDMS.Api.Services.Interfaces;

using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Services.Implementations;

public sealed class AlertService : IAlertService
{
    private readonly ApplicationDbContext _context;

    private readonly ReadAccessScope _scope;

    private readonly ISmsService _smsService;

    private readonly ILogger<AlertService> _logger;

    public AlertService(
        ApplicationDbContext context,
        ReadAccessScope scope,
        ISmsService smsService,
        ILogger<AlertService> logger)
    {
        _context = context;
        _scope = scope;
        _smsService = smsService;
        _logger = logger;
    }

    private void EnsureAdministrator()
    {
        var actor = _scope.Actor;

        if (!actor.IsZoneAdmin
            && !actor.IsEnterpriseAdmin)
        {
            throw new ForbiddenException(
                "Administrator access is required.");
        }
    }

    public async Task<AlertLifecycleDetails>
        GetDetailsAsync(
            string id,
            CancellationToken ct = default)
    {
        EnsureAdministrator();

        var alert = await _scope.Alerts()
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == id,
                ct);

        if (alert is null)
        {
            throw new NotFoundException(
                "Alert not found.");
        }

        return new AlertLifecycleDetails(
            alert.Id,
            alert.Status.ToString(),
            alert.IsAutomaticallyGenerated,
            alert.RuleKey,
            alert.ObservedValue,
            alert.ThresholdValue,
            alert.CreatedAt,
            alert.LastDetectedAt,
            alert.AcknowledgedAt,
            alert.AcknowledgedById,
            alert.ResolvedAt,
            alert.ResolvedById,
            alert.ResolutionNote);
    }

    public async Task AcknowledgeAsync(
        string id,
        CancellationToken ct = default)
    {
        EnsureAdministrator();

        var actor = _scope.Actor;

        await using var transaction =
            await _context.Database
                .BeginTransactionAsync(ct);

        var alert = await _scope.Alerts()
            .AsNoTracking()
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

        if (alert.Status == AlertStatus.Acknowledged)
        {
            await transaction.CommitAsync(ct);
            return;
        }

        if (!AlertLifecyclePolicy.CanAcknowledge(
            alert.Status))
        {
            throw new AlertTransitionException(
                "Only open alerts can be acknowledged.");
        }

        var now = DateTime.UtcNow;

        var affected = await _scope.Alerts()
            .Where(x =>
                x.Id == id
                && x.Status == AlertStatus.Open)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        x => x.Status,
                        AlertStatus.Acknowledged)
                    .SetProperty(
                        x => x.AcknowledgedAt,
                        (DateTime?)now)
                    .SetProperty(
                        x => x.AcknowledgedById,
                        actor.UserId),
                ct);

        if (affected == 0)
        {
            var currentStatus = await _scope.Alerts()
                .Where(x => x.Id == id)
                .Select(x => (AlertStatus?)x.Status)
                .FirstOrDefaultAsync(ct);

            if (currentStatus == AlertStatus.Acknowledged)
            {
                await transaction.CommitAsync(ct);
                return;
            }

            throw new AlertTransitionException(
                "Alert status changed. Refresh and retry.");
        }

        _context.AuditLogs.Add(new AuditLog
        {
            ActorId = actor.UserId,

            ZoneId = alert.ZoneId,

            Action = "Acknowledge",

            ResourceType = "Alert",

            ResourceId = alert.Id,

            Description =
                $"Acknowledged alert '{alert.Title}'.",

            Result = "Success",

            OldValues = JsonSerializer.Serialize(new
            {
                Status = AlertStatus.Open.ToString()
            }),

            NewValues = JsonSerializer.Serialize(new
            {
                Status =
                    AlertStatus.Acknowledged.ToString(),

                AcknowledgedAt = now,

                AcknowledgedById = actor.UserId
            }),

            CreatedAt = now
        });

        await _context.SaveChangesAsync(ct);

        await transaction.CommitAsync(ct);

        _logger.LogInformation(
            "Alert {AlertId} acknowledged by {ActorId}.",
            id,
            actor.UserId);
    }

    public async Task ResolveAsync(
        string id,
        string note,
        CancellationToken ct = default)
    {
        EnsureAdministrator();

        if (!AlertLifecyclePolicy
            .IsValidResolutionNote(note))
        {
            throw new RequestValidationException(
                "A resolution note of 1 to 2000 " +
                "characters is required.");
        }

        note = note.Trim();

        var actor = _scope.Actor;

        await using var transaction =
            await _context.Database
                .BeginTransactionAsync(ct);

        var alert = await _scope.Alerts()
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new
            {
                x.Id,
                x.ZoneId,
                x.Title,
                x.Status,
                x.ResolutionNote
            })
            .FirstOrDefaultAsync(ct);

        if (alert is null)
        {
            throw new NotFoundException(
                "Alert not found.");
        }

        if (alert.Status == AlertStatus.Resolved)
        {
            if (alert.ResolutionNote != note)
            {
                throw new AlertTransitionException(
                    "The alert has already been resolved.");
            }

            await transaction.CommitAsync(ct);
            return;
        }

        if (!AlertLifecyclePolicy.CanResolve(
            alert.Status))
        {
            throw new AlertTransitionException(
                "Acknowledge the alert before resolving it.");
        }

        var now = DateTime.UtcNow;

        var affected = await _scope.Alerts()
            .Where(x =>
                x.Id == id
                && x.Status == AlertStatus.Acknowledged)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        x => x.Status,
                        AlertStatus.Resolved)
                    .SetProperty(
                        x => x.ResolvedAt,
                        (DateTime?)now)
                    .SetProperty(
                        x => x.ResolvedById,
                        actor.UserId)
                    .SetProperty(
                        x => x.ResolutionNote,
                        note),
                ct);

        if (affected == 0)
        {
            throw new AlertTransitionException(
                "Alert status changed. Refresh and retry.");
        }

        var notification = new Notification
        {
            UserId = actor.UserId,

            Title = "Alert resolved",

            Message =
                $"The alert '{alert.Title}' " +
                "has been resolved successfully.",

            Type = NotificationType.Alert,

            ReferenceId = alert.Id,

            AlertId = alert.Id,

            IsRead = false,

            CreatedAt = now
        };

        _context.Notifications.Add(notification);

        _context.AuditLogs.Add(new AuditLog
        {
            ActorId = actor.UserId,

            ZoneId = alert.ZoneId,

            Action = "Resolve",

            ResourceType = "Alert",

            ResourceId = alert.Id,

            Description =
                $"Resolved alert '{alert.Title}'.",

            Result = "Success",

            OldValues = JsonSerializer.Serialize(new
            {
                Status =
                    AlertStatus.Acknowledged.ToString()
            }),

            NewValues = JsonSerializer.Serialize(new
            {
                Status = AlertStatus.Resolved.ToString(),

                ResolvedAt = now,

                ResolvedById = actor.UserId,

                ResolutionNote = note
            }),

            CreatedAt = now
        });

        await _context.SaveChangesAsync(ct);

        await transaction.CommitAsync(ct);

        try
        {
            await _smsService.SendAsync(
                notification.UserId,
                notification.Id,
                CancellationToken.None);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                "SMS notification {NotificationId} " +
                "failed: {ErrorType}",
                notification.Id,
                ex.GetType().Name);
        }

        _logger.LogInformation(
            "Alert {AlertId} resolved by {ActorId}.",
            id,
            actor.UserId);
    }
}