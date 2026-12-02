using MDMS.Api.Models;

namespace MDMS.Api.Repositories.Interfaces;

public interface IMeterRepository : IRepository<Meter>
{
    IQueryable<Meter> QueryWithDetails(
        bool tracking = false);

    IQueryable<Meter> QueryByZone(
        string zoneId,
        bool tracking = false);

    IQueryable<Meter> QueryByOwner(
        string ownerId,
        bool tracking = false);

    Task<bool> MeterNumberExistsAsync(
        string meterNumber,
        CancellationToken ct = default);
}