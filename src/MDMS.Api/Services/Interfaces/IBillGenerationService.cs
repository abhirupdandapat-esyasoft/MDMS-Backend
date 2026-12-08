using MDMS.Api.DTOs.Billing;

namespace MDMS.Api.Services.Interfaces;

public interface IBillGenerationService
{
    Task<BillGenerationResultDto> GenerateAsync(
        int year,
        int month,
        string? actorId,
        CancellationToken ct = default);
}