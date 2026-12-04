using System.Data;
using MDMS.Api.Authorization;
using MDMS.Api.Common.Exceptions;
using MDMS.Api.Data;
using MDMS.Api.DTOs.Analytics;
using MDMS.Api.Enums;
using MDMS.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Services.Implementations;

public sealed class DashboardService
    : IDashboardService
{
    private readonly ReadAccessScope _scope;
    private readonly ApplicationDbContext _context;

    public DashboardService(
        ReadAccessScope scope,
        ApplicationDbContext context)
    {
        _scope = scope;
        _context = context;
    }

    public async Task<AdminDashboardStats> GetAdminStatsAsync(
        CancellationToken ct = default)
    {
        var actor = _scope.Actor;

        if (!actor.IsZoneAdmin &&
            !actor.IsEnterpriseAdmin)
        {
            throw new ForbiddenException(
                "Administrator access is required.");
        }

        var zones = await _scope.Zones()
            .GroupBy(x => x.IsActive)
            .Select(g => new
            {
                IsActive = g.Key,
                Count = g.Count()
            })
            .ToListAsync(ct);

        var meters = await _scope.Meters()
            .GroupBy(x => x.IsActive)
            .Select(g => new
            {
                IsActive = g.Key,
                Count = g.Count()
            })
            .ToListAsync(ct);

        var users = await _scope.Users()
            .GroupBy(x => new
            {
                x.Role,
                x.IsActive
            })
            .Select(g => new
            {
                g.Key.Role,
                g.Key.IsActive,
                Count = g.Count()
            })
            .ToListAsync(ct);

        var alerts = await _scope.Alerts()
            .GroupBy(x => new
            {
                x.Status,
                x.Severity
            })
            .Select(g => new
            {
                g.Key.Status,
                g.Key.Severity,
                Count = g.Count()
            })
            .ToListAsync(ct);

        return new AdminDashboardStats(
            zones.Sum(x => x.Count),

            zones.Where(x => x.IsActive)
                .Sum(x => x.Count),

            meters.Sum(x => x.Count),

            meters.Where(x => x.IsActive)
                .Sum(x => x.Count),

            users.Sum(x => x.Count),

            users.Where(x => x.IsActive)
                .Sum(x => x.Count),

            users.Where(
                x => x.Role == UserRole.EndUser)
                .Sum(x => x.Count),

            users.Where(
                x => x.Role == UserRole.EndUser
                    && x.IsActive)
                .Sum(x => x.Count),

            alerts.Where(
                x => x.Status == AlertStatus.Open)
                .Sum(x => x.Count),

            alerts.Where(
                x => x.Severity == AlertSeverity.Critical
                    && x.Status != AlertStatus.Resolved)
                .Sum(x => x.Count));
    }

    public async Task<CustomerDashboardStats> GetCustomerStatsAsync(
        string meterId,
        CancellationToken ct = default)
    {
        if (!_scope.Actor.IsCustomer)
        {
            throw new ForbiddenException(
                "Customer access is required.");
        }

        var allowed = await _scope.Meters()
            .AnyAsync(
                x => x.Id == meterId,
                ct);

        if (!allowed)
        {
            throw new NotFoundException(
                "Meter not found.");
        }

        var bills = _scope.Bills()
            .Where(x => x.MeterId == meterId);

        var latestBill = await bills
            .OrderByDescending(x => x.PeriodEnd)
            .ThenByDescending(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .Select(x => new BillSummaryItem(
                x.Id,
                x.ConsumptionKwh,
                x.Amount,
                x.PeriodStart,
                x.DueDate,
                x.PaidDate))
            .FirstOrDefaultAsync(ct);

        var outstanding = await bills
            .Where(x => x.Status != BillStatus.Paid)
            .SumAsync(
                x => (decimal?)x.Amount,
                ct) ?? 0m;

        var lastPayment = await bills
            .Where(x =>
                x.Status == BillStatus.Paid
                && x.PaidDate.HasValue)

            .OrderByDescending(x => x.PaidDate)
            .ThenByDescending(x => x.CreatedAt)
            .ThenBy(x => x.Id)

            .Select(x => new BillSummaryItem(
                x.Id,
                x.ConsumptionKwh,
                x.Amount,
                x.PeriodStart,
                x.DueDate,
                x.PaidDate))
            .FirstOrDefaultAsync(ct);

        return new CustomerDashboardStats(
            meterId,
            latestBill,
            outstanding,
            lastPayment);
    }

    public async Task<List<UserStatusSnapshot>> GetUserHistoryAsync(
        CancellationToken ct = default)
    {
        if (!_scope.Actor.IsEnterpriseAdmin)
        {
            throw new ForbiddenException(
                "Enterprise access is required.");
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.RepeatableRead,
                ct);

        var now = DateTime.UtcNow;

        int currentYear =
            now.AddMinutes(330).Year;

        var users = await _scope.Users()
            .Where(x => x.CreatedAt <= now)
            .Select(x => new
            {
                x.Id,
                x.CreatedAt,
                x.DeactivatedAt,
                x.IsActive
            })
            .ToListAsync(ct);

        var history = await _context.UserStatusHistory
            .AsNoTracking()
            .Where(x =>
                x.ChangedAt <= now
                && x.ChangedAt >= x.User.CreatedAt)
            .OrderBy(x => x.ChangedAt)
            .ThenBy(x => x.Id)
            .Select(x => new
            {
                x.UserId,
                x.IsActive,
                x.ChangedAt
            })
            .ToListAsync(ct);

        await transaction.CommitAsync(ct);

        var historyByUser =
            history.ToLookup(x => x.UserId);

        int firstYear = users.Count == 0
            ? currentYear
            : users.Min(
                x => x.CreatedAt.AddMinutes(330).Year);

        var result =
            new List<UserStatusSnapshot>();

        for (int year = currentYear;
             year >= firstYear;
             year--)
        {
            int active = 0;
            int deactivated = 0;

            if (year == currentYear)
            {
                active = users.Count(
                    x => x.IsActive);

                deactivated =
                    users.Count - active;
            }
            else
            {
                var cutoff = new DateTime(
                    year + 1,
                    1,
                    1,
                    0,
                    0,
                    0,
                    DateTimeKind.Utc)
                    .AddMinutes(-330);

                foreach (var user in users)
                {
                    if (user.CreatedAt >= cutoff)
                    {
                        continue;
                    }

                    var lastChange =
                        historyByUser[user.Id]
                            .LastOrDefault(
                                x => x.ChangedAt < cutoff);

                    bool isActive =
                        lastChange?.IsActive
                        ?? (
                            !user.DeactivatedAt.HasValue
                            || user.DeactivatedAt.Value
                                >= cutoff
                        );

                    if (isActive)
                    {
                        active++;
                    }
                    else
                    {
                        deactivated++;
                    }
                }
            }

            result.Add(new UserStatusSnapshot(
                $"STATUS-{year}",
                year,
                active,
                deactivated));
        }

        return result;
    }
}