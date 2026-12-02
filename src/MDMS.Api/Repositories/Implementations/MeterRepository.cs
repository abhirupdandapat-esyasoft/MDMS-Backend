using MDMS.Api.Data;
using MDMS.Api.Models;
using MDMS.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Repositories.Implementations;

public class MeterRepository
    : Repository<Meter>, IMeterRepository
{
    public MeterRepository(
        ApplicationDbContext context)
        : base(context)
    {
    }

    public IQueryable<Meter> QueryWithDetails(
        bool tracking = false)
    {
        return Query(tracking)
            .Include(x => x.Owner)
            .Include(x => x.Zone);
    }

    public IQueryable<Meter> QueryByZone(
        string zoneId,
        bool tracking = false)
    {
        return QueryWithDetails(tracking)
            .Where(x => x.ZoneId == zoneId);
    }

    public IQueryable<Meter> QueryByOwner(
        string ownerId,
        bool tracking = false)
    {
        return QueryWithDetails(tracking)
            .Where(x => x.OwnerId == ownerId);
    }

    public async Task<bool> MeterNumberExistsAsync(
        string meterNumber,
        CancellationToken ct = default)
    {
        return await Query()
            .AnyAsync(
                x => x.MeterNumber == meterNumber,
                ct);
    }
}