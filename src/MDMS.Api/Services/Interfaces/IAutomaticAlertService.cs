using MDMS.Api.DTOs.Alerts;

namespace MDMS.Api.Services.Interfaces;

public interface IAutomaticAlertService
{
    Task<AlertEvaluationResult> EvaluateAsync(
        CancellationToken cancellationToken = default);
}