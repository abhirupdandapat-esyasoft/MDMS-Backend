using System.Text.Json;

using MDMS.Api.Authorization;
using MDMS.Api.Data;
using MDMS.Api.DTOs.Permissions;
using MDMS.Api.Enums;
using MDMS.Api.Models;
using MDMS.Api.Services.Implementations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/permissions")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class PermissionsController
    : ControllerBase
{
    private readonly ApplicationDbContext _context;

    private readonly PermissionService _permissions;

    private const long UpdateLockKey =
        73120020001L;

    public PermissionsController(
        ApplicationDbContext context,
        PermissionService permissions)
    {
        _context = context;
        _permissions = permissions;
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetMyPermissions(
        CancellationToken ct)
    {
        var role = PermissionCatalog.ParseRole(
            User.FindFirst(
                AuthClaims.Role)?.Value);

        if (role is null)
        {
            return Forbid();
        }

        var permissions = await _permissions
            .GetAllowedAsync(
                role.Value,
                ct);

        return Ok(new
        {
            Permissions = permissions
        });
    }

    [HttpGet("matrix")]
    [Authorize(
        Policy = AuthPolicies.EnterpriseOnly)]
    public async Task<IActionResult> GetMatrix(
        CancellationToken ct)
    {
        var configured = await _context
            .RolePermissions
            .AsNoTracking()
            .ToListAsync(ct);

        var values = configured.ToDictionary(
            x => (x.Role, x.PermissionKey),
            x => x.IsAllowed);

        bool? GetValue(
            UserRole role,
            PermissionDefinition definition)
        {
            if (!definition.EligibleRoles
                .Contains(role))
            {
                return null;
            }

            return values.TryGetValue(
                (role, definition.Key),
                out var allowed)
                    ? allowed
                    : true;
        }

        var rows = PermissionCatalog.All
            .Select(definition =>
                new PermissionMatrixRow(
                    definition.Key,

                    definition.Label,

                    definition.Category,

                    GetValue(
                        UserRole.EndUser,
                        definition),

                    GetValue(
                        UserRole.ZoneAdmin,
                        definition),

                    true))
            .ToArray();

        return Ok(rows);
    }

    [HttpPut("matrix")]
    [Authorize(
        Policy = AuthPolicies.EnterpriseOnly)]
    public async Task<IActionResult> UpdateMatrix(
        UpdatePermissionsRequest request,
        CancellationToken ct)
    {
        var role = PermissionCatalog.ParseRole(
            request.Role);

        if (role is null ||
            role == UserRole.EnterpriseAdmin)
        {
            return BadRequest(new
            {
                Message =
                    "Only customer and zone permissions " +
                    "can be modified."
            });
        }

        if (request.Changes is null ||
            request.Changes.Count == 0 ||
            request.Changes.Count >
                PermissionCatalog.All.Length)
        {
            return BadRequest(new
            {
                Message = "Invalid permission changes."
            });
        }

        if (request.Changes
            .Select(x => x.Key)
            .Distinct(StringComparer.Ordinal)
            .Count() != request.Changes.Count)
        {
            return BadRequest(new
            {
                Message =
                    "Duplicate permission keys."
            });
        }

        foreach (var change in request.Changes)
        {
            if (!PermissionCatalog.IsEligible(
                role.Value,
                change.Key))
            {
                return BadRequest(new
                {
                    Message =
                        $"Permission {change.Key} " +
                        "is not available to this role."
                });
            }
        }

        var actorId = User.FindFirst(
            AuthClaims.UserId)?.Value;

        if (string.IsNullOrWhiteSpace(actorId))
        {
            return Forbid();
        }

        await using var transaction =
            await _context.Database
                .BeginTransactionAsync(ct);

        await _context.Database
            .ExecuteSqlInterpolatedAsync(
                $"""
                SELECT pg_advisory_xact_lock(
                    {UpdateLockKey})
                """,
                ct);

        var keys = request.Changes
            .Select(x => x.Key)
            .ToArray();

        var existing = await _context
            .RolePermissions
            .Where(x =>
                x.Role == role.Value &&
                keys.Contains(x.PermissionKey))
            .ToDictionaryAsync(
                x => x.PermissionKey,
                ct);

        var oldValues =
            new Dictionary<string, bool>();

        var newValues =
            new Dictionary<string, bool>();

        var now = DateTime.UtcNow;

        foreach (var change in request.Changes)
        {
            existing.TryGetValue(
                change.Key,
                out var entry);

            var previous =
                entry?.IsAllowed ?? true;

            if (previous == change.IsAllowed)
            {
                continue;
            }

            oldValues[change.Key] = previous;

            newValues[change.Key] =
                change.IsAllowed;

            if (entry is null)
            {
                entry = new RolePermission
                {
                    Role = role.Value,

                    PermissionKey = change.Key
                };

                _context.RolePermissions.Add(
                    entry);
            }

            entry.IsAllowed = change.IsAllowed;

            entry.UpdatedById = actorId;

            entry.UpdatedAt = now;
        }

        if (newValues.Count > 0)
        {
            _context.AuditLogs.Add(
                new AuditLog
                {
                    ActorId = actorId,

                    Action = "UpdatePermissions",

                    ResourceType = "RolePermission",

                    ResourceId = request.Role,

                    Description =
                        $"Updated {newValues.Count} " +
                        $"permissions for {request.Role}.",

                    Result = "Success",

                    OldValues =
                        JsonSerializer.Serialize(
                            oldValues),

                    NewValues =
                        JsonSerializer.Serialize(
                            newValues),

                    CreatedAt = now
                });

            await _context.SaveChangesAsync(ct);
        }

        await transaction.CommitAsync(ct);

        return Ok(new
        {
            Message = "Permissions updated.",

            ChangedCount = newValues.Count
        });
    }
}