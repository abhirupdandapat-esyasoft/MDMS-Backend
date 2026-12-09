
using MDMS.Api.Common.Exceptions;
using MDMS.Api.Authorization;
using MDMS.Api.Common.Querying;
using MDMS.Api.DTOs.Meters;
using MDMS.Api.DTOs.Read;
using MDMS.Api.Enums;
using MDMS.Api.Models;
using MDMS.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using MDMS.Api.Common.Exports;

namespace MDMS.Api.Services.Implementations;

public sealed class ReadService : IReadService
{
   private readonly ReadAccessScope _scope;

public ReadService(ReadAccessScope scope)
{
    _scope = scope;
}

   public Task<object> ReadAsync(
    string resource,
    IQueryCollection parameters,
    string? id,
    CancellationToken ct = default)
{
    var actor = _scope.Actor;

    return resource switch
    {
        "users" => ReadQuery.ExecuteAsync(
            Users(), parameters, id, ct),

        "zones" when actor.IsCustomer =>
            ReadQuery.ExecuteAsync(
                CustomerZones(), parameters, id, ct),

        "zones" => ReadQuery.ExecuteAsync(
            Zones(), parameters, id, ct),

        "meters" => ReadQuery.ExecuteAsync(
            Meters(), parameters, id, ct),

        "bills" => ReadQuery.ExecuteAsync(
            Bills(), parameters, id, ct),

        "billDays" => ReadQuery.ExecuteAsync(
            BillDays(), parameters, id, ct),

        "alerts" => ReadQuery.ExecuteAsync(
            Alerts(), parameters, id, ct),

        "notifications" => ReadQuery.ExecuteAsync(
            Notifications(), parameters, id, ct),

        "auditLogs" => ReadQuery.ExecuteAsync(
            AuditLogs(), parameters, id, ct),

        "settings" => SettingsAsync(
            parameters, id, ct),

        _ => throw new NotFoundException(
            $"Unknown resource '{resource}'.")
    };
}

private IQueryable<CustomerZoneReadDto> CustomerZones()
{
    return _scope.Zones()
        .Select(x => new CustomerZoneReadDto
        {
            Id = x.Id,
            Name = x.Name
        });
}
    private IQueryable<UserReadDto> Users()
{
    var meters = _scope.Meters();

    return _scope.Users()
        .Select(x => new UserReadDto
        {
            Id = x.Id,
            Name = x.Name,
            Email = x.Email,
            Phone = x.Phone ?? "",

            Role = x.Role == UserRole.EndUser
                ? "user"
                : x.Role == UserRole.ZoneAdmin
                    ? "zone"
                    : "enterprise",

            ZoneId = x.ZoneId,

            Status = x.IsActive
                ? "Active"
                : "Deactivated",

            MeterCount = meters.Count(
                m => m.OwnerId == x.Id)
        });
}

   private IQueryable<ZoneReadDto> Zones()
{
    var users = _scope.Users();

    var meters = _scope.Meters();

    return _scope.Zones()
        .Select(x => new ZoneReadDto
        {
            Id = x.Id,
            Name = x.Name,
            AdminId = x.AdminId,

            AdminName = users
                .Where(u => u.Id == x.AdminId)
                .Select(u => u.Name)
                .FirstOrDefault() ?? "",

            Location = x.Location,
            Pincode = x.Pincode,
            Description = x.Description,

            Status = x.IsActive
                ? "Active"
                : "Deactivated",

            TotalMeters = meters.Count(
                m => m.ZoneId == x.Id),

            ActiveMeters = meters.Count(
                m => m.ZoneId == x.Id
                    && m.IsActive),

            Latitude = x.Latitude,
            Longitude = x.Longitude
        });
}

    private IQueryable<MeterDto> Meters()
{
    return _scope.Meters()
        .Select(x => new MeterDto
        {
            Id = x.Id,
            OwnerId = x.OwnerId,
            OwnerName = x.Owner.Name,
            ZoneId = x.ZoneId,
            ZoneName = x.Zone.Name,
            Address = x.Address,

            Status = x.IsActive
                ? "Active"
                : "Deactivated",

            InstalledDate = DateOnly.FromDateTime(
                x.InstalledAt.AddMinutes(330)),

            TariffCategory = x.TariffCategory,
            TariffRate = x.TariffRate,
            LastReading = x.LastReading,
            LastSynced = x.LastReadingAt
        });
}
    private IQueryable<BillReadDto> Bills()
    {
        return _scope.Bills()
            .Select(x => new BillReadDto
            {
                Id = x.Id,
                MeterId = x.MeterId,
                UserId = x.UserId,
                ZoneId = x.ZoneId,

                Month = x.PeriodStart.Year.ToString()
                    + "-"
                    + (x.PeriodStart.Month < 10 ? "0" : "")
                    + x.PeriodStart.Month.ToString(),

                GeneratedDate = DateOnly.FromDateTime(
                    x.CreatedAt.AddMinutes(330)),

                DueDate = x.DueDate,
                Consumption = x.ConsumptionKwh,
                Amount = x.Amount,

                Status = x.Status == BillStatus.Paid
                    ? "Paid"
                    : x.Status == BillStatus.Pending
                        ? "Pending"
                        : "Overdue",

                PaidDate = x.PaidDate
            });
    }

    private IQueryable<BillDayReadDto> BillDays()
    {
        return _scope.BillDays()
            .Select(x => new BillDayReadDto
            {
                Id = "DAY-"
                    + (x.Id < 10
                        ? "00"
                        : x.Id < 100
                            ? "0"
                            : "")
                    + x.Id.ToString(),

                BillId = x.BillId,
                MeterId = x.Bill.MeterId,
                Date = x.Date,
                Reading = x.Reading,
                Consumption = x.ConsumptionKwh,
                Cost = x.Cost,
                Notes = x.Notes,
                EnergyCharge = x.EnergyCharge,
                FixedCharge = x.FixedCharge,
                TaxAmount = x.TaxAmount,
                LateFee = x.LateFee,
            });
    }

    private IQueryable<AlertReadDto> Alerts()
    {
        var zones = _scope.Zones();

        return _scope.Alerts()
            .Select(x => new AlertReadDto
            {
                Id = x.Id,
                ZoneId = x.ZoneId,

                ZoneName = zones
                    .Where(z => z.Id == x.ZoneId)
                    .Select(z => z.Name)
                    .FirstOrDefault() ?? "",

                MeterId = x.MeterId,
                Title = x.Title,
                Message = x.Message,

                Severity =
                    x.Severity == AlertSeverity.Low
                        ? "Low"
                    : x.Severity == AlertSeverity.Medium
                        ? "Medium"
                    : x.Severity == AlertSeverity.High
                        ? "High"
                    : x.Severity == AlertSeverity.Critical
                        ? "Critical"
                    : x.Severity == AlertSeverity.Warning
                        ? "Warning"
                        : "Info",

                Status = x.Status == AlertStatus.Resolved
                    ? "Resolved"
                    : x.Status == AlertStatus.Acknowledged
                        ? "Acknowledged"
                        : "Open",

                CreatedAt = x.CreatedAt
            });
    }

    private IQueryable<NotificationReadDto> Notifications()
    {
        return _scope.Notifications()
            .Select(x => new NotificationReadDto
            {
                Id = x.Id,
                UserId = x.UserId,

                Type =
                    x.Type == NotificationType.BillGenerated
                        ? "bill_generated"
                    : x.Type == NotificationType.PaymentDue
                        ? "payment_due"
                    : x.Type == NotificationType.PaymentReceived
                        ? "payment_received"
                    : x.Type == NotificationType.HighConsumption
                        ? "high_consumption"
                    : x.Type == NotificationType.Maintenance
                        ? "maintenance"
                    : x.Type == NotificationType.Bill
                        ? "bill"
                    : x.Type == NotificationType.Alert
                        ? "alert"
                    : x.Type == NotificationType.Account
                        ? "account"
                        : "general",

                Title = x.Title,
                Message = x.Message,
                CreatedAt = x.CreatedAt,
                Read = x.IsRead
            });
    }

    private IQueryable<AuditLogReadDto> AuditLogs()
    {
        var users = _scope.Users();

        return _scope.AuditLogs()
            .Select(x => new AuditLogReadDto
            {
                Id = x.Id,

                Timestamp = x.CreatedAt,

                UserId = x.ActorId,

                UserName = x.ActorId == null
                    ? (
                        x.Action == "Login"
                        && x.Result == "Failed"
                            ? "Unverified actor"
                            : "System"
                    )
                    : (
                        users
                            .Where(u => u.Id == x.ActorId)
                            .Select(u => u.Name)
                            .FirstOrDefault()
                        ?? "Unavailable user"
                    ),

                ZoneId = x.ZoneId,

                Action = x.Action,

                Resource = x.ResourceType,

                ResourceId = x.ResourceId,

                Description = x.Description,

                Status = x.Result,

                OldValues = x.OldValues,

                NewValues = x.NewValues
            });
    }

    private async Task<object> SettingsAsync(
    IQueryCollection parameters,
    string? id,
    CancellationToken ct)
{
    var zoneSettings = await _scope.ZoneSettings()
        .Select(x => new SettingsReadDto
        {
            Id = "SET-" + x.ZoneId,
            Scope = "zone",
            ZoneId = x.ZoneId,

            HighConsumptionThreshold =
                x.HighConsumptionThreshold,

            LowConsumptionThreshold =
                x.LowConsumptionThreshold,

            AbnormalReadingFrequency =
                x.AbnormalReadingFrequency,

            InactiveMeterDays =
                x.InactiveMeterDays,

            EmailNotifications =
                x.EmailNotifications,

            SmsNotifications =
                x.SmsNotifications
        })
        .ToListAsync(ct);

    var enterpriseSettings =
        await _scope.EnterpriseSettings()
            .Select(x => new SettingsReadDto
            {
                Id = "SET-ENTERPRISE",
                Scope = "enterprise",

                DataRetentionMonths =
                    x.DataRetentionMonths,

                AuditRetentionMonths =
                    x.AuditRetentionMonths,

                AutoLogoutMinutes =
                    x.SessionTimeoutMinutes,

                Timezone = x.TimeZone,
                Language = x.DefaultLanguage,
                Currency = x.Currency,

                EmailNotifications =
                    x.EmailNotifications,

                SmsNotifications =
                    x.SmsNotifications,
                
                PasswordResetExpiryMinutes =
                    x.PasswordResetExpiryMinutes,
            })
            .ToListAsync(ct);

    var userSettings = await _scope.UserSettings()
        .Select(x => new SettingsReadDto
        {
            Id = "SET-" + x.UserId,
            Scope = "user",
            UserId = x.UserId,

            Theme = x.Theme == ThemeMode.Light
                ? "light"
                : x.Theme == ThemeMode.Dark
                    ? "dark"
                    : "system",

            Language = x.Language,

            EmailNotifications =
                x.EmailNotifications,

            SmsNotifications =
                x.SmsNotifications
        })
        .ToListAsync(ct);

    var settings = zoneSettings
        .Concat(enterpriseSettings)
        .Concat(userSettings);

    return ReadQuery.ExecuteLocal(
        settings,
        parameters,
        id);
}

public async Task<byte[]> ExportCsvAsync(
    string resource,
    IQueryCollection parameters,
    CancellationToken ct = default)
{
    var actor = _scope.Actor;

    if (resource == "meters")
    {
        if (!actor.IsZoneAdmin &&
            !actor.IsEnterpriseAdmin)
        {
            throw new ForbiddenException(
                "Administrator access is required.");
        }

        var rows = await ReadQuery.ExportAsync(
            Meters(),
            parameters,
            ct);

        return CsvExportWriter.Write(
            [
                "Meter ID",
                "Owner ID",
                "Owner Name",
                "Zone ID",
                "Zone Name",
                "Address",
                "Status",
                "Installed Date",
                "Tariff Category",
                "Tariff Rate",
                "Last Reading",
                "Last Synced UTC"
            ],
            rows,
            x =>
            [
                x.Id,
                x.OwnerId,
                x.OwnerName,
                x.ZoneId,
                x.ZoneName,
                x.Address,
                x.Status,
                x.InstalledDate.ToString(
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture),
                x.TariffCategory,
                x.TariffRate.ToString(
                    CultureInfo.InvariantCulture),
                x.LastReading.ToString(
                    CultureInfo.InvariantCulture),
                x.LastSynced?.ToString("O")
            ]);
    }

    if (resource == "auditLogs")
    {
        if (!actor.IsEnterpriseAdmin)
        {
            throw new ForbiddenException(
                "Enterprise administrator access is required.");
        }

        var rows = await ReadQuery.ExportAsync(
            AuditLogs(),
            parameters,
            ct);

        return CsvExportWriter.Write(
            [
                "Log ID",
                "Timestamp UTC",
                "User ID",
                "User Name",
                "Zone ID",
                "Action",
                "Resource",
                "Resource ID",
                "Description",
                "Status"
            ],
            rows,
            x =>
            [
                x.Id,
                x.Timestamp.ToString("O"),
                x.UserId,
                x.UserName,
                x.ZoneId,
                x.Action,
                x.Resource,
                x.ResourceId,
                x.Description,
                x.Status
            ]);
    }

    throw new NotFoundException(
        "Unsupported export resource.");
}
public async Task<byte[]> ExportAuditPdfAsync(
    IQueryCollection parameters,
    CancellationToken ct = default)
{
    if (!_scope.Actor.IsEnterpriseAdmin)
    {
        throw new ForbiddenException(
            "Enterprise administrator access is required.");
    }

    var rows = await ReadQuery.ExportAsync(
        AuditLogs(),
        parameters,
        ct);

    if (rows.Count > 1000)
    {
        throw new RequestValidationException(
            "PDF export exceeds 1000 records. Apply more filters.");
    }

    return PdfTableWriter.Write(
        "Enterprise Audit Logs",
        [
            $"Total matching records: {rows.Count}",

            "Generated at: " +
                DateTime.UtcNow.ToString(
                    "yyyy-MM-dd HH:mm") + " UTC"
        ],
        [
            "Timestamp UTC",
            "User",
            "Action",
            "Resource",
            "Status"
        ],
        rows.Select(x =>
            new string?[]
            {
                x.Timestamp.ToString(
                    "yyyy-MM-dd HH:mm:ss"),

                x.UserName,
                x.Action,
                x.Resource,
                x.Status
            }));
}
}
