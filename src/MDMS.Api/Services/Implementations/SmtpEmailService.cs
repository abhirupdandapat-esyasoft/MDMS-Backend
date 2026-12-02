using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using MailKit;

using MDMS.Api.Configuration;
using MDMS.Api.Data;
using MDMS.Api.DTOs.Email;
using MDMS.Api.Enums;
using MDMS.Api.Models;
using MDMS.Api.Services.Interfaces;
using MDMS.Api.Common.Exceptions;

using Microsoft.Extensions.Options;

namespace MDMS.Api.Services.Implementations;

public sealed class SmtpEmailService : IEmailService
{
    private readonly SmtpOptions _options;

    private readonly IServiceScopeFactory _scopeFactory;

    private readonly ILogger<SmtpEmailService> _logger;

    public SmtpEmailService(
        IOptions<SmtpOptions> options,
        IServiceScopeFactory scopeFactory,
        ILogger<SmtpEmailService> logger)
    {
        _options = options.Value;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task<EmailDeliveryResult> SendAsync(
        MdmsEmail email,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (!MailboxAddress.TryParse(
                email.To,
                out var recipient)
            || recipient.Address.Length > 254)
        {
            throw new RequestValidationException(
                "Invalid recipient email address.");
        }

        if (string.IsNullOrWhiteSpace(email.Subject)
            || email.Subject.Length > 250
            || email.Subject.Contains('\r')
            || email.Subject.Contains('\n'))
        {
            throw new RequestValidationException(
                "Invalid email subject.");
        }

        await using var scope =
            _scopeFactory.CreateAsyncScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var delivery = new NotificationDeliveryLog
        {
            UserId = email.UserId,
            NotificationId = email.NotificationId,
            Channel = NotificationChannel.Email,
            Status = DeliveryStatus.Pending,
            Recipient = recipient.Address,
            Subject = email.Subject,
            AttemptCount = 1,
            CreatedAt = DateTime.UtcNow
        };

        context.NotificationDeliveryLogs.Add(delivery);

        await context.SaveChangesAsync(ct);

        bool accepted = false;

        string? errorMessage = null;

        try
        {
            ValidateConfiguration();

            var message = new MimeMessage();

            message.From.Add(
                new MailboxAddress(
                    _options.SenderName,
                    _options.Email));

            message.To.Add(recipient);

            message.Subject = email.Subject;

            var bodyBuilder = new BodyBuilder
            {
                HtmlBody = email.HtmlBody,
                TextBody = email.TextBody
            };

            message.Body = bodyBuilder.ToMessageBody();

            using var client = new SmtpClient();

            client.Timeout =
                _options.TimeoutSeconds * 1000;

            using var timeout =
                CancellationTokenSource
                    .CreateLinkedTokenSource(ct);

            timeout.CancelAfter(
                TimeSpan.FromSeconds(
                    _options.TimeoutSeconds));

            await client.ConnectAsync(
                _options.Host,
                _options.Port,
                SecureSocketOptions.StartTls,
                timeout.Token);

            await client.AuthenticateAsync(
                _options.Email,
                _options.Password,
                timeout.Token);

            await client.SendAsync(
                message,
                timeout.Token);

            accepted = true;

            delivery.SentAt = DateTime.UtcNow;

            try
            {
                await client.DisconnectAsync(
                    true,
                    timeout.Token);
            }
            catch
            {
                _logger.LogWarning(
                    "SMTP disconnect failed after acceptance. Delivery: {DeliveryId}",
                    delivery.Id);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"SMTP exception: {ex.GetType().FullName}");
            Console.WriteLine($"SMTP error message: {ex.Message}");
            if (!accepted)
            {
                errorMessage = ex switch
                {
                    OperationCanceledException =>
                        "SMTP operation cancelled or timed out.",

                    MailKit.Security.AuthenticationException =>
                        "SMTP authentication failed.",

                    SmtpCommandException =>
                        "SMTP server rejected the operation.",

                    _ =>
                        "SMTP delivery could not be confirmed."
                };
            }

            _logger.LogWarning(
                "SMTP attempt {DeliveryId}: {ErrorType}",
                delivery.Id,
                ex.GetType().Name);
        }

        delivery.Status = accepted
            ? DeliveryStatus.Sent
            : DeliveryStatus.Failed;

        delivery.ErrorMessage = errorMessage;

        bool statusRecorded = true;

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
                "Could not update delivery {DeliveryId}: {ErrorType}",
                delivery.Id,
                ex.GetType().Name);
        }

        return new EmailDeliveryResult(
            delivery.Id,
            accepted,
            statusRecorded,
            errorMessage);
    }

    private void ValidateConfiguration()
    {
        Console.WriteLine("----- SMTP CONFIGURATION -----");

        Console.WriteLine($"Host: {_options.Host}");

        Console.WriteLine($"Port: {_options.Port}");

        Console.WriteLine($"Email configured: {!string.IsNullOrWhiteSpace(_options.Email)}");

        Console.WriteLine($"Password configured: {!string.IsNullOrWhiteSpace(_options.Password)}");

        Console.WriteLine($"Password length: {_options.Password?.Length ?? 0}");

        Console.WriteLine($"Timeout: {_options.TimeoutSeconds}");

        Console.WriteLine("------------------------------");
        if (string.IsNullOrWhiteSpace(_options.Host)
            || string.IsNullOrWhiteSpace(_options.Email)
            || string.IsNullOrWhiteSpace(_options.Password))
        {
            throw new InvalidOperationException(
                "SMTP configuration is incomplete.");
        }

        if (!MailboxAddress.TryParse(
                _options.Email,
                out _))
        {
            throw new InvalidOperationException(
                "SMTP sender address is invalid.");
        }

        if (_options.Port != 587)
        {
            throw new InvalidOperationException(
                "This SMTP configuration requires port 587.");
        }

        if (_options.TimeoutSeconds is < 5 or > 120)
        {
            throw new InvalidOperationException(
                "Invalid SMTP timeout configuration.");
        }
    }
}