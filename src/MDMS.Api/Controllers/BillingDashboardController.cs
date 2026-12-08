
using MDMS.Api.Authorization;
using MDMS.Api.DTOs.Billing;
using MDMS.Api.Enums;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/billing")]
public sealed class BillingDashboardController
    : ControllerBase
{
    private readonly ReadAccessScope _scope;

    public BillingDashboardController(
        ReadAccessScope scope)
    {
        _scope = scope;
    }

    [HttpGet("summary")]
    public async Task<ActionResult<BillingSummaryDto>>
        GetSummary(
            [FromQuery] int? year,
            [FromQuery] int? month,
            CancellationToken ct)
    {
        var query = _scope.Bills()
            .AsNoTracking();

        if (year.HasValue != month.HasValue)
        {
            return BadRequest(
                "Provide both year and month.");
        }

        if (year.HasValue && month.HasValue)
        {
            if (year.Value < 2000
                || year.Value > 2100
                || month.Value < 1
                || month.Value > 12)
            {
                return BadRequest(
                    "Invalid billing month.");
            }

            var start = new DateOnly(
                year.Value,
                month.Value,
                1);

            var end = start.AddMonths(1);

            query = query.Where(x =>
                x.PeriodStart >= start
                && x.PeriodStart < end);
        }

        var summary = await query
            .GroupBy(x => 1)
            .Select(g => new BillingSummaryDto(
                g.Count(),

                g.Count(x =>
                    x.Status == BillStatus.Paid),

                g.Count(x =>
                    x.Status == BillStatus.Pending),

                g.Count(x =>
                    x.Status == BillStatus.Overdue),

                g.Sum(x => x.Amount),

                g.Sum(x =>
                    x.Status == BillStatus.Paid
                        ? x.Amount
                        : 0m),

                g.Sum(x =>
                    x.Status != BillStatus.Paid
                        ? x.Amount
                        : 0m),

                g.Sum(x =>
                    x.Status == BillStatus.Overdue
                        ? x.Amount
                        : 0m),

                g.Sum(x => x.LateFee),

                g.Sum(x => x.ConsumptionKwh)
            ))
            .SingleOrDefaultAsync(ct);

        return Ok(summary
            ?? new BillingSummaryDto(
                0, 0, 0, 0,
                0m, 0m, 0m,
                0m, 0m, 0m));
    }

    [HttpGet("bills/{billId}/financial-details")]
    public async Task<
        ActionResult<BillFinancialDetailsDto>>
        GetFinancialDetails(
            string billId,
            CancellationToken ct)
    {
        var bill = await _scope.Bills()
            .AsNoTracking()
            .Where(x => x.Id == billId)
            .Select(x => new BillFinancialDetailsDto(
                x.Id,
                x.BillNumber,
                x.TariffVersion,
                x.EnergyCharge,
                x.FixedCharge,
                x.TaxAmount,
                x.LateFee,
                x.Amount,
                x.LateFeeAppliedAt
            ))
            .SingleOrDefaultAsync(ct);

        if (bill is null)
        {
            return NotFound();
        }

        return Ok(bill);
    }

    [HttpGet("trend")]
    public async Task<
        ActionResult<IReadOnlyList<BillingTrendDto>>>
        GetTrend(CancellationToken ct)
    {
        var today = DateTime.UtcNow
            .AddHours(5.5);

        var currentMonth = new DateOnly(
            today.Year,
            today.Month,
            1);

        var start = currentMonth.AddMonths(-6);

        var rows = await _scope.Bills()
            .AsNoTracking()
            .Where(x =>
                x.PeriodStart >= start
                && x.PeriodStart < currentMonth)
            .GroupBy(x => new
            {
                x.PeriodStart.Year,
                x.PeriodStart.Month
            })
            .Select(g => new
            {
                g.Key.Year,
                g.Key.Month,

                Billed = g.Sum(x => x.Amount),

                Paid = g.Sum(x =>
                    x.Status == BillStatus.Paid
                        ? x.Amount
                        : 0m),

                Outstanding = g.Sum(x =>
                    x.Status != BillStatus.Paid
                        ? x.Amount
                        : 0m)
            })
            .ToListAsync(ct);

        var result = Enumerable
            .Range(0, 6)
            .Select(index =>
            {
                var date = start.AddMonths(index);

                var row = rows.FirstOrDefault(x =>
                    x.Year == date.Year
                    && x.Month == date.Month);

                return new BillingTrendDto(
                    date.ToString("yyyy-MM"),
                    row?.Billed ?? 0m,
                    row?.Paid ?? 0m,
                    row?.Outstanding ?? 0m
                );
            })
            .ToArray();

        return Ok(result);
    }
}
