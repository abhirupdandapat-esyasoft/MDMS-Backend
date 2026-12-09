using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using MDMS.Contracts.Commands;

namespace MDMS.Api.DTOs.Commands;

public sealed class CreateBulkCommandDto
{
    [Required]
    [MinLength(1)]
    [MaxLength(500)]
    public List<string> MeterIds { get; set; } = [];

    [JsonConverter(typeof(JsonStringEnumConverter<MeterCommandType>))]
    public MeterCommandType CommandType { get; set; }
}

public sealed record BulkCommandAcceptedDto(
    string RequestId,
    string CommandType,
    string Status,
    int TotalCommands,
    DateTime CreatedAt,
    bool IsReplay,
    DateTime? StartedAt = null,
    DateTime? CompletedAt = null);

public sealed record BulkCommandSummaryDto(
    string RequestId,
    string CommandType,
    string Status,
    int TotalCommands,
    int PendingCommands,
    int SuccessfulCommands,
    int FailedCommands,
    DateTime CreatedAt,
    DateTime? StartedAt = null,
    DateTime? CompletedAt = null);

public sealed record MeterCommandResultDto(
    string CommandId,
    string MeterId,
    string MeterNumber,
    string CommandType,
    string Status,
    string? Result,
    string? ErrorMessage,
    DateTime CreatedAt,
    int AttemptCount = 0,
    DateTime? StartedAt = null,
    DateTime? CompletedAt = null,
    DateTime? LastAttemptAt = null,
    long? ExecutionDurationMs = null);

public sealed record BulkCommandDetailsDto(
    BulkCommandSummaryDto Summary,
    IReadOnlyList<MeterCommandResultDto> Commands);

public sealed record BulkCommandPageDto(
    IReadOnlyList<BulkCommandSummaryDto> Data,
    int Items,
    int Page,
    int PageSize,
    int Pages);
