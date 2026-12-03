using System.Text.Json;
using MDMS.Api.Authorization;
using MDMS.Api.Common.Email;
using MDMS.Api.Common.Exceptions;
using MDMS.Api.Common.Security;
using MDMS.Api.Data;
using MDMS.Api.DTOs.Customers;
using MDMS.Api.DTOs.Email;
using MDMS.Api.Enums;
using MDMS.Api.Models;
using MDMS.Api.Repositories.Interfaces;
using MDMS.Api.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MimeKit;

namespace MDMS.Api.Services.Implementations;

public sealed class CustomerManagementService
    : ICustomerManagementService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly IEmailService _emailService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<CustomerManagementService> _logger;

    public CustomerManagementService(
        IUnitOfWork unitOfWork,
        ApplicationDbContext context,
        ICurrentUserService currentUser,
        IPasswordHasher<User> passwordHasher,
        IEmailService emailService,
        IConfiguration configuration,
        ILogger<CustomerManagementService> logger)
    {
        _unitOfWork = unitOfWork;
        _context = context;
        _currentUser = currentUser;
        _passwordHasher = passwordHasher;
        _emailService = emailService;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<CustomerWriteResult> CreateAsync(
        CustomerDetailsRequest request,
        CancellationToken ct = default)
    {
        var actor = RequireZoneAdmin();

        var email = NormalizeEmail(request.Email);

        var name = ValidateName(request.Name);

        var now = DateTime.UtcNow;

        var customer = new User
        {
            Name = name,
            Email = email,
            Phone = request.Phone.Trim(),
            Role = UserRole.EndUser,
            ZoneId = actor.ZoneId,
            IsActive = true,
            MustChangePassword = true,
            CreatedAt = now,
            UpdatedAt = now
        };

        var mail = GenerateCredentials(customer);

        await _unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                await EnsureActiveZoneAsync(actor, token);

                await EnsureUniqueEmailAsync(
                    email, null, token);

                _unitOfWork.Users.Add(customer);

                _unitOfWork
                    .GetRepository<UserSettings>()
                    .Add(new UserSettings
                    {
                        UserId = customer.Id,
                        UpdatedAt = now
                    });

                AddStatusHistory(
                    customer,
                    actor.UserId,
                    now);

                AddAudit(
                    actor,
                    customer,
                    "Create",
                    "Created customer account.",
                    null);

                return customer.Id;
            },
            ct);

        return await CompleteWithEmailAsync(
            customer.Id,
            "Customer created successfully.",
            mail);
    }

    public async Task<CustomerWriteResult> UpdateAsync(
        string customerId,
        CustomerDetailsRequest request,
        CancellationToken ct = default)
    {
        var actor = RequireZoneAdmin();

        var email = NormalizeEmail(request.Email);

        var name = ValidateName(request.Name);

        MdmsEmail? mail = null;

        await _unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                await EnsureActiveZoneAsync(actor, token);

                var customer = await LockCustomerAsync(
                    customerId,
                    actor.ZoneId!,
                    token);

                await EnsureUniqueEmailAsync(
                    email,
                    customer.Id,
                    token);

                var oldValues = Snapshot(customer);

                var emailChanged = !string.Equals(
                    customer.Email,
                    email,
                    StringComparison.OrdinalIgnoreCase);

                customer.Name = name;
                customer.Email = email;
                customer.Phone = request.Phone.Trim();
                customer.UpdatedAt = DateTime.UtcNow;

                if (emailChanged)
                {
                    mail = GenerateCredentials(customer);

                    await RevokeRecoveryAndSessionsAsync(
                        customer.Id,
                        customer.UpdatedAt,
                        token);
                }

                AddAudit(
                    actor,
                    customer,
                    "Update",
                    emailChanged
                        ? "Updated customer and rotated credentials."
                        : "Updated customer details.",
                    oldValues);

                return customer.Id;
            },
            ct);

        return await CompleteWithEmailAsync(
            customerId,
            "Customer updated successfully.",
            mail);
    }

    public async Task<CustomerWriteResult> SetStatusAsync(
        string customerId,
        CustomerStatusRequest request,
        CancellationToken ct = default)
    {
        var actor = RequireZoneAdmin();

        var active = request.IsActive
            ?? throw new RequestValidationException(
                "Customer status is required.");

        return await _unitOfWork
            .ExecuteInTransactionAsync(
                async token =>
                {
                    await EnsureActiveZoneAsync(
                        actor, token);

                    var customer =
                        await LockCustomerAsync(
                            customerId,
                            actor.ZoneId!,
                            token);

                    if (customer.IsActive == active)
                    {
                        return new CustomerWriteResult(
                            customer.Id,
                            "Customer already has the requested status.");
                    }

                    var oldValues = Snapshot(customer);

                    var now = DateTime.UtcNow;

                    customer.IsActive = active;

                    customer.DeactivatedAt =
                        active ? null : now;

                    customer.UpdatedAt = now;

                    if (!active)
                    {
                        await RevokeRecoveryAndSessionsAsync(
                            customer.Id,
                            now,
                            token);
                    }

                    AddStatusHistory(
                        customer,
                        actor.UserId,
                        now);

                    AddAudit(
                        actor,
                        customer,
                        active ? "Activate" : "Deactivate",
                        active
                            ? "Activated customer account."
                            : "Deactivated customer account.",
                        oldValues);

                    return new CustomerWriteResult(
                        customer.Id,
                        active
                            ? "Customer activated successfully."
                            : "Customer deactivated successfully.");
                },
                ct);
    }

    private CurrentUser RequireZoneAdmin()
    {
        var actor = _currentUser.GetRequired();

        if (!actor.IsZoneAdmin
            || string.IsNullOrWhiteSpace(actor.ZoneId))
        {
            throw new ForbiddenException(
                "Only zone administrators can manage customers.");
        }

        return actor;
    }

    private async Task EnsureActiveZoneAsync(
        CurrentUser actor,
        CancellationToken ct)
    {
        var zones = await _context.Zones
            .FromSqlInterpolated(
                $"""
                SELECT * FROM zones
                WHERE "Id" = {actor.ZoneId}
                FOR UPDATE
                """)
            .AsTracking()
            .ToListAsync(ct);

        var zone = zones.SingleOrDefault();

        if (zone is null || !zone.IsActive)
        {
            throw new ForbiddenException(
                "Your assigned zone is inactive.");
        }

        var adminActive = await _context.Users
            .AnyAsync(x =>
                x.Id == actor.UserId
                && x.ZoneId == actor.ZoneId
                && x.Role == UserRole.ZoneAdmin
                && x.IsActive,
                ct);

        if (!adminActive)
        {
            throw new ForbiddenException(
                "Your administrator account is inactive.");
        }
    }

    private async Task<User> LockCustomerAsync(
        string customerId,
        string zoneId,
        CancellationToken ct)
    {
        var users = await _context.Users
            .FromSqlInterpolated(
                $"""
                SELECT * FROM users
                WHERE "Id" = {customerId}
                  AND "ZoneId" = {zoneId}
                  AND "Role" = 'EndUser'
                FOR UPDATE
                """)
            .AsTracking()
            .ToListAsync(ct);

        return users.SingleOrDefault()
            ?? throw new NotFoundException(
                "Customer was not found.");
    }

    private async Task EnsureUniqueEmailAsync(
        string email,
        string? excludedUserId,
        CancellationToken ct)
    {
        var exists = await _unitOfWork.Users
            .Query()
            .AnyAsync(x =>
                x.Email == email
                && x.Id != excludedUserId,
                ct);

        if (exists)
        {
            throw new ConflictException(
                "An account already exists with this email.");
        }
    }

    private MdmsEmail GenerateCredentials(User customer)
    {
        var password =
            TemporaryPasswordGenerator.Generate();

        customer.PasswordHash =
            _passwordHasher.HashPassword(
                customer,
                password);

        customer.MustChangePassword = true;

        return EmailTemplates.CreateCredentialsEmail(
            recipient: customer.Email,
            name: customer.Name,
            temporaryPassword: password,
            roleName: "Customer",
            frontendBaseUrl:
                _configuration["Frontend:BaseUrl"]
                ?? "http://localhost:5173",
            userId: customer.Id);
    }

    private async Task<CustomerWriteResult>
        CompleteWithEmailAsync(
            string customerId,
            string message,
            MdmsEmail? mail)
    {
        if (mail is null)
        {
            return new CustomerWriteResult(
                customerId, message);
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
                "Customer credentials email failed for {UserId}: {ErrorType}",
                customerId,
                ex.GetType().Name);
        }

        return new CustomerWriteResult(
            customerId,
            accepted
                ? message + " Credentials email accepted."
                : message
                  + " Credentials email was not confirmed. "
                  + "The customer can request a password reset "
                  + "when the account is active.",
            accepted);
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

    private void AddStatusHistory(
        User customer,
        string actorId,
        DateTime now)
    {
        _unitOfWork
            .GetRepository<UserStatusHistory>()
            .Add(new UserStatusHistory
            {
                UserId = customer.Id,
                ChangedById = actorId,
                IsActive = customer.IsActive,
                ChangedAt = now
            });
    }

    private void AddAudit(
        CurrentUser actor,
        User customer,
        string action,
        string description,
        string? oldValues)
    {
        _unitOfWork
            .GetRepository<AuditLog>()
            .Add(new AuditLog
            {
                ActorId = actor.UserId,
                ZoneId = actor.ZoneId,
                Action = action,
                ResourceType = "Customer",
                ResourceId = customer.Id,
                Description = description,
                Result = "Success",
                OldValues = oldValues,
                NewValues = Snapshot(customer),
                CreatedAt = DateTime.UtcNow
            });
    }

    private static string Snapshot(User customer)
    {
        return JsonSerializer.Serialize(new
        {
            customer.Id,
            customer.Name,
            customer.Email,
            customer.Phone,
            customer.ZoneId,
            customer.IsActive,
            customer.DeactivatedAt
        });
    }

    private static string NormalizeEmail(string value)
    {
        var email = value.Trim().ToLowerInvariant();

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

        return email;
    }

    private static string ValidateName(string value)
    {
        var name = value.Trim();

        if (name.Length < 2)
        {
            throw new RequestValidationException(
                "Enter a valid customer name.");
        }

        return name;
    }
}