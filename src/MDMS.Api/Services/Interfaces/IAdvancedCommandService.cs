using MDMS.Api.DTOs.Commands;

namespace MDMS.Api.Services.Interfaces;

public interface IAdvancedCommandService
{
    Task<BulkCommandAcceptedDto?> RetryAsync(
        string requestId,
        RetryBulkCommandDto dto,
        string idempotencyKey,
        CancellationToken cancellationToken = default);

    Task<CommandAnalyticsDto?> GetAnalyticsAsync(
        string requestId,
        CancellationToken cancellationToken = default);

    Task<CommandCsvResult?> ExportAsync(
        string requestId,
        CancellationToken cancellationToken = default);
}
