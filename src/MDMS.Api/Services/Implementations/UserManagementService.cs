using System.Text.Json;
using MDMS.Api.Authorization;
using MDMS.Api.Common.Email;
using MDMS.Api.Common.Exceptions;
using MDMS.Api.Common.Security;
using MDMS.Api.Data;
using MDMS.Api.DTOs.Email;
using MDMS.Api.DTOs.Users;
using MDMS.Api.Enums;
using MDMS.Api.Models;
using MDMS.Api.Repositories.Interfaces;
using MDMS.Api.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MimeKit;

namespace MDMS.Api.Services.Implementations;

public sealed class UserManagementService
    : IUserManagementService
{
    private readonly ApplicationDbContext _context;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUser;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly IEmailService _emailService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<UserManagementService> _logger;

    public UserManagementService(
        ApplicationDbContext context,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser,
        IPasswordHasher<User> passwordHasher,
        IEmailService emailService,
        IConfiguration configuration,
        ILogger<UserManagementService> logger)
    {
        _context = context;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _passwordHasher = passwordHasher;
        _emailService = emailService;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<UserWriteResult> UpdateAsync(
        string userId,
        UpdateUserRequest request,
        CancellationToken ct = default)
    {
        var actor = RequireEnterprise(userId);

        var name = request.Name.Trim();

        var email = request.Email
            .Trim()
            .ToLowerInvariant();

        if (name.Length < 2)
        {
            throw new RequestValidationException(
                "Enter a valid user name.");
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

        MdmsEmail? mail = null;

        await _unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                var user = await LockUserAsync(
                    userId, actor, token);

                var duplicate = await _context.Users
                    .AnyAsync(x =>
                        x.Email == email
                        && x.Id != user.Id,
                        token);

                if (duplicate)
                {
                    throw new ConflictException(
                        "An account already exists with this email.");
                }

                var oldValues = Snapshot(user);

                var emailChanged = !string.Equals(
                    user.Email,
                    email,
                    StringComparison.OrdinalIgnoreCase);

                user.Name = name;
                user.Email = email;
                user.Phone = request.Phone.Trim();
                user.UpdatedAt = DateTime.UtcNow;

                if (emailChanged)
                {
                    var password =
                        TemporaryPasswordGenerator.Generate();

                    user.PasswordHash =
                        _passwordHasher.HashPassword(
                            user, password);

                    user.MustChangePassword = true;

                    await RevokeRecoveryAndSessionsAsync(
                        user.Id,
                        user.UpdatedAt,
                        token);

                    var roleName = user.Role switch
                    {
                        UserRole.EnterpriseAdmin =>
                            "Enterprise Administrator",

                        UserRole.ZoneAdmin =>
                            "Zone Administrator",

                        _ => "Customer"
                    };

                    mail = EmailTemplates.CreateCredentialsEmail(
                        recipient: user.Email,
                        name: user.Name,
                        temporaryPassword: password,
                        roleName: roleName,
                        frontendBaseUrl:
                            _configuration["Frontend:BaseUrl"]
                            ?? "http://localhost:5173",
                        userId: user.Id);
                }

                AddAudit(
                    actor,
                    user,
                    "Update",
                    emailChanged
                        ? "Updated user and rotated credentials."
                        : "Updated user details.",
                    oldValues);

                return user.Id;
            },
            ct);

        if (mail is null)
        {
            return new UserWriteResult(
                userId,
                "User updated successfully.");
        }

        var accepted = false;

        try
        {
            var result = await _emailService.SendAsync(
                mail,
                CancellationToken.None);

            accepted = result.Accepted;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                "Credentials email not confirmed for {UserId}: {ErrorType}",
                userId,
                ex.GetType().Name);
        }

        return new UserWriteResult(
            userId,
            accepted
                ? "User updated and new credentials email accepted."
                : "User updated, but credentials email was not confirmed. "
                  + "The user can request a password reset when active.",
            accepted);
    }

    public async Task<UserWriteResult> SetStatusAsync(
        string userId,
        UserStatusRequest request,
        CancellationToken ct = default)
    {
        var actor = RequireEnterprise(userId);

        var active = request.IsActive
            ?? throw new RequestValidationException(
                "User status is required.");

        return await _unitOfWork
            .ExecuteInTransactionAsync(
                async token =>
                {
                    var user = await LockUserAsync(
                        userId, actor, token);

                    if (user.IsActive == active)
                    {
                        return new UserWriteResult(
                            user.Id,
                            "User already has the requested status.");
                    }

                    var oldValues = Snapshot(user);

                    var now = DateTime.UtcNow;

                    user.IsActive = active;

                    user.DeactivatedAt =
                        active ? null : now;

                    user.UpdatedAt = now;

                    if (!active)
                    {
                        await RevokeRecoveryAndSessionsAsync(
                            user.Id, now, token);
                    }

                    _unitOfWork
                        .GetRepository<UserStatusHistory>()
                        .Add(new UserStatusHistory
                        {
                            UserId = user.Id,
                            ChangedById = actor.UserId,
                            IsActive = active,
                            ChangedAt = now
                        });

                    AddAudit(
                        actor,
                        user,
                        active ? "Activate" : "Deactivate",
                        active
                            ? "Activated user account."
                            : "Deactivated user account.",
                        oldValues);

                    return new UserWriteResult(
                        user.Id,
                        active
                            ? "User activated successfully."
                            : "User deactivated successfully.");
                },
                ct);
    }

    private CurrentUser RequireEnterprise(
        string targetUserId)
    {
        var actor = _currentUser.GetRequired();

        if (!actor.IsEnterpriseAdmin)
        {
            throw new ForbiddenException(
                "Only enterprise administrators can manage users.");
        }

        if (actor.UserId == targetUserId)
        {
            throw new ForbiddenException(
                "Manage your own details through Profile. "
                + "You cannot deactivate your own account.");
        }

        return actor;
    }

    private async Task<User> LockUserAsync(
        string userId,
        CurrentUser actor,
        CancellationToken ct)
    {
        var target = await _context.Users
            .AsNoTracking()
            .Where(x => x.Id == userId)
            .Select(x => new { x.ZoneId })
            .SingleOrDefaultAsync(ct);

        if (target is null)
        {
            throw new NotFoundException(
                "User was not found.");
        }

        if (target.ZoneId is not null)
        {
            var zones = await _context.Zones
                .FromSqlInterpolated(
                    $"""
                    SELECT * FROM zones
                    WHERE "Id" = {target.ZoneId}
                    FOR UPDATE
                    """)
                .AsTracking()
                .ToListAsync(ct);

            if (zones.Count == 0)
            {
                throw new NotFoundException(
                    "Assigned zone was not found.");
            }
        }

        var users = await _context.Users
            .FromSqlInterpolated(
                $"""
                SELECT * FROM users
                WHERE "Id" = {userId}
                   OR "Id" = {actor.UserId}
                ORDER BY "Id"
                FOR UPDATE
                """)
            .AsTracking()
            .ToListAsync(ct);

        var administrator = users.SingleOrDefault(
            x => x.Id == actor.UserId);

        if (administrator is null
            || !administrator.IsActive
            || administrator.Role != UserRole.EnterpriseAdmin)
        {
            throw new ForbiddenException(
                "Your administrator account is unavailable.");
        }

        var user = users.SingleOrDefault(
            x => x.Id == userId)
            ?? throw new NotFoundException(
                "User was not found.");

        if (user.ZoneId != target.ZoneId)
        {
            throw new ConflictException(
                "User assignment has changed. Please refresh.");
        }

        return user;
    }

    private async Task RevokeRecoveryAndSessionsAsync(
        string userId,
        DateTime now,
        CancellationToken ct)
    {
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
        CurrentUser actor,
        User user,
        string action,
        string description,
        string oldValues)
    {
        _unitOfWork
            .GetRepository<AuditLog>()
            .Add(new AuditLog
            {
                ActorId = actor.UserId,
                ZoneId = user.ZoneId,
                Action = action,
                ResourceType = "User",
                ResourceId = user.Id,
                Description = description,
                Result = "Success",
                OldValues = oldValues,
                NewValues = Snapshot(user),
                CreatedAt = DateTime.UtcNow
            });
    }

    private static string Snapshot(User user)
    {
        return JsonSerializer.Serialize(new
        {
            user.Id,
            user.Name,
            user.Email,
            user.Phone,
            Role = user.Role.ToString(),
            user.ZoneId,
            user.IsActive,
            user.DeactivatedAt
        });
    }
}