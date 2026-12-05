using MDMS.Api.DTOs.Analytics;

namespace MDMS.Api.Services.Interfaces;

public interface IHeatmapService
{
    Task<HeatmapResult> GetAsync(
        string? range,
        int? year,
        int? month,
        CancellationToken ct = default);
}