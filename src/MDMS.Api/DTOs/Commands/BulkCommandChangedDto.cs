namespace MDMS.Api.DTOs.Commands;

public sealed record BulkCommandChangedDto(
    string RequestId,
    int TotalCommands,
    int Pending,
    int Queued,
    int Processing,
    int Succeeded,
    int Failed,
    DateTime ChangedAt);
