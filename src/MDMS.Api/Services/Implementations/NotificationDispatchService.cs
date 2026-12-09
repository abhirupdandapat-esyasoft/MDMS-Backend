using MDMS.Api.Common.Notifications;
using MDMS.Api.Common.Sms;
using MDMS.Api.Configuration;
using MDMS.Api.Data;
using MDMS.Api.Enums;
using MDMS.Api.Models;
using MDMS.Api.Services.Interfaces;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MDMS.Api.Services.Implementations;

public sealed class NotificationDispatchService
{
    private readonly ApplicationDbContext _context;

    private readonly IEmailService _emailService;

    private readonly ISmsService _smsService;

    private readonly NotificationDispatchOptions _options;

    private readonly SmsOptions _smsOptions;

    private readonly SmtpOptions _smtpOptions;

    private readonly ILogger<NotificationDispatchService> _logger;

    public NotificationDispatchService(
        ApplicationDbContext context,
        IEmailService emailService,
        ISmsService smsService,
        IOptions<NotificationDispatchOptions> options,
        IOptions<SmsOptions> smsOptions,
        IOptions<SmtpOptions> smtpOptions,
        ILogger<NotificationDispatchService> logger)
    {
        _context = context;

        _emailService = emailService;

        _smsService = smsService;

        _options = options.Value;

        _smsOptions = smsOptions.Value;

        _smtpOptions = smtpOptions.Value;

        _logger = logger;
    }

    public async Task RunAsync(
        CancellationToken ct = default)
    {
        if (!_options.Enabled)
        {
            return;
        }

        await _context.Database.OpenConnectionAsync(ct);

        var acquired = false;

        try
        {
            acquired = await _context.Database
                .SqlQueryRaw<bool>(
                    """
                    SELECT pg_try_advisory_lock(
                        29001, 17
                    ) AS "Value"
                    """)
                .SingleAsync(ct);

            if (!acquired)
            {
                return;
            }

            if (_options.EmailEnabled
                && !string.IsNullOrWhiteSpace(
                    _smtpOptions.Email)
                && !string.IsNullOrWhiteSpace(
                    _smtpOptions.Password)
                && !string.IsNullOrWhiteSpace(
                    _options.AllowedEmailRecipient))
            {
                await DispatchChannelAsync(
                    NotificationChannel.Email,
                    ct);
            }

            if (_options.SmsEnabled
                && _smsOptions.Enabled
                && !string.IsNullOrWhiteSpace(
                    _smsOptions.ApiKey)
                && !string.IsNullOrWhiteSpace(
                    _smsOptions.DeviceId))
            {
                await DispatchChannelAsync(
                    NotificationChannel.Sms,
                    ct);
            }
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
                        .ExecuteSqlRawAsync(
                            """
                            SELECT pg_advisory_unlock(
                                29001, 17
                            )
                            """,
                            timeout.Token);
                }
            }
            finally
            {
                await _context.Database
                    .CloseConnectionAsync();
            }
        }
    }

    private async Task DispatchChannelAsync(
        NotificationChannel channel,
        CancellationToken ct)
    {
        var cutoff = DateTime.UtcNow.AddHours(
            -_options.LookbackHours);

        var enterprise = await _context
            .EnterpriseSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == 1,
                ct);

        if (enterprise is null)
        {
            return;
        }

        var enterpriseEnabled =
            channel == NotificationChannel.Email
                ? enterprise.EmailNotifications
                : enterprise.SmsNotifications;

        if (!enterpriseEnabled)
        {
            return;
        }

        var supportedTypes = new[]
        {
            NotificationType.Bill,
            NotificationType.BillGenerated,
            NotificationType.PaymentDue,
            NotificationType.PaymentReceived,
            NotificationType.Alert,
            NotificationType.HighConsumption,
            NotificationType.Maintenance
        };

        var query = _context.Notifications
            .AsNoTracking()
            .Where(x =>
                x.CreatedAt >= cutoff
                && supportedTypes.Contains(x.Type)
                && x.User.IsActive
                && !x.User.MustChangePassword
                && (
                    x.User.ZoneId == null
                    || (
                        x.User.Zone != null
                        && x.User.Zone.IsActive
                    )
                )
                && !_context.NotificationDeliveryLogs
                    .Any(log =>
                        log.NotificationId == x.Id
                        && log.Channel == channel));

        if (channel == NotificationChannel.Email)
        {
            var allowed = _options
                .AllowedEmailRecipient
                .Trim()
                .ToLowerInvariant();

            query = query.Where(x =>
                x.User.Settings != null
                && x.User.Settings.EmailNotifications
                && x.User.Email.ToLower() == allowed
                && (
                    x.User.ZoneId == null
                    || _context.ZoneSettings.Any(z =>
                        z.ZoneId == x.User.ZoneId
                        && z.EmailNotifications)
                ));
        }
        else
        {
            query = query.Where(x =>
                x.User.Settings != null
                && x.User.Settings.SmsNotifications
                && (
                    x.User.ZoneId == null
                    || _context.ZoneSettings.Any(z =>
                        z.ZoneId == x.User.ZoneId
                        && z.SmsNotifications)
                ));
        }

        var notifications = await query
            .Include(x => x.User)
            .OrderBy(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .Take(_options.BatchSize)
            .ToListAsync(ct);

        foreach (var notification in notifications)
        {
            ct.ThrowIfCancellationRequested();

            try
            {
                if (!await IsStillEligibleAsync(
                    notification.Id,
                    channel,
                    ct))
                {
                    continue;
                }

                if (channel == NotificationChannel.Email)
                {
                    await SendEmailAsync(
                        notification,
                        ct);
                }
                else
                {
                    await SendSmsAsync(
                        notification,
                        ct);
                }
            }
            catch (OperationCanceledException)
                when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    "Notification {NotificationId}, " +
                    "channel {Channel}: {ErrorType}",
                    notification.Id,
                    channel,
                    ex.GetType().Name);
            }
        }
    }

    private async Task<bool> IsStillEligibleAsync(
        string notificationId,
        NotificationChannel channel,
        CancellationToken ct)
    {
        var notification = await _context.Notifications
            .AsNoTracking()
            .Include(x => x.User)
                .ThenInclude(x => x.Settings)
            .Include(x => x.User)
                .ThenInclude(x => x.Zone)
            .FirstOrDefaultAsync(
                x => x.Id == notificationId,
                ct);

        if (notification is null)
        {
            return false;
        }

        var user = notification.User;

        if (user.MustChangePassword)
        {
            return false;
        }

        var enterprise = await _context
            .EnterpriseSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == 1,
                ct);

        if (enterprise is null)
        {
            return false;
        }

        var zoneSettings = user.ZoneId is null
            ? null
            : await _context.ZoneSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.ZoneId == user.ZoneId,
                    ct);

        var email =
            channel == NotificationChannel.Email;

        var userEnabled = email
            ? user.Settings?.EmailNotifications == true
            : user.Settings?.SmsNotifications == true;

        var enterpriseEnabled = email
            ? enterprise.EmailNotifications
            : enterprise.SmsNotifications;

        var zoneEnabled = user.ZoneId is null
            || (
                email
                    ? zoneSettings?.EmailNotifications == true
                    : zoneSettings?.SmsNotifications == true
            );

        var zoneActive = user.ZoneId is null
            || user.Zone?.IsActive == true;

        if (!NotificationDispatchPolicy.CanDeliver(
            userEnabled,
            enterpriseEnabled,
            zoneEnabled,
            user.IsActive,
            zoneActive))
        {
            return false;
        }

        return !await _context.NotificationDeliveryLogs
            .AnyAsync(
                x => x.NotificationId == notificationId
                    && x.Channel == channel,
                ct);
    }

    private async Task SendEmailAsync(
        Notification notification,
        CancellationToken ct)
    {
        var user = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == notification.UserId,
                ct);

        if (user is null)
        {
            return;
        }

        if (!NotificationDispatchPolicy.IsApprovedEmail(
            user.Email,
            _options.AllowedEmailRecipient))
        {
            return;
        }

        var email = NotificationEmailBuilder.Build(
            notification,
            user);

        var result = await _emailService.SendAsync(
            email,
            ct);

        _logger.LogInformation(
            "Email notification {NotificationId}: " +
            "Accepted={Accepted}, Recorded={Recorded}",
            notification.Id,
            result.Accepted,
            result.StatusRecorded);
    }

    private async Task SendSmsAsync(
        Notification notification,
        CancellationToken ct)
    {
        var approved =
            PhoneNumber.NormalizeIndianMobile(
                _smsOptions.AllowedRecipient);

        if (approved is null)
        {
            return;
        }

        var phone = await _context.Users
            .AsNoTracking()
            .Where(x =>
                x.Id == notification.UserId)
            .Select(x => x.Phone)
            .FirstOrDefaultAsync(ct);

        var recipient =
            PhoneNumber.NormalizeIndianMobile(
                phone ?? string.Empty);

        if (recipient != approved)
        {
            return;
        }

        var result = await _smsService.SendAsync(
            notification.UserId,
            notification.Id,
            ct);

        if (result.DeliveryId.HasValue)
        {
            _logger.LogInformation(
                "SMS notification {NotificationId}: " +
                "Outcome={Outcome}",
                notification.Id,
                result.Outcome);
        }
    }
}