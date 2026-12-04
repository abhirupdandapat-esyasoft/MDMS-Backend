using MDMS.Api.DTOs.Analytics;

namespace MDMS.Api.Services.Interfaces;

public interface IConsumptionService
{
    Task<ConsumptionResult> GetAsync(
        ConsumptionRequest request,
        CancellationToken ct = default);
}