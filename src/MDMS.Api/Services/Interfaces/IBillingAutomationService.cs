using MDMS.Api.DTOs.Billing;

namespace MDMS.Api.Services.Interfaces;

public interface IBillingAutomationService
{
    Task<BillingAutomationResultDto> RunAsync(
        CancellationToken ct = default);

    Task<OverdueProcessingResultDto> ProcessOverdueAsync(
        CancellationToken ct = default);

    Task<int> CreateDueRemindersAsync(
        CancellationToken ct = default);
}