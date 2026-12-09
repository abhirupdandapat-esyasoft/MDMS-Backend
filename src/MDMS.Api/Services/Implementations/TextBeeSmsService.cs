using System.Net.Http.Json;
using System.Text.Json;

using MDMS.Api.Common.Sms;
using MDMS.Api.Configuration;
using MDMS.Api.Data;
using MDMS.Api.DTOs.Sms;
using MDMS.Api.Enums;
using MDMS.Api.Models;
using MDMS.Api.Services.Interfaces;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MDMS.Api.Services.Implementations;

public sealed class TextBeeSmsService : ISmsService
{
    private readonly HttpClient _client;

    private readonly SmsOptions _options;

    private readonly IServiceScopeFactory _scopeFactory;

    private readonly ILogger<TextBeeSmsService> _logger;

    public TextBeeSmsService(
        HttpClient client,
        IOptions<SmsOptions> options,
        IServiceScopeFactory scopeFactory,
        ILogger<TextBeeSmsService> logger)
    {
        _client = client;
        _options = options.Value;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task<SmsSendResult> SendAsync(
        string userId,
        string? notificationId = null,
        CancellationToken ct = default)
    {
        if (!_options.Enabled)
        {
            return Skipped(
                "SMS gateway is disabled.");
        }

        if (string.IsNullOrWhiteSpace(
                _options.ApiKey) ||
            string.IsNullOrWhiteSpace(
                _options.DeviceId))
        {
            return Skipped(
                "SMS gateway is not configured.");
        }

        var allowedRecipient =
            PhoneNumber.NormalizeIndianMobile(
                _options.AllowedRecipient);

        if (allowedRecipient is null)
        {
            return Skipped(
                "SMS test recipient is not configured.");
        }

        await using var scope =
            _scopeFactory.CreateAsyncScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        NotificationDeliveryLog delivery;

        string recipient;

        var isTest = notificationId is null;

        var message = isTest
            ? "MDMS: Your SMS notification test was successful."
            : "MDMS: You have a new notification. Sign in to MDMS to view the details.";

        await using (
            var transaction =
                await context.Database
                    .BeginTransactionAsync(ct))
        {
            await context.Database
                .ExecuteSqlRawAsync(
                    "SELECT pg_advisory_xact_lock(29001, 1)",
                    ct);

            var user = await context.Users
                .AsNoTracking()
                .Where(x => x.Id == userId)
                .Select(x => new
                {
                    x.Phone,
                    x.IsActive,
                    x.MustChangePassword,

                    ZoneActive =
                        x.ZoneId == null ||
                        (
                            x.Zone != null &&
                            x.Zone.IsActive
                        ),

                    SmsEnabled =
                        x.Settings != null &&
                        x.Settings.SmsNotifications
                })
                .SingleOrDefaultAsync(ct);

            if (user is null ||
                !user.IsActive ||
                !user.ZoneActive ||
                user.MustChangePassword)
            {
                return Skipped(
                    "Account is not eligible for SMS.");
            }

            if (!user.SmsEnabled)
            {
                return Skipped(
                    "Enable and save SMS notifications first.");
            }

            var normalized =
                PhoneNumber.NormalizeIndianMobile(
                    user.Phone);

            if (normalized is null)
            {
                return Skipped(
                    "Update your profile with a valid Indian mobile number.");
            }

            if (normalized != allowedRecipient)
            {
                return Skipped(
                    "This phone number is not approved for SMS testing.");
            }

            recipient = normalized;

            if (notificationId is not null)
            {
                var notification =
                    await context.Notifications
                        .AsNoTracking()
                        .Where(x =>
                            x.Id == notificationId
                            && x.UserId == userId)
                        .Select(x => new
                        {
                            x.Title,
                            x.Message
                        })
                        .SingleOrDefaultAsync(ct);

                if (notification is null)
                {
                    return Skipped(
                        "Notification is not available.");
                }

                var content =
                    $"MDMS: {notification.Title}. " +
                    notification.Message;

                content = content
                    .Replace("\r", " ")
                    .Replace("\n", " ")
                    .Trim();

                message = content.Length <= 150
                    ? content
                    : content[..147] + "...";

                var alreadyAttempted =
                    await context.NotificationDeliveryLogs
                        .AnyAsync(
                            x =>
                                x.NotificationId ==
                                    notificationId &&
                                x.Channel ==
                                    NotificationChannel.Sms,
                            ct);

                if (alreadyAttempted)
                {
                    return Skipped(
                        "SMS was already attempted for this notification.");
                }
            }

            var now = DateTime.UtcNow;

            var cooldownStart =
                now.AddMinutes(-1);

            var recentAttempt =
                await context.NotificationDeliveryLogs
                    .AnyAsync(
                        x =>
                            x.Channel ==
                                NotificationChannel.Sms &&
                            x.Recipient == recipient &&
                            x.CreatedAt >= cooldownStart,
                        ct);

            if (recentAttempt)
            {
                return Skipped(
                    "Wait one minute before requesting another SMS.");
            }

            var dailyAttempts =
                await context.NotificationDeliveryLogs
                    .CountAsync(
                        x =>
                            x.Channel ==
                                NotificationChannel.Sms &&
                            x.CreatedAt >= now.Date,
                        ct);

            if (dailyAttempts >= 20)
            {
                return Skipped(
                    "MDMS daily SMS limit reached.");
            }

            delivery = new NotificationDeliveryLog
            {
                UserId = userId,

                NotificationId = notificationId,

                Channel = NotificationChannel.Sms,

                Status = DeliveryStatus.Pending,

                Recipient = recipient,

                Subject = isTest
                    ? "MDMS SMS Test"
                    : "MDMS Notification",

                AttemptCount = 1,

                CreatedAt = now
            };

            context.NotificationDeliveryLogs
                .Add(delivery);

            await context.SaveChangesAsync(ct);

            await transaction.CommitAsync(ct);
        }

        var outcome = "unknown";

        var resultMessage =
            "SMS acceptance could not be confirmed.";

        try
        {
            using var request =
                new HttpRequestMessage(
                    HttpMethod.Post,
                    "gateway/send-sms");

            request.Headers.Add(
                "x-api-key",
                _options.ApiKey);

            request.Content =
                JsonContent.Create(new
                {
                    recipients = new[]
                    {
                        recipient
                    },

                    message,

                    deviceId = _options.DeviceId
                });

            using var timeout =
                new CancellationTokenSource(
                    TimeSpan.FromSeconds(15));

            using var response =
                await _client.SendAsync(
                    request,
                    timeout.Token);

            if (response.IsSuccessStatusCode)
            {
                await using var stream =
                    await response.Content
                        .ReadAsStreamAsync(
                            timeout.Token);

                using var json =
                    await JsonDocument.ParseAsync(
                        stream,
                        cancellationToken:
                            timeout.Token);

                if (
                    json.RootElement.TryGetProperty(
                        "data",
                        out var data) &&

                    data.TryGetProperty(
                        "success",
                        out var success) &&

                    success.ValueKind ==
                        JsonValueKind.True &&

                    data.TryGetProperty(
                        "smsBatchId",
                        out var batchId) &&

                    batchId.ValueKind ==
                        JsonValueKind.String &&

                    !string.IsNullOrWhiteSpace(
                        batchId.GetString())
                )
                {
                    delivery.ProviderMessageId =
                        batchId.GetString();

                    outcome = "queued";

                    resultMessage =
                        "SMS queued successfully. Check your phone.";
                }
            }
            else
            {
                var statusCode =
                    (int)response.StatusCode;

                if (statusCode is
                    400 or 401 or 403 or 404 or 429)
                {
                    outcome = "failed";

                    delivery.Status =
                        DeliveryStatus.Failed;

                    resultMessage = statusCode switch
                    {
                        401 =>
                            "SMS gateway authentication failed.",

                        429 =>
                            "SMS gateway message limit reached.",

                        _ =>
                            "SMS gateway rejected the request."
                    };
                }

                _logger.LogWarning(
                    "SMS request {DeliveryId} returned HTTP {StatusCode}",
                    delivery.Id,
                    statusCode);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                "SMS attempt {DeliveryId}: {ErrorType}",
                delivery.Id,
                ex.GetType().Name);
        }

        delivery.ErrorMessage =
            outcome == "queued"
                ? null
                : resultMessage;

        var statusRecorded = true;

        try
        {
            using var logTimeout =
                new CancellationTokenSource(
                    TimeSpan.FromSeconds(10));

            await context.SaveChangesAsync(
                logTimeout.Token);
        }
        catch (Exception ex)
        {
            statusRecorded = false;

            _logger.LogError(
                "Could not update SMS delivery {DeliveryId}: {ErrorType}",
                delivery.Id,
                ex.GetType().Name);
        }

        return new SmsSendResult(
            outcome,
            resultMessage,
            delivery.Id,
            delivery.ProviderMessageId,
            statusRecorded);
    }

    private static SmsSendResult Skipped(
        string message)
    {
        return new SmsSendResult(
            "skipped",
            message);
    }
}