using System.Text.Json;
using MDMS.Api.Authorization;
using MDMS.Api.Common.Exceptions;
using MDMS.Api.Data;
using MDMS.Api.DTOs.Meters;
using MDMS.Api.Enums;
using MDMS.Api.Models;
using MDMS.Api.Repositories.Interfaces;
using MDMS.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Services.Implementations;

public sealed class BulkMeterService : IBulkMeterService
{
    private readonly ApplicationDbContext _context;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ReadAccessScope _scope;

    public BulkMeterService(
        ApplicationDbContext context,
        IUnitOfWork unitOfWork,
        ReadAccessScope scope)
    {
        _context = context;
        _unitOfWork = unitOfWork;
        _scope = scope;
    }

    public async Task<BulkDeactivateResult> DeactivateAsync(
        BulkDeactivateRequest request,
        CancellationToken ct = default)
    {
        var actor = _scope.Actor;

        if (!actor.IsZoneAdmin &&
            !actor.IsEnterpriseAdmin)
        {
            throw new ForbiddenException(
                "Administrator access is required.");
        }

        if (request.MeterIds.Any(
            id => string.IsNullOrWhiteSpace(id)
                || id.Length > 64))
        {
            throw new RequestValidationException(
                "Invalid meter ID.");
        }

        var ids = request.MeterIds
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        if (ids.Length == 0 || ids.Length > 100)
        {
            throw new RequestValidationException(
                "Select between 1 and 100 meters.");
        }

        return await _unitOfWork
            .ExecuteInTransactionAsync(
                async token =>
                {
                    var targets = await _scope.Meters()
                        .Where(x => ids.Contains(x.Id))
                        .Select(x => new
                        {
                            x.Id,
                            x.ZoneId
                        })
                        .ToListAsync(token);

                    if (targets.Count != ids.Length)
                    {
                        throw new ForbiddenException(
                            "One or more meters are unavailable or outside your permitted scope.");
                    }

                    var zoneIds = targets
                        .Select(x => x.ZoneId)
                        .Distinct()
                        .OrderBy(
                            x => x,
                            StringComparer.Ordinal)
                        .ToArray();

                    foreach (var zoneId in zoneIds)
                    {
                        var zones = await _context.Zones
                            .FromSqlInterpolated(
                                $"""
                                SELECT * FROM zones
                                WHERE "Id" = {zoneId}
                                FOR UPDATE
                                """)
                            .AsTracking()
                            .ToListAsync(token);

                        var zone = zones.SingleOrDefault();

                        if (zone is null ||
                            (actor.IsZoneAdmin &&
                             !zone.IsActive))
                        {
                            throw new ForbiddenException(
                                "The zone is unavailable.");
                        }
                    }

                    var expectedRole =
                        actor.IsZoneAdmin
                            ? UserRole.ZoneAdmin
                            : UserRole.EnterpriseAdmin;

                    var active = await _context.Users
                        .AnyAsync(
                            x => x.Id == actor.UserId
                                && x.IsActive
                                && x.Role == expectedRole
                                && x.ZoneId == actor.ZoneId,
                            token);

                    if (!active)
                    {
                        throw new ForbiddenException(
                            "Your account is unavailable.");
                    }

                    var meters = await _scope.Meters()
                        .Where(x => ids.Contains(x.Id))
                        .AsTracking()
                        .ToListAsync(token);

                    if (meters.Count != ids.Length ||
                        meters.Any(
                            x => !zoneIds.Contains(x.ZoneId)))
                    {
                        throw new ConflictException(
                            "Meter records have changed. Refresh and try again.");
                    }

                    var now = DateTime.UtcNow;

                    int deactivated = 0;

                    foreach (var meter in meters)
                    {
                        if (!meter.IsActive)
                        {
                            continue;
                        }

                        meter.IsActive = false;
                        meter.DeactivatedAt = now;
                        meter.UpdatedAt = now;

                        _context.AuditLogs.Add(
                            new AuditLog
                            {
                                ActorId = actor.UserId,
                                ZoneId = meter.ZoneId,
                                Action = "BulkDeactivate",
                                ResourceType = "Meter",
                                ResourceId = meter.Id,

                                Description =
                                    $"Meter {meter.Id} deactivated through bulk operation.",

                                Result = "Success",

                                OldValues =
                                    JsonSerializer.Serialize(
                                        new
                                        {
                                            IsActive = true
                                        }),

                                NewValues =
                                    JsonSerializer.Serialize(
                                        new
                                        {
                                            IsActive = false,
                                            DeactivatedAt = now
                                        }),

                                CreatedAt = now
                            });

                        deactivated++;
                    }

                    return new BulkDeactivateResult(
                        ids.Length,
                        deactivated,
                        ids.Length - deactivated);
                },
                ct);
    }
}