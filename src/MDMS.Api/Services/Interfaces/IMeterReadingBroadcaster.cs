using MDMS.Api.DTOs.LiveReadings;

namespace MDMS.Api.Services.Interfaces;

public interface IMeterReadingBroadcaster
{
    Task BroadcastAsync(
        IReadOnlyCollection<LiveMeterReadingEnvelope> readings,
        CancellationToken cancellationToken = default);
}