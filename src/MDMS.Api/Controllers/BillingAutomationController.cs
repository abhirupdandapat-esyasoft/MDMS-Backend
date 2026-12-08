
using MDMS.Api.Authorization;
using MDMS.Api.DTOs.Billing;
using MDMS.Api.Services.Interfaces;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthPolicies.EnterpriseOnly)]
[Route("api/billing/automation")]
public sealed class BillingAutomationController
    : ControllerBase
{
    private readonly IBillingAutomationService _service;

    public BillingAutomationController(
        IBillingAutomationService service)
    {
        _service = service;
    }

    [HttpPost("run")]
    public async Task<ActionResult<BillingAutomationResultDto>>
        Run(CancellationToken ct)
    {
        var result = await _service.RunAsync(ct);

        return Ok(result);
    }

    [HttpPost("overdue")]
    public async Task<ActionResult<OverdueProcessingResultDto>>
        ProcessOverdue(CancellationToken ct)
    {
        var result = await _service.ProcessOverdueAsync(ct);

        return Ok(result);
    }

    [HttpPost("reminders")]
    public async Task<IActionResult> CreateReminders(
        CancellationToken ct)
    {
        var created = await _service
            .CreateDueRemindersAsync(ct);

        return Ok(new
        {
            remindersCreated = created
        });
    }
}
