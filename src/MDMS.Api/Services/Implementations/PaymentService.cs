
using MDMS.Api.Authorization;
using MDMS.Api.Common.Exceptions;
using MDMS.Api.Configuration;
using MDMS.Api.Data;
using MDMS.Api.DTOs.Payments;
using MDMS.Api.Enums;
using MDMS.Api.Models;
using MDMS.Api.Services.Interfaces;
using MDMS.Api.Common.Billing;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MDMS.Api.Services.Implementations;

public sealed class PaymentService
    : IPaymentService
{
    private readonly ApplicationDbContext _db;

    private readonly ReadAccessScope _scope;

    private readonly IRazorpayGateway _gateway;

    private readonly RazorpayOptions _options;

    private readonly ILogger<PaymentService> _logger;

    public PaymentService(
        ApplicationDbContext db,
        ReadAccessScope scope,
        IRazorpayGateway gateway,
        IOptions<RazorpayOptions> options,
        ILogger<PaymentService> logger)
    {
        _db = db;
        _scope = scope;
        _gateway = gateway;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<PaymentOrderResponse>
        CreateOrderAsync(
            CreatePaymentOrderRequest request,
            CancellationToken ct = default)
    {
        var actor = _scope.Actor;

        if (!actor.IsCustomer)
        {
            throw new PaymentOperationException(
                403,
                "Only customers can initiate payments.");
        }

        if (!_options.Enabled)
        {
            throw new PaymentOperationException(
                503,
                "Online payments are unavailable.");
        }

        var billId = request.BillId.Trim();

        if (string.IsNullOrWhiteSpace(billId))
        {
            throw new PaymentOperationException(
                400,
                "Bill ID is required.");
        }

        var accessible = await _scope.Bills()
            .AsNoTracking()
            .AnyAsync(
                x => x.Id == billId,
                ct);

        if (!accessible)
        {
            throw new PaymentOperationException(
                404,
                "Bill not found.");
        }

        await using var transaction =
            await _db.Database
                .BeginTransactionAsync(ct);

        await _db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            SELECT pg_advisory_xact_lock(
                29008,
                hashtext({billId})
            )
            """,
            ct);

        var bill = await _db.Bills
            .FromSqlInterpolated(
                $"""
                SELECT *
                FROM bills
                WHERE "Id" = {billId}
                FOR UPDATE
                """)
            .SingleOrDefaultAsync(ct);

        if (bill is null
            || bill.UserId != actor.UserId
            || bill.ZoneId != actor.ZoneId)
        {
            throw new PaymentOperationException(
                404,
                "Bill not found.");
        }

        if (bill.Status == BillStatus.Paid)
        {
            throw new PaymentOperationException(
                409,
                "This bill has already been paid.");
        }

        if (bill.Status != BillStatus.Pending
            && bill.Status != BillStatus.Overdue)
        {
            throw new PaymentOperationException(
                400,
                "This bill is not payable.");
        }

        var amount = bill.Amount;

        var today = BillingPeriod.Today();

        if (bill.Status == BillStatus.Pending
            && bill.DueDate < today)
        {
            throw new PaymentOperationException(
                409,
                "Overdue billing update is pending. "
                + "Please retry after the bill is updated.");
        }

        var amountInPaise = ToPaise(amount);

        var existingOrders = await _db.PaymentOrders
            .Where(x => x.BillId == bill.Id)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(ct);

        PaymentOrder? reusableOrder = null;

        foreach (var existing in existingOrders)
        {
            if (string.IsNullOrWhiteSpace(
                existing.RazorpayOrderId))
            {
                throw new PaymentOperationException(
                    409,
                    "An earlier payment order requires reconciliation.");
            }

            var remote = await _gateway.GetOrderAsync(
                existing.RazorpayOrderId,
                ct);

            if (remote.Status == "paid"
                || remote.AmountPaid > 0)
            {
                throw new PaymentOperationException(
                    409,
                    "Payment has been received or is "
                    + "awaiting reconciliation.");
            }

            if (remote.Status == "attempted")
            {
                throw new PaymentOperationException(
                    409,
                    "An earlier payment attempt "
                    + "requires verification.");
            }

            if (remote.Status != "created")
            {
                throw new PaymentOperationException(
                    409,
                    "An earlier order has an unexpected status.");
            }

            if (remote.Amount != amountInPaise
                || remote.Currency != "INR"
                || remote.Receipt != existing.Receipt
                || existing.Amount != amount
                || existing.Currency != "INR")
            {
                throw new PaymentOperationException(
                    409,
                    "The bill amount or order details "
                    + "have changed. Reconciliation is required.");
            }

            if (existing.RequestedById != actor.UserId)
            {
                throw new PaymentOperationException(
                    409,
                    "Existing payment ownership requires review.");
            }

            if (reusableOrder is not null)
            {
                throw new PaymentOperationException(
                    409,
                    "Multiple existing orders require reconciliation.");
            }

            reusableOrder = existing;
        }

        if (reusableOrder is not null)
        {
            await transaction.CommitAsync(ct);

            return BuildResponse(
                reusableOrder,
                reused: true);
        }

        var internalId = Guid.NewGuid().ToString();

        var receipt =
            $"mdms_{Guid.NewGuid():N}";

        var razorpayOrder =
            await _gateway.CreateOrderAsync(
                amountInPaise,
                receipt,
                ct);

        var order = new PaymentOrder
        {
            Id = internalId,

            BillId = bill.Id,

            RequestedById = actor.UserId,

            RazorpayOrderId = razorpayOrder.Id,

            Receipt = receipt,

            IdempotencyKey = internalId,

            Amount = amount,

            AmountInPaise = amountInPaise,

            Currency = "INR",

            Status = PaymentOrderStatus.Created,

            IsTestMode = true,

            CreatedAt = DateTime.UtcNow,

            UpdatedAt = DateTime.UtcNow
        };

        _db.PaymentOrders.Add(order);

        await _db.SaveChangesAsync(ct);

        await transaction.CommitAsync(ct);

        _logger.LogInformation(
            "Payment order {OrderId} created for bill {BillId}",
            order.Id,
            bill.Id);

        return BuildResponse(
            order,
            reused: false);
    }

    public async Task<PaymentOrderStatusResponse?>
        GetOrderAsync(
            string orderId,
            CancellationToken ct = default)
    {
        var actor = _scope.Actor;

        if (!actor.IsCustomer)
        {
            throw new PaymentOperationException(
                403,
                "Only customers can access payment orders.");
        }

        var order = await _db.PaymentOrders
            .AsNoTracking()
            .Where(x =>
                x.Id == orderId
                && x.RequestedById == actor.UserId
                && _db.Bills.Any(b =>
                    b.Id == x.BillId
                    && b.UserId == actor.UserId
                    && b.ZoneId == actor.ZoneId))
            .SingleOrDefaultAsync(ct);

        if (order is null)
        {
            return null;
        }

        return new PaymentOrderStatusResponse(
            order.Id,
            order.BillId,
            order.RazorpayOrderId ?? string.Empty,
            order.Amount,
            order.Currency,
            order.Status.ToString(),
            order.CreatedAt
        );
    }

    private PaymentOrderResponse BuildResponse(
        PaymentOrder order,
        bool reused)
    {
        return new PaymentOrderResponse(
            order.Id,
            order.BillId,
            order.RazorpayOrderId ?? string.Empty,
            _options.KeyId,
            ToPaise(order.Amount),
            order.Amount,
            order.Currency,
            order.Status.ToString(),
            reused
        );
    }

    private static long ToPaise(decimal amount)
    {
        if (amount < 1m
            || amount > long.MaxValue / 100m
            || decimal.Round(amount, 2) != amount)
        {
            throw new PaymentOperationException(
                400,
                "Invalid payable bill amount.");
        }

        return checked(
            (long)(amount * 100m));
    }
}


