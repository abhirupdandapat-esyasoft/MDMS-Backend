using MDMS.Api.DTOs.Alerts;

namespace MDMS.Api.Services.Interfaces;

public interface IAlertService
{
    Task<AlertLifecycleDetails> GetDetailsAsync(
        string id,
        CancellationToken ct = default);

    Task AcknowledgeAsync(
        string id,
        CancellationToken ct = default);

    Task ResolveAsync(
        string id,
        string note,
        CancellationToken ct = default);
}