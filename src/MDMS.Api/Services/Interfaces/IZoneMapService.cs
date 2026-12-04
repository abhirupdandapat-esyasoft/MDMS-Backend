using MDMS.Api.DTOs.Analytics;

namespace MDMS.Api.Services.Interfaces;

public interface IZoneMapService
{
    Task<ZoneMapResult> GetAsync(
        string? month,
        CancellationToken ct = default);
}