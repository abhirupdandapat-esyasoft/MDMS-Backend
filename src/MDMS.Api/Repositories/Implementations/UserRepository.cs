using MDMS.Api.Data;
using MDMS.Api.Models;
using MDMS.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Repositories.Implementations;

public class UserRepository
    : Repository<User>, IUserRepository
{
    public UserRepository(
        ApplicationDbContext context)
        : base(context)
    {
    }

    public async Task<User?> FindByEmailAsync(
        string email,
        bool tracking = false,
        CancellationToken ct = default)
    {
        var normalizedEmail =
            email.Trim().ToLowerInvariant();

        return await Query(tracking)
            .FirstOrDefaultAsync(
                x => x.Email == normalizedEmail,
                ct);
    }

    public async Task<bool> EmailExistsAsync(
        string email,
        CancellationToken ct = default)
    {
        var normalizedEmail =
            email.Trim().ToLowerInvariant();

        return await Query()
            .AnyAsync(
                x => x.Email == normalizedEmail,
                ct);
    }

    public IQueryable<User> QueryByZone(
        string zoneId,
        bool tracking = false)
    {
        return Query(tracking)
            .Where(x => x.ZoneId == zoneId);
    }
}