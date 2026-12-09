using MDMS.Contracts.Commands;
using MDMS.Worker.Models;

namespace MDMS.Worker.Services;

public interface IMeterCommandExecutor
{
    Task<CommandExecutionResult> ExecuteAsync(
        string meterId,
        MeterCommandType commandType,
        CancellationToken cancellationToken);
}
