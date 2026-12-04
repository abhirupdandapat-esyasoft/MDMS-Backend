using MDMS.Api.DTOs.Meters;

namespace MDMS.Api.Services.Interfaces;

public interface IBulkMeterService
{
    Task<BulkDeactivateResult> DeactivateAsync(
        BulkDeactivateRequest request,
        CancellationToken ct = default);
}