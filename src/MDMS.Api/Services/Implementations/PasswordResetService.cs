using MDMS.Api.Common.Email;
using MDMS.Api.Common.Exceptions;
using MDMS.Api.Common.Security;
using MDMS.Api.Data;
using MDMS.Api.DTOs.Auth;
using MDMS.Api.Models;
using MDMS.Api.Services.Interfaces;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Services.Implementations;

public sealed class PasswordResetService : IPasswordResetService
{
    private readonly ApplicationDbContext _context;

    private readonly IEmailService _emailService;

    private readonly IPasswordHasher<User> _passwordHasher;

    private readonly IConfiguration _configuration;

    private readonly ILogger<PasswordResetService> _logger;

    public PasswordResetService(
        ApplicationDbContext context,
        IEmailService emailService,
        IPasswordHasher<User> passwordHasher,
        IConfiguration configuration,
        ILogger<PasswordResetService> logger)
    {
        _context = context;
        _emailService = emailService;
        _passwordHasher = passwordHasher;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task SendResetLinkAsync(
        string email,
        bool useRazorPages,
        CancellationToken ct = default)
    {
        email = email.Trim().ToLowerInvariant();

        var userId = await _context.Users
            .AsNoTracking()
            .Where(x => x.Email == email && x.IsActive)
            .Select(x => x.Id)
            .FirstOrDefaultAsync(ct);

        if (userId is null)
        {
            return;
        }

        MdmsEmailData? mail = null;

        await using (var transaction =
            await _context.Database.BeginTransactionAsync(ct))
        {
            var user = await LockUserAsync(userId, ct);

            if (user is null || !user.IsActive
                || !string.Equals(
                    user.Email,
                    email,
                    StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var now = DateTime.UtcNow;

            var recentRequest =
                await _context.PasswordResetTokens
                    .AnyAsync(x =>
                        x.UserId == user.Id
                        && x.CreatedAt > now.AddMinutes(-1),
                        ct);

            if (recentRequest)
            {
                return;
            }

            var expiryMinutes =
                await _context.EnterpriseSettings
                    .AsNoTracking()
                    .Where(x => x.Id == 1)
                    .Select(x => (int?)x.PasswordResetExpiryMinutes)
                    .SingleOrDefaultAsync(ct) ?? 30;

            expiryMinutes = Math.Clamp(
                expiryMinutes, 1, 120);

            var rawToken = ResetTokenGenerator.Generate();

            var frontendBaseUrl = useRazorPages
                ? _configuration["Frontend:RazorPagesBaseUrl"] ?? "http://localhost:5102"
                : _configuration["Frontend:BaseUrl"] ?? "http://localhost:5173";

            var message =
                EmailTemplates.CreatePasswordResetEmail(
                    recipient: user.Email,
                    name: user.Name,
                    rawToken: rawToken,
                    frontendBaseUrl: frontendBaseUrl,
                    expiryMinutes: expiryMinutes,
                    userId: user.Id);

            await _context.PasswordResetTokens
                .Where(x =>
                    x.UserId == user.Id
                    && x.UsedAt == null
                    && x.RevokedAt == null)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        x => x.RevokedAt,
                        (DateTime?)now),
                    ct);

            var resetToken = new PasswordResetToken
            {
                UserId = user.Id,
                TokenHash = ResetTokenGenerator.Hash(rawToken),
                CreatedAt = now,
                ExpiresAt = now.AddMinutes(expiryMinutes)
            };

            _context.PasswordResetTokens.Add(resetToken);

            await _context.SaveChangesAsync(ct);

            await transaction.CommitAsync(ct);

            mail = new MdmsEmailData(
                resetToken.Id,
                message);
        }

        if (mail is null)
        {
            return;
        }

        var result = await _emailService.SendAsync(
            mail.Message,
            ct);

        if (!result.Accepted)
        {
            _logger.LogWarning(
                "Reset email not confirmed. Reset record: {ResetId}",
                mail.ResetId);
        }
    }

    public async Task ResetPasswordAsync(
        ResetPasswordRequest request,
        CancellationToken ct = default)
    {
        PasswordPolicy.Validate(request.Password);

        if (request.Password != request.ConfirmPassword)
        {
            throw new RequestValidationException(
                "Passwords do not match.");
        }

        var tokenHash = ResetTokenGenerator.Hash(
            request.Token);

        var userId = await _context.PasswordResetTokens
            .AsNoTracking()
            .Where(x => x.TokenHash == tokenHash)
            .Select(x => x.UserId)
            .FirstOrDefaultAsync(ct);

        if (userId is null)
        {
            throw new RequestValidationException(
                "Invalid password reset link.");
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync(ct);

        var user = await LockUserAsync(userId, ct);

        var token = await _context.PasswordResetTokens
            .SingleOrDefaultAsync(
                x => x.TokenHash == tokenHash,
                ct);

        var now = DateTime.UtcNow;

        if (user is null || !user.IsActive || token is null)
        {
            throw new RequestValidationException(
                "This password reset link is no longer valid.");
        }

        if (token.UsedAt is not null)
        {
            throw new RequestValidationException(
                "This password reset link has already been used.");
        }

        if (token.RevokedAt is not null)
        {
            throw new RequestValidationException(
                "This link was replaced by a newer reset request.");
        }

        if (token.ExpiresAt <= now)
        {
            throw new RequestValidationException(
                "This password reset link has expired. Request a new one.");
        }

        user.PasswordHash = _passwordHasher.HashPassword(
            user,
            request.Password);

        user.MustChangePassword = false;

        user.UpdatedAt = now;

        token.UsedAt = now;

        await _context.PasswordResetTokens
            .Where(x =>
                x.UserId == user.Id
                && x.Id != token.Id
                && x.UsedAt == null
                && x.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    x => x.RevokedAt,
                    (DateTime?)now),
                ct);

        await _context.UserSessions
            .Where(x =>
                x.UserId == user.Id
                && x.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    x => x.RevokedAt,
                    (DateTime?)now),
                ct);

        await _context.SaveChangesAsync(ct);

        await transaction.CommitAsync(ct);
    }

    private async Task<User?> LockUserAsync(
        string userId,
        CancellationToken ct)
    {
        var users = await _context.Users
            .FromSqlInterpolated(
                $"""
                SELECT * FROM users
                WHERE "Id" = {userId}
                FOR UPDATE
                """)
            .AsTracking()
            .ToListAsync(ct);

        return users.SingleOrDefault();
    }

    private sealed record MdmsEmailData(
        Guid ResetId,
        MDMS.Api.DTOs.Email.MdmsEmail Message);
}