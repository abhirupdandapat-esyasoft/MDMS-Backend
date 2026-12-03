using MDMS.Api.Services.Implementations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/portal")]
public sealed class PhaseOnePreviewController(PhaseOnePreviewService reads) : ControllerBase
{
    [HttpGet("{resource}/{id?}")]
    public async Task<IActionResult> Get(string resource, string? id, CancellationToken ct)
        => Ok(await reads.ReadAsync(resource, id, Request.Query, ct));
}
