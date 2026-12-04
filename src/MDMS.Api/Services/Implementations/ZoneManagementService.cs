using System.Text.Json;
using MDMS.Api.Common.Email;
using MDMS.Api.Common.Exceptions;
using MDMS.Api.Common.Security;
using MDMS.Api.Data;
using MDMS.Api.DTOs.Zones;
using MDMS.Api.Enums;
using MDMS.Api.Models;
using MDMS.Api.Repositories.Interfaces;
using MDMS.Api.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MimeKit;

namespace MDMS.Api.Services.Implementations;

public sealed class ZoneManagementService
    : IZoneManagementService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly IEmailService _emailService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ZoneManagementService> _logger;

    public ZoneManagementService(
        IUnitOfWork unitOfWork,
        ApplicationDbContext context,
        ICurrentUserService currentUser,
        IPasswordHasher<User> passwordHasher,
        IEmailService emailService,
        IConfiguration configuration,
        ILogger<ZoneManagementService> logger)
    {
        _unitOfWork = unitOfWork;
        _context = context;
        _currentUser = currentUser;
        _passwordHasher = passwordHasher;
        _emailService = emailService;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<ZoneWriteResult> CreateAsync(
        CreateZoneRequest request,
        CancellationToken ct = default)
    {
        var actorId = RequireEnterprise();

        var email = request.AdminEmail
            .Trim()
            .ToLowerInvariant();

        if (!MailboxAddress.TryParse(email, out var mailbox)
            || !string.Equals(
                mailbox.Address,
                email,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new RequestValidationException(
                "Enter a valid administrator email.");
        }

        var adminName = request.AdminName.Trim();

        if (adminName.Length < 2)
        {
            throw new RequestValidationException(
                "Enter a valid administrator name.");
        }

        var now = DateTime.UtcNow;

        var zone = new Zone
        {
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };

        ApplyDetails(zone, request);

        var temporaryPassword =
            TemporaryPasswordGenerator.Generate();

        var admin = new User
        {
            Name = adminName,
            Email = email,
            Phone = request.AdminPhone.Trim(),
            Role = UserRole.ZoneAdmin,
            ZoneId = zone.Id,
            IsActive = true,
            MustChangePassword = true,
            CreatedAt = now,
            UpdatedAt = now
        };

        admin.PasswordHash =
            _passwordHasher.HashPassword(
                admin,
                temporaryPassword);

        var emailMessage =
            EmailTemplates.CreateCredentialsEmail(
                recipient: admin.Email,
                name: admin.Name,
                temporaryPassword: temporaryPassword,
                roleName: "Zone Administrator",
                frontendBaseUrl:
                    _configuration["Frontend:BaseUrl"]
                    ?? "http://localhost:5173",
                userId: admin.Id);

        await _unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                if (await _unitOfWork.Users
                    .EmailExistsAsync(email, token))
                {
                    throw new ConflictException(
                        "An account already exists with this email.");
                }

                _unitOfWork
                    .GetRepository<Zone>()
                    .Add(zone);

                _unitOfWork.Users.Add(admin);

                _unitOfWork
                    .GetRepository<ZoneSettings>()
                    .Add(new ZoneSettings
                    {
                        ZoneId = zone.Id,
                        UpdatedAt = now
                    });

                _unitOfWork
                    .GetRepository<UserSettings>()
                    .Add(new UserSettings
                    {
                        UserId = admin.Id,
                        UpdatedAt = now
                    });

                _unitOfWork
                    .GetRepository<UserStatusHistory>()
                    .Add(new UserStatusHistory
                    {
                        UserId = admin.Id,
                        ChangedById = actorId,
                        IsActive = true,
                        ChangedAt = now
                    });

                await _unitOfWork.SaveChangesAsync(token);

                zone.AdminId = admin.Id;

                AddAudit(
                    actorId,
                    zone,
                    "Create",
                    "Created zone and administrator.",
                    null,
                    Snapshot(zone));

                return zone.Id;
            },
            ct);

        var emailAccepted = false;

        try
        {
            var result = await _emailService.SendAsync(
                emailMessage,
                CancellationToken.None);

            emailAccepted = result.Accepted;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                "Credentials email not confirmed for zone {ZoneId}: {ErrorType}",
                zone.Id,
                ex.GetType().Name);
        }

        return new ZoneWriteResult(
            zone.Id,
            emailAccepted
                ? "Zone created and credentials email accepted."
                : "Zone created, but credentials email was not confirmed. "
                  + "The administrator can request a password reset.",
            emailAccepted);
    }

    public async Task<ZoneWriteResult> UpdateAsync(
        string zoneId,
        ZoneDetailsRequest request,
        CancellationToken ct = default)
    {
        var actorId = RequireEnterprise();

        return await _unitOfWork
            .ExecuteInTransactionAsync(
                async token =>
                {
                    var zone = await LockZoneAsync(
                        zoneId, token);

                    var oldValues = Snapshot(zone);

                    ApplyDetails(zone, request);

                    zone.UpdatedAt = DateTime.UtcNow;

                    AddAudit(
                        actorId,
                        zone,
                        "Update",
                        "Updated zone details.",
                        oldValues,
                        Snapshot(zone));

                    return new ZoneWriteResult(
                        zone.Id,
                        "Zone updated successfully.");
                },
                ct);
    }

    public async Task<ZoneWriteResult> SetStatusAsync(
        string zoneId,
        ZoneStatusRequest request,
        CancellationToken ct = default)
    {
        var actorId = RequireEnterprise();

        var active = request.IsActive
            ?? throw new RequestValidationException(
                "A zone status is required.");

        return await _unitOfWork
            .ExecuteInTransactionAsync(
                async token =>
                {
                    var zone = await LockZoneAsync(
                        zoneId, token);

                    if (zone.IsActive == active)
                    {
                        return new ZoneWriteResult(
                            zone.Id,
                            "Zone already has the requested status.");
                    }

                    var now = DateTime.UtcNow;

                    var oldValues = Snapshot(zone);

                    var affectedMeters = 0;

                    if (!active)
                    {
                        var activeMeters = _context.Meters
                            .Where(x =>
                                x.ZoneId == zone.Id
                                && x.IsActive);

                        var currentCount =
                            await activeMeters.CountAsync(token);

                        if (request.ExpectedActiveMeters
                            != currentCount)
                        {
                            throw new ConflictException(
                                "The active meter count has changed. "
                                + "Refresh and confirm again.");
                        }

                        affectedMeters =
                            await activeMeters.ExecuteUpdateAsync(
                                setters => setters
                                    .SetProperty(
                                        x => x.IsActive, false)
                                    .SetProperty(
                                        x => x.DeactivatedAt,
                                        (DateTime?)now)
                                    .SetProperty(
                                        x => x.UpdatedAt, now),
                                token);

                        if (affectedMeters != currentCount)
                        {
                            throw new ConflictException(
                                "Meter status changed during the operation. "
                                + "Please try again.");
                        }
                    }

                    zone.IsActive = active;

                    zone.DeactivatedAt =
                        active ? null : now;

                    zone.UpdatedAt = now;

                    if (!active)
                    {
                        await _context.UserSessions
                        .Where(x =>
                        x.User.ZoneId == zone.Id
                        && x.RevokedAt == null)
                        .ExecuteUpdateAsync(
                            setters => setters.SetProperty(
                            x => x.RevokedAt,
                            (DateTime?)now),
                            token);
                    }

                    AddAudit(
                        actorId,
                        zone,
                        active ? "Activate" : "Deactivate",
                        active
                            ? "Activated zone."
                            : $"Deactivated zone and {affectedMeters} meters.",
                        oldValues,
                        Snapshot(zone));

                    return new ZoneWriteResult(
                        zone.Id,
                        active
                            ? "Zone activated successfully."
                            : $"Zone and {affectedMeters} active meters deactivated.",
                        AffectedMeters: affectedMeters);
                },
                ct);
    }

    private string RequireEnterprise()
    {
        var actor = _currentUser.GetRequired();

        if (!actor.IsEnterpriseAdmin)
        {
            throw new ForbiddenException(
                "Only enterprise administrators can manage zones.");
        }

        return actor.UserId;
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

    private static void ApplyDetails(
        Zone zone,
        ZoneDetailsRequest request)
    {
        var name = request.Name.Trim();
        var location = request.Location.Trim();
        var description = request.Description.Trim();

        if (name.Length < 2
            || string.IsNullOrWhiteSpace(location)
            || string.IsNullOrWhiteSpace(description))
        {
            throw new RequestValidationException(
                "Enter a valid name, location and description.");
        }

        if (request.Latitude is not double latitude
            || !double.IsFinite(latitude)
            || latitude < -90
            || latitude > 90
            || request.Longitude is not double longitude
            || !double.IsFinite(longitude)
            || longitude < -180
            || longitude > 180)
        {
            throw new RequestValidationException(
                "Enter valid zone coordinates.");
        }

        zone.Name = name;
        zone.Location = location;
        zone.Pincode = request.Pincode.Trim();
        zone.Description = description;
        zone.Latitude = latitude;
        zone.Longitude = longitude;
    }

    private static string Snapshot(Zone zone)
    {
        return JsonSerializer.Serialize(new
        {
            zone.Id,
            zone.Name,
            zone.Location,
            zone.Pincode,
            zone.Description,
            zone.AdminId,
            zone.Latitude,
            zone.Longitude,
            zone.IsActive,
            zone.DeactivatedAt
        });
    }

    private void AddAudit(
        string actorId,
        Zone zone,
        string action,
        string description,
        string? oldValues,
        string newValues)
    {
        _unitOfWork
            .GetRepository<AuditLog>()
            .Add(new AuditLog
            {
                ActorId = actorId,
                ZoneId = zone.Id,
                Action = action,
                ResourceType = "Zone",
                ResourceId = zone.Id,
                Description = description,
                Result = "Success",
                OldValues = oldValues,
                NewValues = newValues,
                CreatedAt = DateTime.UtcNow
            });
    }
}