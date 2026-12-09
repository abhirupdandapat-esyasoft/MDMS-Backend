using MDMS.Contracts.Commands;

namespace MDMS.Api.Services.Interfaces;

public interface IMeterCommandPublisher
{
    Task PublishAsync(
        MeterCommandMessage message,
        CancellationToken cancellationToken = default);
}
