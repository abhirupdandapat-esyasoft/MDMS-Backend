
using System.Globalization;
using System.Text.Json;

using MDMS.Api.Common.Billing;
using MDMS.Api.Configuration;
using MDMS.Api.Data;
using MDMS.Api.DTOs.Billing;
using MDMS.Api.Enums;
using MDMS.Api.Models;
using MDMS.Api.Services.Interfaces;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MDMS.Api.Services.Implementations;

public sealed class BillingAutomationService
    : IBillingAutomationService
{
    private readonly ApplicationDbContext _context;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly BillingAutomationOptions _options;
    private readonly ILogger<BillingAutomationService> _logger;

    public BillingAutomationService(
        ApplicationDbContext context,
        IServiceScopeFactory scopeFactory,
        IOptions<BillingAutomationOptions> options,
        ILogger<BillingAutomationService> logger)
    {
        _context = context;
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<BillingAutomationResultDto> RunAsync(
        CancellationToken ct = default)
    {
        var today = BillingPeriod.Today();

        var executed = 0;
        var skipped = 0;
        var failed = 0;

        var months = BillingAutomationPolicy
            .GetCompletedMonths(
                today,
                _options.CatchUpMonths);

        foreach (var month in months)
        {
            ct.ThrowIfCancellationRequested();

            try
            {
                var status = await RunMonthlyJobAsync(
                    month,
                    ct);

                switch (status)
                {
                    case ScheduledJobStatus.Completed:
                        executed++;
                        break;

                    case null:
                        skipped++;
                        break;

                    default:
                        failed++;
                        break;
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _context.ChangeTracker.Clear();

                failed++;

                _logger.LogError(
                    ex,
                    "Monthly billing job failed for {Month}",
                    month);
            }
        }

        var overdue = await ProcessOverdueAsync(ct);

        var reminders = await CreateDueRemindersAsync(ct);

        return new BillingAutomationResultDto(
            today,
            executed,
            skipped,
            failed,
            overdue,
            reminders);
    }

    private async Task<ScheduledJobStatus?> RunMonthlyJobAsync(
        DateOnly month,
        CancellationToken ct)
    {
        var executionKey = month.ToString(
            "yyyy-MM",
            CultureInfo.InvariantCulture);

        const string jobName = "MonthlyBillGeneration";

        await using var transaction =
            await _context.Database
                .BeginTransactionAsync(ct);

        await _context.Database
            .ExecuteSqlInterpolatedAsync(
                $"""
                SELECT pg_advisory_xact_lock(
                    29003,
                    {month.Year * 100 + month.Month}
                )
                """,
                ct);

        var job = await _context.ScheduledJobExecutions
            .SingleOrDefaultAsync(
                x => x.JobName == jobName
                    && x.ExecutionKey == executionKey,
                ct);

        var now = DateTime.UtcNow;

        if (job?.Status == ScheduledJobStatus.Completed)
        {
            await transaction.CommitAsync(ct);

            _context.ChangeTracker.Clear();

            return null;
        }

        if (job?.Status == ScheduledJobStatus.Failed
            && job.CompletedAt.HasValue
            && job.CompletedAt.Value.AddMinutes(
                _options.RetryIntervalMinutes) > now)
        {
            await transaction.CommitAsync(ct);

            _context.ChangeTracker.Clear();

            return null;
        }

        if (job is null)
        {
            job = new ScheduledJobExecution
            {
                JobName = jobName,
                ExecutionKey = executionKey
            };

            _context.ScheduledJobExecutions.Add(job);
        }

        job.Status = ScheduledJobStatus.Running;
        job.StartedAt = now;
        job.CompletedAt = null;
        job.ErrorMessage = null;

        await _context.SaveChangesAsync(ct);

        try
        {
            await using var scope =
                _scopeFactory.CreateAsyncScope();

            var generator = scope.ServiceProvider
                .GetRequiredService<IBillGenerationService>();

            var result = await generator.GenerateAsync(
                month.Year,
                month.Month,
                actorId: null,
                ct: ct);

            job.Status = result.Failed == 0
                ? ScheduledJobStatus.Completed
                : ScheduledJobStatus.Failed;

            job.ErrorMessage = result.Failed == 0
                ? null
                : $"{result.Failed} meters failed generation.";

            job.CompletedAt = DateTime.UtcNow;

            _logger.LogInformation(
                "Monthly billing {Month}: " +
                "Generated={Generated}, Skipped={Skipped}, " +
                "Failed={Failed}",
                executionKey,
                result.Generated,
                result.Skipped,
                result.Failed);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            job.Status = ScheduledJobStatus.Failed;

            job.CompletedAt = DateTime.UtcNow;

            job.ErrorMessage =
                "Monthly generation failed. Check server logs.";

            _logger.LogError(
                ex,
                "Monthly billing execution failed.");
        }

        await _context.SaveChangesAsync(ct);

        await transaction.CommitAsync(ct);

        var finalStatus = job.Status;

        _context.ChangeTracker.Clear();

        return finalStatus;
    }

    public async Task<OverdueProcessingResultDto>
        ProcessOverdueAsync(
            CancellationToken ct = default)
    {
        var today = BillingPeriod.Today();

        var billIds = await _context.Bills
            .AsNoTracking()
            .Where(x =>
                x.Status == BillStatus.Pending
                && x.DueDate < today
                && x.LateFeeAppliedAt == null
                && x.LateFee == 0m
                && x.TariffVersion == OfficialTariff.Version)
            .Select(x => x.Id)
            .ToListAsync(ct);

        var processed = 0;
        var skipped = 0;
        var failed = 0;

        foreach (var billId in billIds)
        {
            ct.ThrowIfCancellationRequested();

            try
            {
                var applied = await ApplyLateFeeAsync(
                    billId,
                    today,
                    ct);

                if (applied)
                {
                    processed++;
                }
                else
                {
                    skipped++;
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _context.ChangeTracker.Clear();

                failed++;

                _logger.LogError(
                    ex,
                    "Overdue processing failed for bill {BillId}",
                    billId);
            }
        }

        return new OverdueProcessingResultDto(
            today,
            processed,
            skipped,
            failed,
            processed * OfficialTariff.LateFee);
    }

    private async Task<bool> ApplyLateFeeAsync(
        string billId,
        DateOnly today,
        CancellationToken ct)
    {
        await using var transaction =
            await _context.Database
                .BeginTransactionAsync(ct);

        var bill = await _context.Bills
            .FromSqlInterpolated(
                $"""
                SELECT *
                FROM bills
                WHERE "Id" = {billId}
                FOR UPDATE
                """)
            .SingleOrDefaultAsync(ct);

        if (bill is null
            || bill.TariffVersion != OfficialTariff.Version
            || !BillingAutomationPolicy.ShouldApplyLateFee(
                bill.Status,
                bill.DueDate,
                today,
                bill.LateFeeAppliedAt,
                bill.LateFee))
        {
            await transaction.CommitAsync(ct);

            _context.ChangeTracker.Clear();

            return false;
        }

        var lastDay = await _context.BillDays
            .Where(x => x.BillId == bill.Id)
            .OrderByDescending(x => x.Date)
            .FirstOrDefaultAsync(ct);

        if (lastDay is null)
        {
            throw new InvalidOperationException(
                "Bill has no daily breakdown.");
        }

        var oldAmount = bill.Amount;

        var now = DateTime.UtcNow;

        bill.Status = BillStatus.Overdue;

        bill.LateFee = OfficialTariff.LateFee;

        bill.LateFeeAppliedAt = now;

        bill.Amount = BillingMoney.Round(
            (bill.EnergyCharge ?? 0m)
            + (bill.FixedCharge ?? 0m)
            + (bill.TaxAmount ?? 0m)
            + bill.LateFee);

        lastDay.LateFee += OfficialTariff.LateFee;

        lastDay.Cost += OfficialTariff.LateFee;

        _context.Notifications.Add(
            new Notification
            {
                UserId = bill.UserId,
                Title = "Electricity bill overdue",
                Message =
                    $"Bill {bill.BillNumber} is overdue. " +
                    $"A late fee of INR " +
                    $"{OfficialTariff.LateFee:F2} has been added. " +
                    $"Total payable: INR {bill.Amount:F2}.",
                Type = NotificationType.PaymentDue,
                ReferenceId = bill.Id,
                IsRead = false,
                CreatedAt = now
            });

        _context.AuditLogs.Add(
            new AuditLog
            {
                ActorId = null,
                ZoneId = bill.ZoneId,
                Action = "ApplyLateFee",
                ResourceType = "Bill",
                ResourceId = bill.Id,
                Description =
                    $"Late fee applied to {bill.BillNumber}.",
                Result = "Success",
                OldValues = JsonSerializer.Serialize(
                    new
                    {
                        Amount = oldAmount,
                        Status = "Pending",
                        LateFee = 0m
                    }),
                NewValues = JsonSerializer.Serialize(
                    new
                    {
                        bill.Amount,
                        bill.Status,
                        bill.LateFee,
                        bill.LateFeeAppliedAt
                    }),
                CreatedAt = now
            });

        await _context.SaveChangesAsync(ct);

        await transaction.CommitAsync(ct);

        _context.ChangeTracker.Clear();

        return true;
    }

    public async Task<int> CreateDueRemindersAsync(
        CancellationToken ct = default)
    {
        var today = BillingPeriod.Today();

        var reminderEnd = today.AddDays(
            _options.ReminderDaysBeforeDue);

        await using var transaction =
            await _context.Database
                .BeginTransactionAsync(ct);

        await _context.Database.ExecuteSqlRawAsync(
            "SELECT pg_advisory_xact_lock(29003, 0)",
            ct);

        var bills = await _context.Bills
            .AsNoTracking()
            .Where(x =>
                x.Status == BillStatus.Pending
                && x.DueDate >= today
                && x.DueDate <= reminderEnd)
            .Select(x => new
            {
                x.Id,
                x.UserId,
                x.BillNumber,
                x.Amount,
                x.DueDate
            })
            .ToListAsync(ct);

        var billIds = bills
            .Select(x => x.Id)
            .ToList();

        var existingReminderIds =
            await _context.Notifications
                .AsNoTracking()
                .Where(x =>
                    x.Type == NotificationType.PaymentDue
                    && x.Title == "Payment due reminder"
                    && x.ReferenceId != null
                    && billIds.Contains(x.ReferenceId))
                .Select(x => x.ReferenceId!)
                .ToListAsync(ct);

        var existing = existingReminderIds.ToHashSet();

        var created = 0;

        foreach (var bill in bills)
        {
            if (existing.Contains(bill.Id))
            {
                continue;
            }

            _context.Notifications.Add(
                new Notification
                {
                    UserId = bill.UserId,
                    Title = "Payment due reminder",
                    Message =
                        $"Bill {bill.BillNumber} for INR " +
                        $"{bill.Amount:F2} is due on " +
                        $"{bill.DueDate:dd MMM yyyy}. " +
                        "Please pay before the due date.",
                    Type = NotificationType.PaymentDue,
                    ReferenceId = bill.Id,
                    IsRead = false,
                    CreatedAt = DateTime.UtcNow
                });

            created++;
        }

        await _context.SaveChangesAsync(ct);

        await transaction.CommitAsync(ct);

        _context.ChangeTracker.Clear();

        return created;
    }
}




