namespace MDMS.Contracts.Commands;

public sealed record MeterCommandMessage(
    string MessageId,

    string CommandId,

    string BulkRequestId,

    string MeterId,

    MeterCommandType CommandType,

    DateTime CreatedAt,

    int SchemaVersion = 1);
