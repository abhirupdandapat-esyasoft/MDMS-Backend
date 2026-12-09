using MDMS.Api.Common.Exceptions;
using MDMS.Api.Data;
using MDMS.Api.DTOs.Auth;
using MDMS.Api.Models;
using MDMS.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Services.Implementations;

public sealed class SessionService
    : ISessionService
{
    private readonly ApplicationDbContext _context;

    public SessionService(
        ApplicationDbContext context)
    {
        _context = context;
    }

    private async Task<int> GetTimeoutAsync(
        CancellationToken ct)
    {
        var timeout = await _context.EnterpriseSettings
            .AsNoTracking()
            .Where(x => x.Id == 1)
            .Select(x => (int?)x.SessionTimeoutMinutes)
            .SingleOrDefaultAsync(ct);

        return Math.Clamp(
            timeout ?? 30,
            1,
            1440);
    }

        public async Task CreateAsync(
        User user,
        Guid sessionId,
        CancellationToken ct = default)
    {
        await using var transaction =
            await _context.Database
                .BeginTransactionAsync(ct);

        var accounts = await _context.Users
            .FromSqlInterpolated(
                $"SELECT * FROM users WHERE \"Id\" = {user.Id} FOR UPDATE")
            .AsNoTracking()
            .ToListAsync(ct);

        var current = accounts.SingleOrDefault();

        if (current is null
            || !current.IsActive
            || current.PasswordHash != user.PasswordHash
            || current.Role != user.Role
            || current.ZoneId != user.ZoneId)
        {
            throw new AuthenticationFailedException(
                "Account details have changed. Please sign in again.");
        }

        var timeout = await GetTimeoutAsync(ct);

        var now = DateTime.UtcNow;

        _context.UserSessions.Add(
            new UserSession
            {
                Id = sessionId,

                UserId = user.Id,

                CreatedAt = now,

                LastActivityAt = now,

                ExpiresAt = now.AddMinutes(timeout)
            });

        _context.AuditLogs.Add(
            new AuditLog
            {
                ActorId = user.Id,

                ZoneId = user.ZoneId,

                Action = "Login",

                ResourceType = "Authentication",

                ResourceId = user.Id,

                Description = "User signed in successfully.",

                Result = "Success",

                CreatedAt = now
            });

        await _context.SaveChangesAsync(ct);

        await transaction.CommitAsync(ct);
    }

    public async Task<SessionStatusDto?> GetStatusAsync(
        Guid sessionId,
        string userId,
        CancellationToken ct = default)
    {
        var timeout = await GetTimeoutAsync(ct);

        var session = await _context.UserSessions
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == sessionId
                    && x.UserId == userId,
                ct);

        if (session is null
            || session.RevokedAt != null)
        {
            return null;
        }

        var now = DateTime.UtcNow;

        var policyExpiry =
            session.LastActivityAt.AddMinutes(timeout);

        var effectiveExpiry =
            policyExpiry < session.ExpiresAt
                ? policyExpiry
                : session.ExpiresAt;

        if (effectiveExpiry <= now)
        {
            var cutoff = now.AddMinutes(-timeout);

            await _context.UserSessions
                .Where(x =>
                    x.Id == sessionId
                    && x.UserId == userId
                    && x.RevokedAt == null
                    &&
                    (
                        x.ExpiresAt <= now
                        || x.LastActivityAt <= cutoff
                    ))
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        x => x.RevokedAt,
                        (DateTime?)now),
                    ct);

            return null;
        }

        return new SessionStatusDto(
            TimeoutMinutes: timeout,
            LastActivityAt: session.LastActivityAt,
            ExpiresAt: effectiveExpiry,
            ServerTime: now);
    }

    public async Task<SessionStatusDto?> RecordActivityAsync(
        Guid sessionId,
        string userId,
        CancellationToken ct = default)
    {
        var timeout = await GetTimeoutAsync(ct);

        var now = DateTime.UtcNow;

        var cutoff = now.AddMinutes(-timeout);

        var newExpiry = now.AddMinutes(timeout);

        await _context.UserSessions

            .Where(x =>
                x.Id == sessionId
                && x.UserId == userId
                && x.RevokedAt == null
                && x.ExpiresAt > now
                && x.LastActivityAt > cutoff
                && x.LastActivityAt < now)

            .ExecuteUpdateAsync(
                setters => setters

                    .SetProperty(
                        x => x.LastActivityAt,
                        now)

                    .SetProperty(
                        x => x.ExpiresAt,
                        newExpiry),

                ct);

        return await GetStatusAsync(
            sessionId,
            userId,
            ct);
    }

    public async Task RevokeAsync(
    Guid sessionId,
    string userId,
    CancellationToken ct = default)
        {
            await using var transaction =
                await _context.Database
                    .BeginTransactionAsync(ct);

            var now = DateTime.UtcNow;

            var affected = await _context.UserSessions
                .Where(x =>
                    x.Id == sessionId
                    && x.UserId == userId
                    && x.RevokedAt == null)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        x => x.RevokedAt,
                        (DateTime?)now),
                    ct);

            if (affected > 0)
            {
                var user = await _context.Users
                    .AsNoTracking()
                    .SingleAsync(
                        x => x.Id == userId,
                        ct);

                _context.AuditLogs.Add(
                    new AuditLog
                    {
                        ActorId = user.Id,

                        ZoneId = user.ZoneId,

                        Action = "Logout",

                        ResourceType = "Authentication",

                        ResourceId = user.Id,

                        Description = "User signed out successfully.",

                        Result = "Success",

                        CreatedAt = now
                    });

                await _context.SaveChangesAsync(ct);
            }

            await transaction.CommitAsync(ct);
        }
}