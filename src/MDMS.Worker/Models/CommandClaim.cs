using MDMS.Contracts.Commands;

namespace MDMS.Worker.Models;

public sealed record CommandClaim(
    string CommandId,
    string BulkRequestId,
    string MeterId,
    MeterCommandType CommandType,
    string ProcessingToken,
    int AttemptCount);
