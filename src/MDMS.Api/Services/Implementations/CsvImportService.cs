using System.Globalization;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using CsvHelper;
using CsvHelper.Configuration;
using MDMS.Api.Authorization;
using MDMS.Api.Common.Email;
using MDMS.Api.Common.Exceptions;
using MDMS.Api.Data;
using MDMS.Api.DTOs.Email;
using MDMS.Api.DTOs.Imports;
using MDMS.Api.Enums;
using MDMS.Api.Models;
using MDMS.Api.Repositories.Interfaces;
using MDMS.Api.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MimeKit;

namespace MDMS.Api.Services.Implementations;

public sealed class CsvImportService : ICsvImportService
{
    private readonly ApplicationDbContext _context;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUser;
    private readonly IPasswordHasher<User> _hasher;
    private readonly IEmailService _email;
    private readonly IConfiguration _configuration;

    public CsvImportService(
        ApplicationDbContext context,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser,
        IPasswordHasher<User> hasher,
        IEmailService email,
        IConfiguration configuration)
    {
        _context = context;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _hasher = hasher;
        _email = email;
        _configuration = configuration;
    }

    public async Task<CsvImportResult> ProcessAsync(
        string kind,
        string content,
        bool commit,
        CancellationToken ct = default)
    {
        var actor = _currentUser.GetRequired();

        if (!actor.IsZoneAdmin ||
            string.IsNullOrWhiteSpace(actor.ZoneId))
        {
            throw new ForbiddenException(
                "Only zone administrators can import records.");
        }

        if (kind != "customers" && kind != "meters")
        {
            throw new RequestValidationException(
                "Unsupported import type.");
        }

        var customers = kind == "customers";

        string[] columns = customers
            ? ["name", "email", "phone"]
            : [
                "meterNumber",
                "ownerId",
                "address",
                "tariffCategory",
                "tariffRate",
                "installedDate"
              ];

        var rows = Parse(
            content,
            columns,
            customers ? 10 : 100);

        if (!commit)
        {
            await CheckAccessAsync(actor, ct);

            await ValidateAsync(
                rows, customers, actor.ZoneId, ct);

            return new CsvImportResult(columns, rows);
        }

        var emails = new List<MdmsEmail>();

        var result = await _unitOfWork
            .ExecuteInTransactionAsync(
                async token =>
                {
                    await _context.Zones
                        .FromSqlInterpolated(
                            $"""
                            SELECT * FROM zones
                            WHERE "Id" = {actor.ZoneId}
                            FOR UPDATE
                            """)
                        .AsTracking()
                        .ToListAsync(token);

                    await CheckAccessAsync(actor, token);

                    await ValidateAsync(
                        rows,
                        customers,
                        actor.ZoneId,
                        token);

                    if (rows.Any(x => x.Errors.Count > 0))
                    {
                        return new CsvImportResult(
                            columns, rows);
                    }

                    foreach (var row in rows)
                    {
                        if (customers)
                        {
                            CreateCustomer(
                                row, actor, emails);
                        }
                        else
                        {
                            CreateMeter(row, actor);
                        }
                    }

                    return new CsvImportResult(
                        columns,
                        rows,
                        rows.Count);
                },
                ct);

        int accepted = 0;

        foreach (var email in emails)
        {
            try
            {
                var delivery = await _email.SendAsync(
                email,
                CancellationToken.None);

                if (delivery.Accepted)
                {
                     accepted++;
                }
            }
            catch
            {
                // Account remains saved if email fails.
            }
        }

        return result with
        {
            EmailsAccepted = accepted
        };
    }

    private static List<CsvImportRow> Parse(
        string content,
        string[] columns,
        int maxRows)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            throw new RequestValidationException(
                "The CSV file is empty.");
        }

        var rows = new List<CsvImportRow>();

        var configuration = new CsvConfiguration(
            CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = false,
            IgnoreBlankLines = true,
            ExceptionMessagesContainRawData = false
        };

        try
        {
            using var reader = new StringReader(
                content.TrimStart('\uFEFF'));

            using var csv = new CsvReader(
                reader, configuration);

            if (!csv.Read())
            {
                throw new RequestValidationException(
                    "CSV header is missing.");
            }

            var header = csv.Parser.Record!
                .Select(x => x.Trim())
                .ToArray();

            if (!header.SequenceEqual(
                    columns,
                    StringComparer.OrdinalIgnoreCase))
            {
                throw new RequestValidationException(
                    "Expected CSV header: " +
                    string.Join(",", columns));
            }

            while (csv.Read())
            {
                if (rows.Count >= maxRows)
                {
                    throw new RequestValidationException(
                        $"Maximum {maxRows} rows per import.");
                }

                var cells = csv.Parser.Record!
                    .Select(x => x.Trim())
                    .ToArray();

                var row = new CsvImportRow(
                    rows.Count + 2,
                    cells,
                    new List<string>());

                if (cells.Length != columns.Length)
                {
                    row.Errors.Add(
                        $"Expected {columns.Length} columns.");
                }

                rows.Add(row);
            }
        }
        catch (CsvHelperException)
        {
            throw new RequestValidationException(
                "Invalid CSV format. Check quotes and separators.");
        }

        if (rows.Count == 0)
        {
            throw new RequestValidationException(
                "The CSV contains no data rows.");
        }

        return rows;
    }

    private async Task CheckAccessAsync(
        CurrentUser actor,
        CancellationToken ct)
    {
        var active = await _context.Users.AnyAsync(
            x => x.Id == actor.UserId
                && x.IsActive
                && x.Role == UserRole.ZoneAdmin
                && x.ZoneId == actor.ZoneId,
            ct);

        var zoneActive = await _context.Zones.AnyAsync(
            x => x.Id == actor.ZoneId && x.IsActive,
            ct);

        if (!active || !zoneActive)
        {
            throw new ForbiddenException(
                "Your account or zone is inactive.");
        }
    }

    private async Task ValidateAsync(
        List<CsvImportRow> rows,
        bool customers,
        string zoneId,
        CancellationToken ct)
    {
        int expected = customers ? 3 : 6;

        int keyIndex = customers ? 1 : 0;

        var validShape = rows
            .Where(x => x.Cells.Length == expected)
            .ToList();

        var duplicates = validShape
            .GroupBy(
                x => x.Cells[keyIndex],
                StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1);

        foreach (var group in duplicates)
        {
            foreach (var row in group)
            {
                row.Errors.Add(
                    customers
                        ? "Duplicate email in CSV."
                        : "Duplicate meter number in CSV.");
            }
        }

        foreach (var row in validShape)
        {
            if (customers)
            {
                await ValidateCustomerAsync(row, ct);
            }
            else
            {
                await ValidateMeterAsync(
                    row, zoneId, ct);
            }
        }
    }

    private async Task ValidateCustomerAsync(
        CsvImportRow row,
        CancellationToken ct)
    {
        var name = row.Cells[0];
        var email = row.Cells[1].ToLowerInvariant();
        var phone = row.Cells[2];

        if (name.Length < 2 || name.Length > 150)
        {
            row.Errors.Add(
                "Name must contain 2–150 characters.");
        }

        if (email.Length > 254
            || !email.All(char.IsAscii)
            || !MailboxAddress.TryParse(
                email, out var mailbox)
            || !string.Equals(
                mailbox.Address,
                email,
                StringComparison.OrdinalIgnoreCase))
        {
            row.Errors.Add("Invalid email address.");
        }
        else if (await _context.Users.AnyAsync(
            x => x.Email == email, ct))
        {
            row.Errors.Add(
                "Email is already registered.");
        }

        if (!Regex.IsMatch(
                phone, @"\A\+?[0-9]{7,15}\z"))
        {
            row.Errors.Add("Invalid phone number.");
        }
    }

    private async Task ValidateMeterAsync(
        CsvImportRow row,
        string zoneId,
        CancellationToken ct)
    {
        var number = row.Cells[0].ToUpperInvariant();
        var ownerId = row.Cells[1];
        var address = row.Cells[2];
        var category = row.Cells[3];

        if (!Regex.IsMatch(
                number, @"\A[A-Z0-9-]{1,64}\z"))
        {
            row.Errors.Add("Invalid meter number.");
        }
        else if (await _context.Meters.AnyAsync(
            x => x.MeterNumber.ToUpper() == number
                || x.Id == number,
            ct))
        {
            row.Errors.Add(
                "Meter number already exists.");
        }

        var validOwner = await _context.Users.AnyAsync(
            x => x.Id == ownerId
                && x.ZoneId == zoneId
                && x.Role == UserRole.EndUser
                && x.IsActive,
            ct);

        if (!validOwner)
        {
            row.Errors.Add(
                "Owner must be an active customer in your zone.");
        }

        if (address.Length < 5 || address.Length > 500)
        {
            row.Errors.Add(
                "Address must contain 5–500 characters.");
        }

        if (category != "Residential"
            && category != "Commercial")
        {
            row.Errors.Add("Invalid tariff category.");
        }

        if (!decimal.TryParse(
                row.Cells[4],
                NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out var rate)
            || rate <= 0
            || rate > 1000000000
            || decimal.Round(rate, 4) != rate)
        {
            row.Errors.Add("Invalid tariff rate.");
        }

        if (!DateOnly.TryParseExact(
                row.Cells[5],
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var date)
            || date > DateOnly.FromDateTime(
                DateTime.UtcNow.AddMinutes(330)))
        {
            row.Errors.Add(
                "Enter a valid installation date (yyyy-MM-dd).");
        }
    }

    private void CreateCustomer(
        CsvImportRow row,
        CurrentUser actor,
        List<MdmsEmail> emails)
    {
        var password = "Aa1!" +
            Convert.ToHexString(
                RandomNumberGenerator.GetBytes(12));

        var user = new User
        {
            Name = row.Cells[0],
            Email = row.Cells[1].ToLowerInvariant(),
            Phone = row.Cells[2],
            Role = UserRole.EndUser,
            ZoneId = actor.ZoneId,
            IsActive = true,
            MustChangePassword = true
        };

        user.PasswordHash =
            _hasher.HashPassword(user, password);

        _context.Users.Add(user);

        _context.UserSettings.Add(new UserSettings
        {
            UserId = user.Id
        });

        _context.UserStatusHistory.Add(
            new UserStatusHistory
            {
                UserId = user.Id,
                ChangedById = actor.UserId,
                IsActive = true
            });

        emails.Add(
            EmailTemplates.CreateCredentialsEmail(
                user.Email,
                user.Name,
                password,
                "Customer",
                _configuration["Frontend:BaseUrl"]
                    ?? "http://localhost:5173",
                user.Id));

        AddAudit(actor, "Customer", user.Id);
    }

    private void CreateMeter(
        CsvImportRow row,
        CurrentUser actor)
    {
        var number = row.Cells[0].ToUpperInvariant();

        var date = DateOnly.ParseExact(
            row.Cells[5],
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture);

        var meter = new Meter
        {
            Id = number,
            MeterNumber = number,
            OwnerId = row.Cells[1],
            ZoneId = actor.ZoneId!,
            Address = row.Cells[2],
            TariffCategory = row.Cells[3],

            TariffRate = decimal.Parse(
                row.Cells[4],
                CultureInfo.InvariantCulture),

            InstalledAt = DateTime.SpecifyKind(
                date.ToDateTime(TimeOnly.MinValue)
                    .AddMinutes(-330),
                DateTimeKind.Utc),

            IsActive = true,
            LastReading = 0
        };

        _context.Meters.Add(meter);

        AddAudit(actor, "Meter", meter.Id);
    }

    private void AddAudit(
        CurrentUser actor,
        string resource,
        string id)
    {
        _context.AuditLogs.Add(new AuditLog
        {
            ActorId = actor.UserId,
            ZoneId = actor.ZoneId,
            Action = "Import",
            ResourceType = resource,
            ResourceId = id,
            Description = $"Created {resource} through CSV import.",
            Result = "Success"
        });
    }
}