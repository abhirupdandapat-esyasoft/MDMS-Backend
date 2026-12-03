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

public sealed class MeterManagementService
    : IMeterManagementService
{
    private readonly ApplicationDbContext _context;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUser;

    public MeterManagementService(
        ApplicationDbContext context,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser)
    {
        _context = context;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<MeterWriteResult> CreateAsync(
        CreateMeterRequest request,
        CancellationToken ct = default)
    {
        var actor = RequireAdministrator();

        if (!actor.IsZoneAdmin
            || string.IsNullOrWhiteSpace(actor.ZoneId))
        {
            throw new ForbiddenException(
                "Only zone administrators can add meters.");
        }

        var zoneId = actor.ZoneId;

        var meterNumber = request.MeterNumber
            .Trim()
            .ToUpperInvariant();

        return await _unitOfWork
            .ExecuteInTransactionAsync(
                async token =>
                {
                    var zone = await LockZoneAsync(
                        zoneId, token);

                    EnsureActiveZone(zone);

                    await EnsureActorAsync(
                        actor, token);

                    var duplicate = await _context.Meters
                        .AnyAsync(x =>
                            x.MeterNumber.ToUpper() == meterNumber
                            || x.Id.ToUpper() == meterNumber,
                            token);

                    if (duplicate)
                    {
                        throw new ConflictException(
                            "A meter with this number already exists.");
                    }

                    var owner = await GetOwnerAsync(
                        request.OwnerId,
                        zoneId,
                        true,
                        token);

                    var now = DateTime.UtcNow;

                    var meter = new Meter
                    {
                        Id = meterNumber,
                        MeterNumber = meterNumber,
                        OwnerId = owner.Id,
                        ZoneId = zoneId,
                        IsActive = true,
                        LastReading = 0,
                        LastReadingAt = null,
                        CreatedAt = now,
                        UpdatedAt = now
                    };

                    ApplyDetails(meter, request);

                    _unitOfWork.Meters.Add(meter);

                    AddAudit(
                        actor,
                        meter,
                        "Create",
                        "Created meter.",
                        null);

                    return new MeterWriteResult(
                        meter.Id,
                        "Meter created successfully.");
                },
                ct);
    }

    public async Task<MeterWriteResult> UpdateAsync(
        string meterId,
        MeterDetailsRequest request,
        CancellationToken ct = default)
    {
        var actor = RequireAdministrator();

        return await _unitOfWork
            .ExecuteInTransactionAsync(
                async token =>
                {
                    var (meter, zone) =
                        await LockMeterAsync(
                            meterId,
                            actor,
                            token);

                    var oldValues = Snapshot(meter);

                    var ownerChanged =
                        meter.OwnerId != request.OwnerId;

                    if (ownerChanged)
                    {
                        EnsureActiveZone(zone);

                        var hasHistory =
                            meter.LastReadingAt is not null
                            || meter.LastReading != 0
                            || await _context.MeterReadings
                                .AnyAsync(
                                    x => x.MeterId == meter.Id,
                                    token)
                            || await _context.Bills
                                .AnyAsync(
                                    x => x.MeterId == meter.Id,
                                    token);

                        if (hasHistory)
                        {
                            throw new ConflictException(
                                "A meter with historical readings or bills "
                                + "cannot be transferred to another customer.");
                        }
                    }

                    var owner = await GetOwnerAsync(
                        request.OwnerId,
                        meter.ZoneId,
                        ownerChanged,
                        token);

                    meter.OwnerId = owner.Id;

                    ApplyDetails(meter, request);

                    meter.UpdatedAt = DateTime.UtcNow;

                    AddAudit(
                        actor,
                        meter,
                        "Update",
                        "Updated meter details.",
                        oldValues);

                    return new MeterWriteResult(
                        meter.Id,
                        "Meter updated successfully.");
                },
                ct);
    }

    public async Task<MeterWriteResult> SetStatusAsync(
        string meterId,
        MeterStatusRequest request,
        CancellationToken ct = default)
    {
        var actor = RequireAdministrator();

        var active = request.IsActive
            ?? throw new RequestValidationException(
                "Meter status is required.");

        return await _unitOfWork
            .ExecuteInTransactionAsync(
                async token =>
                {
                    var (meter, zone) =
                        await LockMeterAsync(
                            meterId,
                            actor,
                            token);

                    if (meter.IsActive == active)
                    {
                        return new MeterWriteResult(
                            meter.Id,
                            "Meter already has the requested status.");
                    }

                    if (active)
                    {
                        EnsureActiveZone(zone);

                        await GetOwnerAsync(
                            meter.OwnerId,
                            meter.ZoneId,
                            true,
                            token);
                    }

                    var oldValues = Snapshot(meter);

                    var now = DateTime.UtcNow;

                    meter.IsActive = active;

                    meter.DeactivatedAt =
                        active ? null : now;

                    meter.UpdatedAt = now;

                    AddAudit(
                        actor,
                        meter,
                        active ? "Activate" : "Deactivate",
                        active
                            ? "Activated meter."
                            : "Deactivated meter.",
                        oldValues);

                    return new MeterWriteResult(
                        meter.Id,
                        active
                            ? "Meter activated successfully."
                            : "Meter deactivated successfully.");
                },
                ct);
    }

    private CurrentUser RequireAdministrator()
    {
        var actor = _currentUser.GetRequired();

        if (!actor.IsEnterpriseAdmin
            && !actor.IsZoneAdmin)
        {
            throw new ForbiddenException(
                "Only administrators can manage meters.");
        }

        return actor;
    }

    private async Task EnsureActorAsync(
        CurrentUser actor,
        CancellationToken ct)
    {
        var expectedRole = actor.IsEnterpriseAdmin
            ? UserRole.EnterpriseAdmin
            : UserRole.ZoneAdmin;

        var active = await _context.Users
            .AnyAsync(x =>
                x.Id == actor.UserId
                && x.IsActive
                && x.Role == expectedRole
                && x.ZoneId == actor.ZoneId,
                ct);

        if (!active)
        {
            throw new ForbiddenException(
                "Your administrator account is unavailable.");
        }
    }

    private async Task<Zone> LockZoneAsync(
        string zoneId,
        CancellationToken ct)
    {
        var zones = await _context.Zones
            .FromSqlInterpolated(
                $"""
                SELECT * FROM zones
                WHERE "Id" = {zoneId}
                FOR UPDATE
                """)
            .AsTracking()
            .ToListAsync(ct);

        return zones.SingleOrDefault()
            ?? throw new NotFoundException(
                "Zone was not found.");
    }

    private async Task<(Meter Meter, Zone Zone)>
        LockMeterAsync(
            string meterId,
            CurrentUser actor,
            CancellationToken ct)
    {
        var query = _context.Meters.AsNoTracking();

        if (!actor.IsEnterpriseAdmin)
        {
            query = query.Where(
                x => x.ZoneId == actor.ZoneId);
        }

        var zoneId = await query
            .Where(x => x.Id == meterId)
            .Select(x => x.ZoneId)
            .FirstOrDefaultAsync(ct);

        if (zoneId is null)
        {
            throw new NotFoundException(
                "Meter was not found.");
        }

        var zone = await LockZoneAsync(
            zoneId, ct);

        await EnsureActorAsync(actor, ct);

        if (actor.IsZoneAdmin)
        {
            EnsureActiveZone(zone);
        }

        var meters = await _context.Meters
            .FromSqlInterpolated(
                $"""
                SELECT * FROM meters
                WHERE "Id" = {meterId}
                  AND "ZoneId" = {zoneId}
                FOR UPDATE
                """)
            .AsTracking()
            .ToListAsync(ct);

        var meter = meters.SingleOrDefault()
            ?? throw new NotFoundException(
                "Meter was not found.");

        return (meter, zone);
    }

    private async Task<User> GetOwnerAsync(
        string ownerId,
        string zoneId,
        bool requireActive,
        CancellationToken ct)
    {
        var owner = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Id == ownerId
                && x.ZoneId == zoneId
                && x.Role == UserRole.EndUser,
                ct);

        if (owner is null)
        {
            throw new RequestValidationException(
                "Select a customer belonging to the meter's zone.");
        }

        if (requireActive && !owner.IsActive)
        {
            throw new RequestValidationException(
                "Select an active customer.");
        }

        return owner;
    }

    private static void EnsureActiveZone(Zone zone)
    {
        if (!zone.IsActive)
        {
            throw new ForbiddenException(
                "The assigned zone is inactive.");
        }
    }

    private static void ApplyDetails(
        Meter meter,
        MeterDetailsRequest request)
    {
        var address = request.Address.Trim();

        if (address.Length < 5)
        {
            throw new RequestValidationException(
                "Enter a complete installation address.");
        }

        if (request.TariffCategory
            is not ("Residential" or "Commercial"))
        {
            throw new RequestValidationException(
                "Invalid tariff category.");
        }

        if (request.TariffRate is not decimal rate
            || rate < 0
            || rate > 1000000
            || decimal.Round(rate, 4) != rate)
        {
            throw new RequestValidationException(
                "Enter a valid tariff rate with up to four decimal places.");
        }

        var today = DateOnly.FromDateTime(
            DateTime.UtcNow.AddMinutes(330));

        if (request.InstalledDate is not DateOnly date
            || date.Year < 1900
            || date > today)
        {
            throw new RequestValidationException(
                "Enter a valid installation date.");
        }

        meter.Address = address;
        meter.TariffCategory = request.TariffCategory;
        meter.TariffRate = rate;

        meter.InstalledAt = new DateTimeOffset(
            date.ToDateTime(TimeOnly.MinValue),
            TimeSpan.FromMinutes(330))
            .UtcDateTime;
    }

    private void AddAudit(
        CurrentUser actor,
        Meter meter,
        string action,
        string description,
        string? oldValues)
    {
        _unitOfWork
            .GetRepository<AuditLog>()
            .Add(new AuditLog
            {
                ActorId = actor.UserId,
                ZoneId = meter.ZoneId,
                Action = action,
                ResourceType = "Meter",
                ResourceId = meter.Id,
                Description = description,
                Result = "Success",
                OldValues = oldValues,
                NewValues = Snapshot(meter),
                CreatedAt = DateTime.UtcNow
            });
    }

    private static string Snapshot(Meter meter)
    {
        return JsonSerializer.Serialize(new
        {
            meter.Id,
            meter.MeterNumber,
            meter.OwnerId,
            meter.ZoneId,
            meter.Address,
            meter.TariffCategory,
            meter.TariffRate,
            meter.InstalledAt,
            meter.IsActive,
            meter.DeactivatedAt
        });
    }
}