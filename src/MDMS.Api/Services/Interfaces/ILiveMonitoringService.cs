using MDMS.Api.DTOs.LiveReadings;

namespace MDMS.Api.Services.Interfaces;

public interface ILiveMonitoringService
{
    Task<IReadOnlyList<LiveMeterOptionDto>>
        GetMetersAsync(
            string? search,
            CancellationToken cancellationToken = default);

    Task<LiveMonitoringResponse?>
        GetRecentReadingsAsync(
            string meterId,
            int minutes,
            int limit,
            CancellationToken cancellationToken = default);
}