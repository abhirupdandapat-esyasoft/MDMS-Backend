using MDMS.Api.Authorization;
using MDMS.Api.Data;
using MDMS.Api.Enums;

using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Services.Implementations;

public sealed class PermissionService
{
    private readonly ApplicationDbContext _context;

    public PermissionService(
        ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<bool> IsAllowedAsync(
        UserRole role,
        string permission,
        CancellationToken ct = default)
    {
        if (PermissionCatalog.Find(permission) is null)
        {
            return false;
        }

        if (role == UserRole.EnterpriseAdmin)
        {
            return true;
        }

        if (!PermissionCatalog.IsEligible(
            role,
            permission))
        {
            return false;
        }

        var configuredValue = await _context
            .RolePermissions
            .AsNoTracking()
            .Where(x =>
                x.Role == role &&
                x.PermissionKey == permission)
            .Select(x => (bool?)x.IsAllowed)
            .SingleOrDefaultAsync(ct);

        return configuredValue ?? true;
    }

    public async Task<string[]> GetAllowedAsync(
        UserRole role,
        CancellationToken ct = default)
    {
        if (role == UserRole.EnterpriseAdmin)
        {
            return PermissionCatalog.All
                .Select(x => x.Key)
                .ToArray();
        }

        var configured = await _context
            .RolePermissions
            .AsNoTracking()
            .Where(x => x.Role == role)
            .ToDictionaryAsync(
                x => x.PermissionKey,
                x => x.IsAllowed,
                ct);

        return PermissionCatalog.All
            .Where(x =>
                x.EligibleRoles.Contains(role)

                && (
                    !configured.TryGetValue(
                        x.Key,
                        out var allowed)
                    || allowed
                ))
            .Select(x => x.Key)
            .ToArray();
    }
}