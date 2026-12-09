using MDMS.Api.DTOs.Commands;

namespace MDMS.Api.Services.Interfaces;

public interface IBulkCommandService
{
    Task<BulkCommandAcceptedDto> CreateAsync(
        CreateBulkCommandDto request,
        string idempotencyKey,
        CancellationToken cancellationToken);

    Task<BulkCommandPageDto> GetHistoryAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<BulkCommandDetailsDto?> GetDetailsAsync(
        string requestId,
        CancellationToken cancellationToken);
}
