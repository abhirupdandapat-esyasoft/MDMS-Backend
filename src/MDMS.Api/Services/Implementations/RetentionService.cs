using MDMS.Api.Common.Retention;
using MDMS.Api.Configuration;
using MDMS.Api.Data;
using MDMS.Api.Models;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MDMS.Api.Services.Implementations;

public sealed class RetentionService
{
    private readonly ApplicationDbContext _context;

    private readonly RetentionOptions _options;

    private const long LockKey = 73120019001L;

    public RetentionService(
        ApplicationDbContext context,
        IOptions<RetentionOptions> options)
    {
        _context = context;
        _options = options.Value;
    }

    public async Task<RetentionResult> RunAsync(
        CancellationToken ct = default)
    {
        await _context.Database.OpenConnectionAsync(ct);

        var acquired = false;

        try
        {
            acquired = await _context.Database
                .SqlQuery<bool>(
                    $"""
                    SELECT pg_try_advisory_lock({LockKey})
                    AS "Value"
                    """)
                .SingleAsync(ct);

            if (!acquired)
            {
                return new RetentionResult(
                    false,
                    _options.DryRun,
                    DateTime.UtcNow,
                    DateTime.UtcNow,
                    0, 0, 0, 0);
            }

            var settings = await _context
                .EnterpriseSettings
                .AsNoTracking()
                .SingleAsync(
                    x => x.Id == 1,
                    ct);

            var now = DateTime.UtcNow;

            var dataCutoff = RetentionPolicy.GetCutoff(
                now,
                settings.DataRetentionMonths);

            var auditCutoff = RetentionPolicy.GetCutoff(
                now,
                settings.AuditRetentionMonths);

            var indiaNow = now.AddMinutes(330);

            var previousMonthStart = new DateTime(
                indiaNow.Year,
                indiaNow.Month,
                1,
                0, 0, 0,
                DateTimeKind.Utc)
                .AddMonths(-1)
                .AddMinutes(-330);

            var safeCutoff =
                dataCutoff < previousMonthStart
                    ? dataCutoff
                    : previousMonthStart;

            var readings =
                GetEligibleReadings(safeCutoff);

            var audits = _context.AuditLogs
                .Where(x => x.CreatedAt < auditCutoff);

            var eligibleReadings =
                await readings.LongCountAsync(ct);

            var eligibleAudits =
                await audits.LongCountAsync(ct);

            var deletedReadings = 0;

            var deletedAudits = 0;

            if (!_options.DryRun)
            {
                deletedReadings =
                    await DeleteReadingsAsync(
                        safeCutoff,
                        ct);

                deletedAudits =
                    await DeleteAuditsAsync(
                        auditCutoff,
                        ct);

                if (deletedReadings > 0
                    || deletedAudits > 0)
                {
                    _context.AuditLogs.Add(
                        new AuditLog
                        {
                            ActorId = null,

                            Action = "RetentionCleanup",

                            ResourceType = "EnterprisePolicy",

                            ResourceId = "1",

                            Description =
                                $"Deleted {deletedReadings} " +
                                "expired meter readings and " +
                                $"{deletedAudits} expired audit logs.",

                            Result = "Success",

                            CreatedAt = DateTime.UtcNow
                        });

                    await _context.SaveChangesAsync(ct);
                }
            }

            return new RetentionResult(
                true,
                _options.DryRun,
                safeCutoff,
                auditCutoff,
                eligibleReadings,
                eligibleAudits,
                deletedReadings,
                deletedAudits);
        }
        finally
        {
            try
            {
                if (acquired)
                {
                    using var timeout =
                        new CancellationTokenSource(
                            TimeSpan.FromSeconds(5));

                    await _context.Database
                        .SqlQuery<bool>(
                            $"""
                            SELECT pg_advisory_unlock({LockKey})
                            AS "Value"
                            """)
                        .SingleAsync(timeout.Token);
                }
            }
            finally
            {
                await _context.Database
                    .CloseConnectionAsync();
            }
        }
    }

    private IQueryable<MeterReading> GetEligibleReadings(
        DateTime cutoff)
    {
        return _context.MeterReadings
            .Where(reading =>
                reading.Timestamp < cutoff

                && _context.Bills.Any(bill =>
                    bill.MeterId == reading.MeterId

                    && bill.PeriodStart ==
                        new DateOnly(
                            reading.Timestamp
                                .AddMinutes(330).Year,
                            reading.Timestamp
                                .AddMinutes(330).Month,
                            1))

                && (
                    reading.CumulativeReading == null

                    || _context.MeterReadings.Any(newer =>
                        newer.MeterId == reading.MeterId

                        && newer.Timestamp < cutoff

                        && newer.Timestamp >
                            reading.Timestamp

                        && newer.CumulativeReading != null)
                ));
    }

    private async Task<int> DeleteReadingsAsync(
        DateTime cutoff,
        CancellationToken ct)
    {
        var total = 0;

        for (var batch = 0;
            batch < _options.MaxBatchesPerRun;
            batch++)
        {
            var ids = await GetEligibleReadings(cutoff)
                .OrderBy(x => x.Timestamp)
                .ThenBy(x => x.Id)
                .Select(x => x.Id)
                .Take(_options.BatchSize)
                .ToListAsync(ct);

            if (ids.Count == 0)
            {
                break;
            }

            var deleted =
                await GetEligibleReadings(cutoff)
                    .Where(x => ids.Contains(x.Id))
                    .ExecuteDeleteAsync(ct);

            total += deleted;

            if (deleted == 0)
            {
                break;
            }
        }

        return total;
    }

    private async Task<int> DeleteAuditsAsync(
        DateTime cutoff,
        CancellationToken ct)
    {
        var total = 0;

        for (var batch = 0;
            batch < _options.MaxBatchesPerRun;
            batch++)
        {
            var ids = await _context.AuditLogs
                .Where(x => x.CreatedAt < cutoff)
                .OrderBy(x => x.CreatedAt)
                .ThenBy(x => x.Id)
                .Select(x => x.Id)
                .Take(_options.BatchSize)
                .ToListAsync(ct);

            if (ids.Count == 0)
            {
                break;
            }

            var deleted = await _context.AuditLogs
                .Where(x =>
                    ids.Contains(x.Id)
                    && x.CreatedAt < cutoff)
                .ExecuteDeleteAsync(ct);

            total += deleted;

            if (deleted == 0)
            {
                break;
            }
        }

        return total;
    }
}