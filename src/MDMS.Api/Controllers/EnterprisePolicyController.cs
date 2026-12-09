using MDMS.Api.Data;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/policies")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class EnterprisePolicyController
    : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public EnterprisePolicyController(
        ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet("display")]
    public async Task<IActionResult> GetDisplayPolicy(
        CancellationToken ct)
    {
        var settings = await _context
            .EnterpriseSettings
            .AsNoTracking()
            .Where(x => x.Id == 1)
            .Select(x => new
            {
                Language = x.DefaultLanguage,
                Timezone = x.TimeZone,
                Currency = x.Currency
            })
            .SingleOrDefaultAsync(ct);

        if (settings is null)
        {
            return NotFound();
        }

        return Ok(settings);
    }
}