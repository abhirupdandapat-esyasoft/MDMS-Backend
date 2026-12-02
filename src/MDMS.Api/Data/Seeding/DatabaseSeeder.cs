
using System.Globalization;
using System.Text.Json;
using MDMS.Api.Enums;
using MDMS.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Data.Seeding;

public class DatabaseSeeder
{
    private readonly ApplicationDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;

    private static readonly DateTime AccountCreatedAt =
        new(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private static readonly DateTime DemoDeactivatedAt =
        new(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);

    private static readonly DateTime SourceReferenceDate =
        new(2026, 11, 26, 12, 0, 0, DateTimeKind.Utc);

    public DatabaseSeeder(
        ApplicationDbContext context,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        _context = context;
        _configuration = configuration;
        _environment = environment;
    }

    public async Task SeedAsync(
        CancellationToken cancellationToken = default)
    {
        if (!_environment.IsDevelopment())
        {
            throw new InvalidOperationException(
                "Demo seeding is allowed only in Development.");
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                cancellationToken);

        if (await _context.EnterpriseSettings
            .AnyAsync(cancellationToken))
        {
            if (!await _context.Users.AnyAsync(cancellationToken)
                || !await _context.Zones.AnyAsync(cancellationToken))
            {
                throw new InvalidOperationException(
                    "Database contains incomplete existing data.");
            }

            Console.WriteLine(
                "Database already initialized. Seed skipped.");

            return;
        }

        if (await _context.Users.AnyAsync(cancellationToken)
            || await _context.Zones.AnyAsync(cancellationToken)
            || await _context.Meters.AnyAsync(cancellationToken))
        {
            throw new InvalidOperationException(
                "Database is not empty. Import cancelled.");
        }

        var password = _configuration["Seed:DemoPassword"];

        if (string.IsNullOrWhiteSpace(password)
            || password.Length < 12)
        {
            throw new InvalidOperationException(
                "Configure Seed:DemoPassword with at least 12 characters.");
        }

        var path = Path.Combine(
            _environment.ContentRootPath,
            "SeedData",
            "phase1-db.json");

        if (!File.Exists(path))
        {
            throw new FileNotFoundException(
                "Phase 1 seed file not found.", path);
        }

        await using var stream = File.OpenRead(path);

        using var document = await JsonDocument.ParseAsync(
            stream,
            cancellationToken: cancellationToken);

        var root = document.RootElement;

        var cutoff = DateTime.UtcNow;

        Console.WriteLine("Starting MDMS database seed...");

        var zones = await SeedZonesAsync(
            root, cancellationToken);

        var users = await SeedUsersAsync(
            root, password, cancellationToken);

        await AssignZoneAdminsAsync(
            root, zones, users, cancellationToken);

        var meters = await SeedMetersAsync(
            root, users, cancellationToken);

        var bills = await SeedBillsAsync(
            root, meters, cancellationToken);

        var billDays = await SeedBillDaysAsync(
            root, bills, cancellationToken);

        await SeedAlertsAsync(
            root, meters, cancellationToken);

        await SeedNotificationsAsync(
            root, cancellationToken);

        await SeedAuditLogsAsync(
            root, cancellationToken);

        await SeedUserHistoryAsync(
            users, cancellationToken);

        await SeedSettingsAsync(
            root, cancellationToken);

        _context.ChangeTracker.Clear();

        await HourlyReadingGenerator.SeedAsync(
            _context,
            meters,
            billDays,
            bills,
            cutoff,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        Console.WriteLine(
            "MDMS database seed completed successfully.");
    }

    private async Task<List<Zone>> SeedZonesAsync(
        JsonElement root,
        CancellationToken ct)
    {
        var zones = root.Rows("zones").Select(item =>
        {
            var coordinates = GetCoordinates(
                item.Text("name"));

            return new Zone
            {
                Id = item.Text("id"),
                Name = item.Text("name"),
                Location = item.Text("location"),
                Pincode = item.Text("pincode"),
                Description = item.Text("description"),
                AdminId = null,
                Latitude = coordinates.Latitude,
                Longitude = coordinates.Longitude,
                IsActive = item.Active(),
                CreatedAt = AccountCreatedAt,
                UpdatedAt = SourceReferenceDate,
                DeactivatedAt = item.Active()
                    ? null : DemoDeactivatedAt
            };
        }).ToList();

        _context.Zones.AddRange(zones);

        await _context.SaveChangesAsync(ct);

        Console.WriteLine($"Zones inserted: {zones.Count}");

        return zones;
    }

    private async Task<List<User>> SeedUsersAsync(
        JsonElement root,
        string password,
        CancellationToken ct)
    {
        var hasher = new PasswordHasher<User>();

        var users = root.Rows("users").Select(item =>
        {
            var user = new User
            {
                Id = item.Text("id"),
                Name = item.Text("name"),
                Email = item.Text("email")
                    .Trim().ToLowerInvariant(),
                Phone = item.Text("phone"),
                Role = ParseRole(item.Text("role")),
                ZoneId = item.OptionalText("zoneId"),
                IsActive = item.Active(),
                CreatedAt = AccountCreatedAt,
                UpdatedAt = SourceReferenceDate,
                DeactivatedAt = item.Active()
                    ? null : DemoDeactivatedAt,
                MustChangePassword = false
            };

            user.PasswordHash = hasher.HashPassword(
                user, password);

            return user;
        }).ToList();

        _context.Users.AddRange(users);

        await _context.SaveChangesAsync(ct);

        Console.WriteLine($"Users inserted: {users.Count}");

        return users;
    }

    private async Task AssignZoneAdminsAsync(
        JsonElement root,
        List<Zone> zones,
        List<User> users,
        CancellationToken ct)
    {
        var zoneLookup = zones.ToDictionary(x => x.Id);
        var userLookup = users.ToDictionary(x => x.Id);

        foreach (var item in root.Rows("zones"))
        {
            var zone = zoneLookup[item.Text("id")];
            var admin = userLookup[item.Text("adminId")];

            if (admin.Role != UserRole.ZoneAdmin
                || admin.ZoneId != zone.Id)
            {
                throw new InvalidDataException(
                    $"Invalid administrator for {zone.Id}");
            }

            zone.AdminId = admin.Id;
        }

        await _context.SaveChangesAsync(ct);

        Console.WriteLine("Zone administrators assigned.");
    }

    private async Task<List<Meter>> SeedMetersAsync(
        JsonElement root,
        List<User> users,
        CancellationToken ct)
    {
        var userLookup = users.ToDictionary(x => x.Id);

        var meters = root.Rows("meters").Select(item =>
        {
            var owner = userLookup[item.Text("ownerId")];
            var zoneId = item.Text("zoneId");

            if (owner.Role != UserRole.EndUser
                || owner.ZoneId != zoneId)
            {
                throw new InvalidDataException(
                    $"Invalid meter ownership: {item.Text("id")}");
            }

            var installedAt = SeedJson.LocalMidnightUtc(
                item.Date("installedDate"));

            return new Meter
            {
                Id = item.Text("id"),
                MeterNumber = item.Text("id"),
                OwnerId = owner.Id,
                ZoneId = zoneId,
                Address = item.Text("address"),
                TariffCategory = item.Text("tariffCategory"),
                TariffRate = item.Number("tariffRate"),
                LastReading = item.Number("lastReading"),
                InstalledAt = installedAt,
                LastReadingAt = item.Utc("lastSynced"),
                IsActive = item.Active(),
                CreatedAt = installedAt,
                UpdatedAt = SourceReferenceDate,
                DeactivatedAt = item.Active()
                    ? null : DemoDeactivatedAt
            };
        }).ToList();

        _context.Meters.AddRange(meters);

        await _context.SaveChangesAsync(ct);

        Console.WriteLine($"Meters inserted: {meters.Count}");

        return meters;
    }

    private async Task<List<Bill>> SeedBillsAsync(
        JsonElement root,
        List<Meter> meters,
        CancellationToken ct)
    {
        var meterLookup = meters.ToDictionary(x => x.Id);

        var bills = root.Rows("bills").Select(item =>
        {
            var meter = meterLookup[item.Text("meterId")];

            if (meter.OwnerId != item.Text("userId")
                || meter.ZoneId != item.Text("zoneId"))
            {
                throw new InvalidDataException(
                    $"Invalid bill ownership: {item.Text("id")}");
            }

            var periodStart = DateOnly.ParseExact(
                item.Text("month") + "-01",
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture);

            return new Bill
            {
                Id = item.Text("id"),
                BillNumber = item.Text("id"),
                UserId = meter.OwnerId,
                MeterId = meter.Id,
                ZoneId = meter.ZoneId,
                PeriodStart = periodStart,
                PeriodEnd = periodStart
                    .AddMonths(1).AddDays(-1),
                DueDate = item.Date("dueDate"),
                PaidDate = item.OptionalDate("paidDate"),
                ConsumptionKwh = item.Number("consumption"),
                Amount = item.Number("amount"),
                Status = Enum.Parse<BillStatus>(
                    item.Text("status"), true),
                CreatedAt = SeedJson.LocalMidnightUtc(
                    item.Date("generatedDate"))
            };
        }).ToList();

        _context.Bills.AddRange(bills);

        await _context.SaveChangesAsync(ct);

        Console.WriteLine($"Bills inserted: {bills.Count}");

        return bills;
    }

    private async Task<List<BillDay>> SeedBillDaysAsync(
        JsonElement root,
        List<Bill> bills,
        CancellationToken ct)
    {
        var billLookup = bills.ToDictionary(x => x.Id);

        var billDays = root.Rows("billDays").Select(item =>
        {
            var bill = billLookup[item.Text("billId")];

            var date = item.Date("date");

            if (bill.MeterId != item.Text("meterId")
                || date < bill.PeriodStart
                || date > bill.PeriodEnd)
            {
                throw new InvalidDataException(
                    $"Invalid bill day: {item.Text("id")}");
            }

            return new BillDay
            {
                Id = long.Parse(
                    item.Text("id").Split('-')[^1],
                    CultureInfo.InvariantCulture),
                BillId = bill.Id,
                Date = date,
                Reading = item.Number("reading"),
                ConsumptionKwh = item.Number("consumption"),
                Cost = item.Number("cost"),
                Notes = item.Text("notes")
            };
        }).ToList();

        foreach (var batch in billDays.Chunk(2000))
        {
            _context.BillDays.AddRange(batch);

            await _context.SaveChangesAsync(ct);
        }

        await _context.Database.ExecuteSqlRawAsync(
            """
            SELECT setval(
                pg_get_serial_sequence('public.bill_days', 'Id'),
                (SELECT MAX("Id") FROM bill_days),
                true
            );
            """,
            ct);

        Console.WriteLine(
            $"Bill days inserted: {billDays.Count}");

        return billDays;
    }

    private async Task SeedAlertsAsync(
        JsonElement root,
        List<Meter> meters,
        CancellationToken ct)
    {
        var meterLookup = meters.ToDictionary(x => x.Id);

        var alerts = root.Rows("alerts").Select(item =>
        {
            var meterId = item.OptionalText("meterId");
            var zoneId = item.Text("zoneId");

            if (meterId is not null
                && meterLookup[meterId].ZoneId != zoneId)
            {
                throw new InvalidDataException(
                    $"Invalid alert zone: {item.Text("id")}");
            }

            return new Alert
            {
                Id = item.Text("id"),
                ZoneId = zoneId,
                MeterId = meterId,
                Title = item.Text("title"),
                Message = item.Text("message"),
                Type = "Imported",
                Severity = Enum.Parse<AlertSeverity>(
                    item.Text("severity"), true),
                Status = Enum.Parse<AlertStatus>(
                    item.Text("status"), true),
                CreatedAt = item.Utc("createdAt")
            };
        }).ToList();

        _context.Alerts.AddRange(alerts);

        await _context.SaveChangesAsync(ct);

        Console.WriteLine($"Alerts inserted: {alerts.Count}");
    }

    private async Task SeedNotificationsAsync(
        JsonElement root,
        CancellationToken ct)
    {
        var notifications = root.Rows("notifications")
            .Select(item => new Notification
            {
                Id = item.Text("id"),
                UserId = item.Text("userId"),
                Title = item.Text("title"),
                Message = item.Text("message"),
                Type = ParseNotificationType(
                    item.Text("type")),
                IsRead = item.Bool("read"),
                CreatedAt = item.Utc("createdAt")
            }).ToList();

        _context.Notifications.AddRange(notifications);

        await _context.SaveChangesAsync(ct);

        Console.WriteLine(
            $"Notifications inserted: {notifications.Count}");
    }

    private async Task SeedAuditLogsAsync(
        JsonElement root,
        CancellationToken ct)
    {
        var logs = root.Rows("auditLogs")
            .Select(item => new AuditLog
            {
                Id = item.Text("id"),
                ActorId = item.Text("userId"),
                Action = item.Text("action"),
                ResourceType = item.Text("resource"),
                ResourceId = string.Empty,
                Description =
                    $"Imported {item.Text("action")} event",
                Result = item.Text("status"),
                CreatedAt = item.Utc("timestamp")
            }).ToList();

        _context.AuditLogs.AddRange(logs);

        await _context.SaveChangesAsync(ct);

        Console.WriteLine(
            $"Audit logs inserted: {logs.Count}");
    }

    private async Task SeedUserHistoryAsync(
        List<User> users,
        CancellationToken ct)
    {
        var history = new List<UserStatusHistory>();

        foreach (var user in users)
        {
            history.Add(new UserStatusHistory
            {
                UserId = user.Id,
                IsActive = true,
                ChangedAt = user.CreatedAt
            });

            if (user.DeactivatedAt.HasValue)
            {
                history.Add(new UserStatusHistory
                {
                    UserId = user.Id,
                    IsActive = false,
                    ChangedAt = user.DeactivatedAt.Value
                });
            }
        }

        _context.UserStatusHistory.AddRange(history);

        await _context.SaveChangesAsync(ct);

        Console.WriteLine(
            $"User status events inserted: {history.Count}");
    }

    private async Task SeedSettingsAsync(
        JsonElement root,
        CancellationToken ct)
    {
        foreach (var item in root.Rows("settings"))
        {
            switch (item.Text("scope"))
            {
                case "user":
                    _context.UserSettings.Add(
                        new UserSettings
                        {
                            UserId = item.Text("userId"),
                            EmailNotifications =
                                item.Bool("emailNotifications"),
                            SmsNotifications =
                                item.Bool("smsNotifications"),
                            Theme = ThemeMode.System,
                            Language = "en",
                            UpdatedAt = SourceReferenceDate
                        });

                    break;

                case "zone":
                    _context.ZoneSettings.Add(
                        new ZoneSettings
                        {
                            ZoneId = item.Text("zoneId"),
                            HighConsumptionThreshold =
                                item.Number("highConsumptionThreshold"),
                            LowConsumptionThreshold =
                                item.Number("lowConsumptionThreshold"),
                            AbnormalReadingFrequency =
                                item.Int("abnormalReadingFrequency"),
                            InactiveMeterDays =
                                item.Int("inactiveMeterDays"),
                            EmailNotifications =
                                item.Bool("emailNotifications"),
                            SmsNotifications =
                                item.Bool("smsNotifications"),
                            UpdatedAt = SourceReferenceDate
                        });

                    break;

                case "enterprise":
                    _context.EnterpriseSettings.Add(
                        new EnterpriseSettings
                        {
                            Id = 1,
                            DataRetentionMonths =
                                item.Int("dataRetentionMonths"),
                            AuditRetentionMonths =
                                item.Int("auditRetentionMonths"),
                            SessionTimeoutMinutes =
                                item.Int("autoLogoutMinutes"),
                            PasswordResetExpiryMinutes = 30,
                            DefaultLanguage =
                                item.Text("language"),
                            TimeZone =
                                item.Text("timezone"),
                            Currency =
                                item.Text("currency"),
                            EmailNotifications =
                                item.Bool("emailNotifications"),
                            SmsNotifications =
                                item.Bool("smsNotifications"),
                            UpdatedAt = SourceReferenceDate
                        });

                    break;

                default:
                    throw new InvalidDataException(
                        "Unknown settings scope.");
            }
        }

        await _context.SaveChangesAsync(ct);

        Console.WriteLine("Settings inserted.");
    }

    private static UserRole ParseRole(string role)
    {
        return role switch
        {
            "user" => UserRole.EndUser,
            "zone" => UserRole.ZoneAdmin,
            "enterprise" => UserRole.EnterpriseAdmin,
            _ => throw new InvalidDataException(
                $"Unknown user role: {role}")
        };
    }

    private static NotificationType ParseNotificationType(
        string type)
    {
        return type switch
        {
            "bill_generated" => NotificationType.BillGenerated,
            "high_consumption" => NotificationType.HighConsumption,
            "maintenance" => NotificationType.Maintenance,
            "payment_due" => NotificationType.PaymentDue,
            "payment_received" => NotificationType.PaymentReceived,
            _ => throw new InvalidDataException(
                $"Unknown notification type: {type}")
        };
    }

    private static (double Latitude, double Longitude)
        GetCoordinates(string name)
    {
        return name.ToLowerInvariant() switch
        {
            "mangalore" => (12.9141, 74.8560),
            "udupi" => (13.3409, 74.7421),
            "surathkal" => (12.9846, 74.7968),
            "mulki" => (13.0910, 74.7920),
            _ => throw new InvalidDataException(
                $"Coordinates unavailable for {name}")
        };
    }
}
