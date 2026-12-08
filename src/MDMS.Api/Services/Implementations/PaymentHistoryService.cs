
using MDMS.Api.Authorization;
using MDMS.Api.Common.Exceptions;
using MDMS.Api.Data;
using MDMS.Api.DTOs.Payments;
using MDMS.Api.Enums;
using MDMS.Api.Models;
using MDMS.Api.Services.Interfaces;

using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Services.Implementations;

public sealed class PaymentHistoryService
    : IPaymentHistoryService
{
    private readonly ApplicationDbContext _db;
    private readonly ReadAccessScope _scope;

    public PaymentHistoryService(
        ApplicationDbContext db,
        ReadAccessScope scope)
    {
        _db = db;
        _scope = scope;
    }

    private IQueryable<Payment> CustomerPayments()
    {
        var actor = _scope.Actor;

        if (!actor.IsCustomer)
        {
            throw new PaymentOperationException(
                403, "Customer access required.");
        }

        return _db.Payments
            .AsNoTracking()
            .Where(x =>
                x.Bill.UserId == actor.UserId
                && x.Bill.ZoneId == actor.ZoneId
                && x.PaymentOrder.RequestedById
                    == actor.UserId);
    }

    private static IQueryable<Payment> EligibleReceipts(
        IQueryable<Payment> query)
    {
        return query.Where(x =>
            x.Status == PaymentStatus.Captured
            && x.SignatureVerified
            && x.SettlesBill
            && x.Bill.Status == BillStatus.Paid
            && x.ReceiptNumber != null
            && x.ReceiptNumber != ""
            && x.VerifiedAt != null
            && x.PaymentOrder.RazorpayOrderId != null
            && x.Amount == x.PaymentOrder.Amount
            && x.Amount == x.Bill.Amount);
    }

    public async Task<PaymentHistoryResponse>
        GetHistoryAsync(
            int page,
            int pageSize,
            string? status,
            string? method,
            DateOnly? from,
            DateOnly? to,
            CancellationToken ct = default)
    {
        if (page < 1
            || page > 100000
            || pageSize < 1
            || pageSize > 100)
        {
            throw new PaymentOperationException(
                400, "Invalid pagination parameters.");
        }

        if (from.HasValue
            && to.HasValue
            && from.Value > to.Value)
        {
            throw new PaymentOperationException(
                400, "Invalid date range.");
        }

        var query = CustomerPayments();

        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<PaymentStatus>(
                status, true, out var parsedStatus)
                || !Enum.IsDefined(parsedStatus))
            {
                throw new PaymentOperationException(
                    400, "Invalid payment status.");
            }

            query = query.Where(
                x => x.Status == parsedStatus);
        }

        if (!string.IsNullOrWhiteSpace(method))
        {
            if (!Enum.TryParse<PaymentMethod>(
                method, true, out var parsedMethod)
                || !Enum.IsDefined(parsedMethod))
            {
                throw new PaymentOperationException(
                    400, "Invalid payment method.");
            }

            query = query.Where(
                x => x.Method == parsedMethod);
        }

        // MDMS billing dates use Indian Standard Time.
        var offset = TimeSpan.FromMinutes(330);

        if (from.HasValue)
        {
            var start = new DateTimeOffset(
                from.Value.ToDateTime(TimeOnly.MinValue),
                offset).UtcDateTime;

            query = query.Where(
                x => x.CreatedAt >= start);
        }

        if (to.HasValue)
        {
            if (to.Value == DateOnly.MaxValue)
            {
                throw new PaymentOperationException(
                    400, "Invalid end date.");
            }

            var end = new DateTimeOffset(
                to.Value.AddDays(1)
                    .ToDateTime(TimeOnly.MinValue),
                offset).UtcDateTime;

            query = query.Where(
                x => x.CreatedAt < end);
        }

        var total = await query.CountAsync(ct);

        var payments = await query
            .Include(x => x.Bill)
            .Include(x => x.PaymentOrder)
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var data = payments
            .Select(MapHistory)
            .ToList();

        return new PaymentHistoryResponse(
            data,
            total,
            page,
            pageSize,
            (int)Math.Ceiling(
                total / (double)pageSize));
    }

    public async Task<PaymentHistoryItem?> GetByIdAsync(
        string paymentId,
        CancellationToken ct = default)
    {
        var payment = await CustomerPayments()
            .Include(x => x.Bill)
            .Include(x => x.PaymentOrder)
            .SingleOrDefaultAsync(
                x => x.Id == paymentId, ct);

        return payment is null
            ? null
            : MapHistory(payment);
    }

    public async Task<PaymentReceiptData?>
        GetReceiptAsync(
            string paymentId,
            CancellationToken ct = default)
    {
        var payment = await EligibleReceipts(
                CustomerPayments())
            .Include(x => x.Bill)
                .ThenInclude(x => x.User)
            .Include(x => x.PaymentOrder)
            .SingleOrDefaultAsync(
                x => x.Id == paymentId, ct);

        return payment is null
            ? null
            : MapReceipt(payment);
    }

    public async Task<PaymentReceiptData?>
        GetBillReceiptAsync(
            string billId,
            CancellationToken ct = default)
    {
        var payment = await EligibleReceipts(
                CustomerPayments())
            .Include(x => x.Bill)
                .ThenInclude(x => x.User)
            .Include(x => x.PaymentOrder)
            .SingleOrDefaultAsync(
                x => x.BillId == billId, ct);

        return payment is null
            ? null
            : MapReceipt(payment);
    }

    public async Task<ReceiptVerificationResponse?>
        VerifyReceiptAsync(
            string receiptNumber,
            CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(receiptNumber)
            || receiptNumber.Length > 100)
        {
            return null;
        }

        return await EligibleReceipts(
                _db.Payments.AsNoTracking())
            .Where(x =>
                x.ReceiptNumber == receiptNumber)
            .Select(x =>
                new ReceiptVerificationResponse(
                    true,
                    x.ReceiptNumber!,
                    x.Amount,
                    x.Currency,
                    "Verified",
                    x.IsTestMode,
                    x.VerifiedAt))
            .SingleOrDefaultAsync(ct);
    }

    private static bool HasReceipt(Payment payment)
    {
        return payment.Status == PaymentStatus.Captured
            && payment.SignatureVerified
            && payment.SettlesBill
            && payment.Bill.Status == BillStatus.Paid
            && !string.IsNullOrWhiteSpace(
                payment.ReceiptNumber)
            && payment.VerifiedAt.HasValue
            && !string.IsNullOrWhiteSpace(
                payment.PaymentOrder.RazorpayOrderId)
            && payment.Amount == payment.PaymentOrder.Amount
            && payment.Amount == payment.Bill.Amount;
    }

    private static PaymentHistoryItem MapHistory(
        Payment payment)
    {
        return new PaymentHistoryItem(
            payment.Id,
            payment.BillId,
            payment.Bill.BillNumber,
            payment.Bill.MeterId,
            payment.RazorpayPaymentId,
            payment.PaymentOrder.RazorpayOrderId,
            payment.ReceiptNumber,
            payment.Amount,
            payment.Currency,
            payment.Method.ToString(),
            payment.Status.ToString(),
            payment.IsTestMode,
            payment.SignatureVerified,
            payment.SettlesBill,
            HasReceipt(payment),
            payment.CreatedAt,
            payment.VerifiedAt,
            payment.CapturedAt);
    }

    private static PaymentReceiptData MapReceipt(
        Payment payment)
    {
        return new PaymentReceiptData(
            payment.Id,
            payment.ReceiptNumber!,
            payment.Bill.BillNumber,
            payment.Bill.MeterId,
            payment.Bill.User.Name,
            payment.RazorpayPaymentId,
            payment.PaymentOrder.RazorpayOrderId!,
            payment.Amount,
            payment.Currency,
            payment.Method.ToString(),
            payment.Bill.PeriodStart,
            payment.Bill.PeriodEnd,
            payment.VerifiedAt!.Value,
            payment.IsTestMode);
    }
}
