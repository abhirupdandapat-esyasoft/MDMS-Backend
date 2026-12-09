using System.Text.Json;
using MDMS.Api.Authorization;
using MDMS.Api.Common.Exceptions;
using MDMS.Api.Common.Security;
using MDMS.Api.Data;
using MDMS.Api.DTOs.Settings;
using MDMS.Api.Enums;
using MDMS.Api.Models;
using MDMS.Api.Repositories.Interfaces;
using MDMS.Api.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MimeKit;

namespace MDMS.Api.Services.Implementations;

public sealed class ProfileSettingsService
    : IProfileSettingsService
{
    private readonly ApplicationDbContext _context;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUser;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly IHttpContextAccessor _http;

    public ProfileSettingsService(
        ApplicationDbContext context,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser,
        IPasswordHasher<User> passwordHasher,
        IHttpContextAccessor http)
    {
        _context = context;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _passwordHasher = passwordHasher;
        _http = http;
    }

    public Task<SettingsWriteResult> UpdateProfileAsync(
        UpdateProfileRequest request,
        CancellationToken ct = default)
    {
        return _unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                var user = await LockCurrentUserAsync(token);

                var name = request.Name.Trim();

                var email = request.Email
                    .Trim()
                    .ToLowerInvariant();

                if (name.Length < 2)
                {
                    throw new RequestValidationException(
                        "Enter a valid name.");
                }

                if (!MailboxAddress.TryParse(
                        email, out var mailbox)
                    || !string.Equals(
                        mailbox.Address,
                        email,
                        StringComparison.OrdinalIgnoreCase))
                {
                    throw new RequestValidationException(
                        "Enter a valid email address.");
                }

                var emailChanged = !string.Equals(
                    user.Email,
                    email,
                    StringComparison.OrdinalIgnoreCase);

                if (emailChanged)
                {
                    VerifyPassword(
                        user,
                        request.CurrentPassword ?? "");

                    var duplicate = await _context.Users
                        .AnyAsync(x =>
                            x.Email == email
                            && x.Id != user.Id,
                            token);

                    if (duplicate)
                    {
                        throw new ConflictException(
                            "This email is already registered.");
                    }
                }

                var oldValues = JsonSerializer.Serialize(new
                {
                    user.Name,
                    user.Email,
                    user.Phone
                });

                user.Name = name;
                user.Email = email;
                user.Phone = request.Phone.Trim();
                user.UpdatedAt = DateTime.UtcNow;

                if (emailChanged)
                {
                    user.PasswordHash =
                        _passwordHasher.HashPassword(
                            user,
                            request.CurrentPassword!);

                    await RevokeTokensAsync(
                        user.Id, token);
                }

                AddAudit(
                    user,
                    "Update",
                    "Profile",
                    user.Id,
                    "Updated personal information.",
                    oldValues,
                    JsonSerializer.Serialize(new
                    {
                        user.Name,
                        user.Email,
                        user.Phone
                    }));

                return new SettingsWriteResult(
                    emailChanged
                        ? "Profile saved. Sign in using your new email."
                        : "Profile updated successfully.",
                    emailChanged);
            },
            ct);
    }

    public Task<SettingsWriteResult> ChangePasswordAsync(
        ChangePasswordRequest request,
        CancellationToken ct = default)
    {
        PasswordPolicy.Validate(request.NewPassword);

        if (request.NewPassword != request.ConfirmPassword)
        {
            throw new RequestValidationException(
                "Passwords do not match.");
        }

        if (request.CurrentPassword == request.NewPassword)
        {
            throw new RequestValidationException(
                "Choose a different password.");
        }

        return _unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                var user = await LockCurrentUserAsync(token);

                VerifyPassword(
                    user,
                    request.CurrentPassword);

                user.PasswordHash =
                    _passwordHasher.HashPassword(
                        user,
                        request.NewPassword);

                user.MustChangePassword = false;

                user.UpdatedAt = DateTime.UtcNow;

                await RevokeTokensAsync(
                    user.Id, token);

                AddAudit(
                    user,
                    "ChangePassword",
                    "Authentication",
                    user.Id,
                    "Changed account password.");

                return new SettingsWriteResult(
                    "Password changed. Please sign in again.",
                    true);
            },
            ct);
    }

    public Task<SettingsWriteResult> UpdateNotificationsAsync(
        NotificationPreferencesRequest request,
        CancellationToken ct = default)
    {
        return _unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                var user = await LockCurrentUserAsync(token);

                var settings = await _context.UserSettings
                    .SingleOrDefaultAsync(
                        x => x.UserId == user.Id,
                        token);

                if (settings is null)
                {
                    settings = new UserSettings
                    {
                        UserId = user.Id
                    };

                    _context.UserSettings.Add(settings);
                }

                settings.EmailNotifications =
                    request.EmailNotifications!.Value;

                settings.SmsNotifications =
                    request.SmsNotifications!.Value;

                settings.UpdatedAt = DateTime.UtcNow;

                AddAudit(
                    user,
                    "Update",
                    "NotificationPreferences",
                    user.Id,
                    "Updated personal notification preferences.");

                return new SettingsWriteResult(
                    "Notification preferences saved.");
            },
            ct);
    }

    public Task<SettingsWriteResult> UpdateZoneSettingsAsync(
        UpdateZoneSettingsRequest request,
        CancellationToken ct = default)
    {
        var actor = _currentUser.GetRequired();

        if (!actor.IsZoneAdmin || actor.ZoneId is null)
        {
            throw new ForbiddenException(
                "Only zone administrators can change zone settings.");
        }

        var high = request.HighConsumptionThreshold!.Value;
        var low = request.LowConsumptionThreshold!.Value;

        if (high <= low)
        {
            throw new RequestValidationException(
                "High threshold must exceed low threshold.");
        }

        if (decimal.Round(high, 4) != high
            || decimal.Round(low, 4) != low)
        {
            throw new RequestValidationException(
                "Thresholds support up to four decimal places.");
        }

        return _unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                var zones = await _context.Zones
                    .FromSqlInterpolated(
                        $"""
                        SELECT * FROM zones
                        WHERE "Id" = {actor.ZoneId}
                        FOR UPDATE
                        """)
                    .AsTracking()
                    .ToListAsync(token);

                if (zones.SingleOrDefault()?.IsActive != true)
                {
                    throw new ForbiddenException(
                        "Your zone is unavailable.");
                }

                var user = await LockCurrentUserAsync(token);

                var settings = await _context.ZoneSettings
                    .SingleOrDefaultAsync(
                        x => x.ZoneId == actor.ZoneId,
                        token);

                if (settings is null)
                {
                    settings = new ZoneSettings
                    {
                        ZoneId = actor.ZoneId
                    };

                    _context.ZoneSettings.Add(settings);
                }

                settings.HighConsumptionThreshold = high;
                settings.LowConsumptionThreshold = low;

                settings.AbnormalReadingFrequency =
                    request.AbnormalReadingFrequency!.Value;

                settings.InactiveMeterDays =
                    request.InactiveMeterDays!.Value;

                settings.EmailNotifications =
                    request.EmailNotifications!.Value;

                settings.SmsNotifications =
                    request.SmsNotifications!.Value;

                settings.UpdatedAt = DateTime.UtcNow;

                AddAudit(
                    user,
                    "Update",
                    "ZoneSettings",
                    actor.ZoneId,
                    "Updated zone thresholds and preferences.");

                return new SettingsWriteResult(
                    "Zone settings saved successfully.");
            },
            ct);
    }

    public Task<SettingsWriteResult> UpdateEnterpriseSettingsAsync(
        UpdateEnterpriseSettingsRequest request,
        CancellationToken ct = default)
    {
        var actor = _currentUser.GetRequired();

        if (!actor.IsEnterpriseAdmin)
        {
            throw new ForbiddenException(
                "Only enterprise administrators can change these settings.");
        }

        if (!string.Equals(
            request.Currency,
            "INR",
            StringComparison.Ordinal))
        {
            throw new RequestValidationException(
                "MDMS currently supports INR billing only.");
        }

        var timezone = request.Timezone.Trim();

        try
        {
            TimeZoneInfo.FindSystemTimeZoneById(timezone);
        }
        catch (TimeZoneNotFoundException)
        {
            throw new RequestValidationException(
                "Enter a valid time zone.");
        }
        catch (InvalidTimeZoneException)
        {
            throw new RequestValidationException(
                "Invalid time zone.");
        }

        return _unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                var user = await LockCurrentUserAsync(token);

                var rows = await _context.EnterpriseSettings
                    .FromSqlRaw(
                        """
                        SELECT * FROM enterprise_settings
                        WHERE "Id" = 1
                        FOR UPDATE
                        """)
                    .AsTracking()
                    .ToListAsync(token);

                var settings = rows.SingleOrDefault()
                    ?? throw new NotFoundException(
                        "Enterprise settings were not found.");

                settings.DataRetentionMonths =
                    request.DataRetentionMonths!.Value;

                settings.AuditRetentionMonths =
                    request.AuditRetentionMonths!.Value;

                settings.SessionTimeoutMinutes =
                    request.AutoLogoutMinutes!.Value;

                settings.PasswordResetExpiryMinutes =
                    request.PasswordResetExpiryMinutes!.Value;

                settings.TimeZone = timezone;
                settings.DefaultLanguage = request.Language;
                settings.Currency = request.Currency;

                settings.EmailNotifications =
                    request.EmailNotifications!.Value;

                settings.SmsNotifications =
                    request.SmsNotifications!.Value;

                settings.UpdatedAt = DateTime.UtcNow;

                AddAudit(
                    user,
                    "Update",
                    "EnterpriseSettings",
                    "1",
                    "Updated enterprise configuration.");

                return new SettingsWriteResult(
                    "Enterprise settings saved successfully.");
            },
            ct);
    }

    private async Task<User> LockCurrentUserAsync(
        CancellationToken ct)
    {
        var actor = _currentUser.GetRequired();

        var users = await _context.Users
            .FromSqlInterpolated(
                $"""
                SELECT * FROM users
                WHERE "Id" = {actor.UserId}
                FOR UPDATE
                """)
            .AsTracking()
            .ToListAsync(ct);

        var user = users.SingleOrDefault();

        if (user is null
            || !user.IsActive
            || AuthClaims.RoleName(user.Role) != actor.Role
            || user.ZoneId != actor.ZoneId)
        {
            throw new ForbiddenException(
                "Your account is unavailable.");
        }

        var version = _http.HttpContext?.User
            .FindFirst(PasswordVersion.ClaimType)?.Value;

        if (version != PasswordVersion.Create(user.PasswordHash))
        {
            throw new AuthenticationFailedException(
                "Your session is no longer valid.");
        }

        if (user.Role != UserRole.EnterpriseAdmin)
        {
            var activeZone = await _context.Zones
                .AnyAsync(x =>
                    x.Id == user.ZoneId && x.IsActive,
                    ct);

            if (!activeZone)
            {
                throw new ForbiddenException(
                    "Your assigned zone is inactive.");
            }
        }

        return user;
    }

    private void VerifyPassword(
        User user,
        string password)
    {
        var result = _passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            password);

        if (result == PasswordVerificationResult.Failed)
        {
            throw new RequestValidationException(
                "Current password is incorrect.");
        }
    }

    private async Task RevokeTokensAsync(
        string userId,
        CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        await _context.PasswordResetTokens
            .Where(x =>
                x.UserId == userId
                && x.UsedAt == null
                && x.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    x => x.RevokedAt,
                    (DateTime?)now),
                ct);

        await _context.UserSessions
            .Where(x =>
                x.UserId == userId
                && x.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    x => x.RevokedAt,
                    (DateTime?)now),
                ct);
    }

    private void AddAudit(
        User user,
        string action,
        string resource,
        string resourceId,
        string description,
        string? oldValues = null,
        string? newValues = null)
    {
        _unitOfWork.GetRepository<AuditLog>()
            .Add(new AuditLog
            {
                ActorId = user.Id,
                ZoneId = user.ZoneId,
                Action = action,
                ResourceType = resource,
                ResourceId = resourceId,
                Description = description,
                Result = "Success",
                OldValues = oldValues,
                NewValues = newValues,
                CreatedAt = DateTime.UtcNow
            });
    }
}