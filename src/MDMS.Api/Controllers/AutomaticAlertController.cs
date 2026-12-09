using MDMS.Api.Authorization;
using MDMS.Api.Configuration;
using MDMS.Api.Services.Interfaces;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace MDMS.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthPolicies.EnterpriseOnly)]
[Route("api/alert-engine")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class AutomaticAlertController
    : ControllerBase
{
    private readonly IAutomaticAlertService _service;

    private readonly AlertEngineOptions _options;

    public AutomaticAlertController(
        IAutomaticAlertService service,
        IOptions<AlertEngineOptions> options)
    {
        _service = service;

        _options = options.Value;
    }

    [HttpGet("status")]
    public IActionResult GetStatus()
    {
        return Ok(new
        {
            enabled = _options.Enabled,

            evaluationIntervalSeconds =
                _options.EvaluationIntervalSeconds,

            consumptionWindowHours =
                _options.ConsumptionWindowHours,

            minimumHistoryHours =
                _options.MinimumHistoryHours,

            frequencyWindowSeconds =
                _options.FrequencyWindowSeconds,

            batchSize = _options.BatchSize,

            criticalConsumptionMultiplier =
                _options.CriticalConsumptionMultiplier
        });
    }

    [HttpPost("evaluate")]
    public async Task<IActionResult> Evaluate(
        CancellationToken cancellationToken)
    {
        if (!_options.Enabled)
        {
            return Conflict(new
            {
                message =
                    "The automatic alert engine is disabled."
            });
        }

        var result = await _service.EvaluateAsync(
            cancellationToken);

        if (result.Skipped)
        {
            return Conflict(new
            {
                message =
                    "An alert evaluation is already running."
            });
        }

        return Ok(result);
    }
}