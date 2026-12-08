
using System.Security.Cryptography;
using System.Text.Json;

using MDMS.Api.Common.Exceptions;
using MDMS.Api.Common.Payments;
using MDMS.Api.Configuration;
using MDMS.Api.Data;
using MDMS.Api.Enums;
using MDMS.Api.Models;
using MDMS.Api.Services.Implementations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MDMS.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/payments/webhooks/razorpay")]
public sealed class RazorpayWebhookController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly PaymentSettlementService _settlement;
    private readonly RazorpayOptions _options;
    private readonly ILogger<RazorpayWebhookController> _logger;

    public RazorpayWebhookController(
        ApplicationDbContext db,
        PaymentSettlementService settlement,
        IOptions<RazorpayOptions> options,
        ILogger<RazorpayWebhookController> logger)
    {
        _db = db;
        _settlement = settlement;
        _options = options.Value;
        _logger = logger;
    }

    [HttpPost]
    [RequestSizeLimit(262144)]
    public async Task<IActionResult> Receive(
        CancellationToken ct)
    {
        if (!_options.Enabled)
        {
            return StatusCode(503);
        }

        var signature =
            Request.Headers["X-Razorpay-Signature"].ToString();

        var eventId =
            Request.Headers["X-Razorpay-Event-Id"].ToString();

        if (string.IsNullOrWhiteSpace(eventId)
            || eventId.Length > 150)
        {
            return BadRequest("Invalid webhook event ID.");
        }

        using var stream = new MemoryStream();

        await Request.Body.CopyToAsync(stream, ct);

        var body = stream.ToArray();

        if (!PaymentSignature.Verify(
            body, signature, _options.WebhookSecret))
        {
            return Unauthorized();
        }

        string eventType;
        string orderId;
        string paymentId;

        try
        {
            using var document = JsonDocument.Parse(body);

            var root = document.RootElement;

            eventType =
                root.GetProperty("event").GetString() ?? "";

            if (eventType != "payment.captured")
            {
                return Ok(new { ignored = true });
            }

            var payment = root
                .GetProperty("payload")
                .GetProperty("payment")
                .GetProperty("entity");

            orderId =
                payment.GetProperty("order_id").GetString() ?? "";

            paymentId =
                payment.GetProperty("id").GetString() ?? "";
        }
        catch (Exception ex) when (
            ex is JsonException
            or KeyNotFoundException
            or InvalidOperationException)
        {
            return BadRequest("Invalid webhook payload.");
        }

        if (!orderId.StartsWith("order_")
            || !paymentId.StartsWith("pay_")
            || orderId.Length > 100
            || paymentId.Length > 100)
        {
            return BadRequest("Invalid payment identifiers.");
        }

        var payloadHash = Convert.ToHexString(
            SHA256.HashData(body));

        // Persist the event using PostgreSQL's conflict handling.
        await _db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO payment_webhook_events
            (
                "Id",
                "ProviderEventId",
                "EventType",
                "RazorpayOrderId",
                "RazorpayPaymentId",
                "PayloadHash",
                "Status",
                "ProcessingAttempts",
                "ReceivedAt"
            )
            VALUES
            (
                {Guid.NewGuid().ToString()},
                {eventId},
                {eventType},
                {orderId},
                {paymentId},
                {payloadHash},
                {"Pending"},
                {0},
                {DateTime.UtcNow}
            )
            ON CONFLICT ("ProviderEventId") DO NOTHING
            """, ct);

        var webhook = await _db.PaymentWebhookEvents
            .AsNoTracking()
            .SingleAsync(
                x => x.ProviderEventId == eventId,
                ct);

        if (webhook.PayloadHash != payloadHash)
        {
            return Conflict("Webhook payload mismatch.");
        }

        if (webhook.Status == WebhookProcessingStatus.Processed)
        {
            return Ok(new { duplicate = true });
        }

        await _db.PaymentWebhookEvents
            .Where(x => x.Id == webhook.Id)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    x => x.ProcessingAttempts,
                    x => x.ProcessingAttempts + 1),
                ct);

        try
        {
            await _settlement.VerifyWebhookPaymentAsync(
                orderId,
                paymentId,
                ct);

            await _db.PaymentWebhookEvents
                .Where(x => x.Id == webhook.Id)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(
                            x => x.Status,
                            WebhookProcessingStatus.Processed)
                        .SetProperty(
                            x => x.ProcessedAt,
                            DateTime.UtcNow)
                        .SetProperty(
                            x => x.ErrorMessage,
                            (string?)null),
                    ct);

            return Ok(new { processed = true });
        }
        catch (Exception ex) when (
            ex is PaymentOperationException
            or PaymentGatewayException)
        {
            _logger.LogWarning(
                "Webhook {EventId} requires retry or review.",
                eventId);

            await _db.PaymentWebhookEvents
                .Where(x => x.Id == webhook.Id
                    && x.Status != WebhookProcessingStatus.Processed)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(
                            x => x.Status,
                            WebhookProcessingStatus.Failed)
                        .SetProperty(
                            x => x.ErrorMessage,
                            "Payment settlement requires retry or review."),
                    ct);

            return StatusCode(503);
        }
    }
}
