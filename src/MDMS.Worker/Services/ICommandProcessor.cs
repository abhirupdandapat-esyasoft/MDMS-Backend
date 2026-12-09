using MDMS.Contracts.Commands;
using MDMS.Worker.Models;

namespace MDMS.Worker.Services;

public interface ICommandProcessor
{
    Task<CommandDeliveryOutcome> ProcessAsync(
        MeterCommandMessage message,
        CancellationToken cancellationToken);
}
