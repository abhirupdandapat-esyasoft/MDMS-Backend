
using MDMS.Api.Authorization;
using MDMS.Api.Common.Billing;
using MDMS.Api.Common.Exceptions;
using MDMS.Api.Common.Payments;
using MDMS.Api.Configuration;
using MDMS.Api.Data;
using MDMS.Api.DTOs.Payments;
using MDMS.Api.Enums;
using MDMS.Api.Models;
using MDMS.Api.Services.Interfaces;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MDMS.Api.Services.Implementations;

public sealed class PaymentSettlementService
{
    private readonly ApplicationDbContext _db;
    private readonly ReadAccessScope _scope;
    private readonly IRazorpayGateway _gateway;
    private readonly RazorpayOptions _options;

    public PaymentSettlementService(
        ApplicationDbContext db,
        ReadAccessScope scope,
        IRazorpayGateway gateway,
        IOptions<RazorpayOptions> options)
    {
        _db = db;
        _scope = scope;
        _gateway = gateway;
        _options = options.Value;
    }

    public async Task<PaymentVerificationResponse>
        VerifyCheckoutAsync(
            VerifyPaymentRequest request,
            CancellationToken ct = default)
    {
        EnsureEnabled();

        var order = await GetCustomerOrderAsync(
            request.PaymentOrderId, ct);

        if (string.IsNullOrWhiteSpace(order.RazorpayOrderId)
            || order.RazorpayOrderId != request.RazorpayOrderId)
        {
            throw new PaymentOperationException(
                400, "Payment order mismatch.");
        }

        var valid = PaymentSignature.VerifyCheckout(
            order.RazorpayOrderId,
            request.RazorpayPaymentId,
            request.RazorpaySignature,
            _options.KeySecret);

        if (!valid)
        {
            throw new PaymentOperationException(
                400, "Invalid payment signature.");
        }

        return await SettleAsync(
            order.Id,
            request.RazorpayPaymentId,
            order.RequestedById,
            ct);
    }

    public async Task<PaymentVerificationResponse>
        VerifyWebhookPaymentAsync(
            string razorpayOrderId,
            string razorpayPaymentId,
            CancellationToken ct = default)
    {
        EnsureEnabled();

        var order = await _db.PaymentOrders
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.RazorpayOrderId == razorpayOrderId,
                ct);

        if (order is null)
        {
            throw new PaymentOperationException(
                404, "Payment order not found.");
        }

        return await SettleAsync(
            order.Id,
            razorpayPaymentId,
            null,
            ct);
    }

    public async Task<PaymentVerificationResponse>
        ReconcileAsync(
            string paymentOrderId,
            CancellationToken ct = default)
    {
        EnsureEnabled();

        var order = await GetCustomerOrderAsync(
            paymentOrderId, ct);

        if (string.IsNullOrWhiteSpace(order.RazorpayOrderId))
        {
            throw new PaymentOperationException(
                409, "Order requires administrative reconciliation.");
        }

        var existing = await _db.Payments
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.PaymentOrderId == order.Id
                    && x.SettlesBill,
                ct);

        if (existing is not null)
        {
            return BuildResponse(existing, true);
        }

        var ids = await _gateway.GetOrderPaymentIdsAsync(
            order.RazorpayOrderId, ct);

        foreach (var id in ids)
        {
            var remote = await _gateway.GetPaymentAsync(id, ct);

            if (remote.Status == "captured"
                && remote.Captured)
            {
                // Authenticated provider retrieval confirms capture.
                // A signed callback or webhook is still required
                // by the existing settlement evidence constraint.
                throw new PaymentOperationException(
                    409,
                    "Captured payment found. Awaiting signed "
                    + "webhook or checkout verification.");
            }
        }

        throw new PaymentOperationException(
            409, "No captured payment has been verified.");
    }

    private async Task<PaymentOrder> GetCustomerOrderAsync(
        string orderId,
        CancellationToken ct)
    {
        var actor = _scope.Actor;

        if (!actor.IsCustomer)
        {
            throw new PaymentOperationException(
                403, "Customer access required.");
        }

        var order = await _db.PaymentOrders
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == orderId
                    && x.RequestedById == actor.UserId
                    && _db.Bills.Any(b =>
                        b.Id == x.BillId
                        && b.UserId == actor.UserId
                        && b.ZoneId == actor.ZoneId),
                ct);

        return order ?? throw new PaymentOperationException(
            404, "Payment order not found.");
    }

    private async Task<PaymentVerificationResponse> SettleAsync(
        string internalOrderId,
        string razorpayPaymentId,
        string? actorId,
        CancellationToken ct)
    {
        var snapshot = await _db.PaymentOrders
            .AsNoTracking()
            .SingleAsync(x => x.Id == internalOrderId, ct);

        var remote = await _gateway.GetPaymentAsync(
            razorpayPaymentId, ct);

        if (remote.OrderId != snapshot.RazorpayOrderId
            || remote.Amount != snapshot.AmountInPaise
            || remote.Currency != snapshot.Currency
            || remote.Currency != "INR")
        {
            throw new PaymentOperationException(
                409, "Payment details do not match the order.");
        }

        if (remote.Status != "captured"
            || !remote.Captured
            || remote.AmountRefunded != 0)
        {
            throw new PaymentOperationException(
                409, "Payment has not been fully captured.");
        }

        var remoteOrder = await _gateway.GetOrderAsync(
            snapshot.RazorpayOrderId!, ct);

        if (remoteOrder.Status != "paid"
            || remoteOrder.Amount != snapshot.AmountInPaise
            || remoteOrder.AmountPaid != snapshot.AmountInPaise
            || remoteOrder.AmountDue != 0
            || remoteOrder.Currency != "INR"
            || remoteOrder.Receipt != snapshot.Receipt)
        {
            throw new PaymentOperationException(
                409, "Razorpay order is not fully paid.");
        }

        await using var transaction =
            await _db.Database.BeginTransactionAsync(ct);

        await _db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            SELECT pg_advisory_xact_lock(
                29008,
                hashtext({snapshot.BillId})
            )
            """, ct);

        var bill = await _db.Bills
            .FromSqlInterpolated(
                $"""
                SELECT *
                FROM bills
                WHERE "Id" = {snapshot.BillId}
                FOR UPDATE
                """)
            .SingleAsync(ct);

        var order = await _db.PaymentOrders
            .FromSqlInterpolated(
                $"""
                SELECT *
                FROM payment_orders
                WHERE "Id" = {internalOrderId}
                FOR UPDATE
                """)
            .SingleAsync(ct);

        if (order.RazorpayOrderId != remote.OrderId
            || order.AmountInPaise != remote.Amount
            || order.Currency != remote.Currency
            || order.RequestedById != bill.UserId
            || !order.IsTestMode)
        {
            throw new PaymentOperationException(
                409, "Stored payment details have changed.");
        }

        var existing = await _db.Payments
            .SingleOrDefaultAsync(
                x => x.RazorpayPaymentId == remote.Id,
                ct);

        if (existing is not null)
        {
            if (existing.PaymentOrderId != order.Id
                || existing.BillId != bill.Id)
            {
                throw new PaymentOperationException(
                    409, "Payment is associated with another bill.");
            }

            if (existing.SettlesBill)
            {
                await transaction.CommitAsync(ct);

                return BuildResponse(existing, true);
            }
        }

        if (bill.Status == BillStatus.Paid
            || bill.Amount != order.Amount)
        {
            order.Status =
                PaymentOrderStatus.RequiresReconciliation;

            order.FailureReason =
                "Captured payment requires manual review.";

            order.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            throw new PaymentOperationException(
                409,
                "Payment captured but bill requires reconciliation. "
                + "Do not pay again.");
        }

        if (bill.Status != BillStatus.Pending
            && bill.Status != BillStatus.Overdue)
        {
            throw new PaymentOperationException(
                409, "Bill cannot be settled.");
        }

        var now = DateTime.UtcNow;

        var payment = existing ?? new Payment
        {
            PaymentOrderId = order.Id,
            BillId = bill.Id,
            RazorpayPaymentId = remote.Id,
            CreatedAt = now
        };

        payment.Amount = order.Amount;
        payment.AmountInPaise = remote.Amount;
        payment.Currency = remote.Currency;
        payment.Method = MapMethod(remote.Method);
        payment.Status = PaymentStatus.Captured;
        payment.IsTestMode = true;
        payment.SignatureVerified = true;
        payment.SettlesBill = true;
        payment.VerifiedAt = now;
        payment.CapturedAt = now;
        payment.UpdatedAt = now;
        payment.FailureCode = null;
        payment.FailureReason = null;

        payment.ReceiptNumber ??=
            $"MDMS-RCP-{Guid.NewGuid():N}";

        if (existing is null)
        {
            _db.Payments.Add(payment);
        }

        bill.Status = BillStatus.Paid;
        bill.PaidDate = BillingPeriod.Today();

        order.Status = PaymentOrderStatus.Paid;
        order.CompletedAt = now;
        order.UpdatedAt = now;
        order.FailureReason = null;

        _db.Notifications.Add(new Notification
        {
            UserId = bill.UserId,
            Title = "Payment received",
            Message =
                $"Test payment of INR {payment.Amount:F2} "
                + $"received for bill {bill.BillNumber}.",
            Type = NotificationType.PaymentReceived,
            ReferenceId = bill.Id,
            CreatedAt = now
        });

        _db.AuditLogs.Add(
        new AuditLog
        {
            ActorId = order.RequestedById,

            ZoneId = bill.ZoneId,

            Action = "Payment",

            ResourceType = "Payment",

            ResourceId = payment.Id,

            Description =
                $"Verified payment of INR {payment.Amount:F2} " +
                $"for bill {bill.BillNumber}.",

            Result = "Success",

            NewValues = JsonSerializer.Serialize(
                new
                {
                    payment.BillId,
                    payment.Amount,
                    payment.Currency,
                    Method = payment.Method.ToString(),
                    Status = payment.Status.ToString(),
                    payment.IsTestMode,
                    payment.SettlesBill
                }),

            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(ct);

        await transaction.CommitAsync(ct);

        return BuildResponse(payment, false);
    }

    private void EnsureEnabled()
    {
        if (!_options.Enabled
            || !_options.KeyId.StartsWith(
                "rzp_test_", StringComparison.Ordinal))
        {
            throw new PaymentOperationException(
                503, "Test payments are unavailable.");
        }
    }

    private static PaymentMethod MapMethod(string method)
    {
        return method switch
        {
            "upi" => PaymentMethod.Upi,
            "card" => PaymentMethod.Card,
            "netbanking" => PaymentMethod.NetBanking,
            "wallet" => PaymentMethod.Wallet,
            _ => PaymentMethod.Other
        };
    }

    private static PaymentVerificationResponse BuildResponse(
        Payment payment,
        bool alreadyProcessed)
    {
        return new PaymentVerificationResponse(
            payment.Id,
            payment.PaymentOrderId,
            payment.BillId,
            payment.RazorpayPaymentId,
            payment.Amount,
            payment.Status.ToString(),
            payment.SettlesBill,
            alreadyProcessed);
    }
}

