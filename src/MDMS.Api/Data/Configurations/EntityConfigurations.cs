
using MDMS.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Api.Data.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasMaxLength(64);

        builder.Property(x => x.Name)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(x => x.Email)
            .HasMaxLength(254)
            .UseCollation("mdms_email_ci")
            .IsRequired();

        builder.HasIndex(x => x.Email).IsUnique();

        builder.Property(x => x.Phone).HasMaxLength(20);

        builder.Property(x => x.PasswordHash).IsRequired();

        builder.Property(x => x.Role)
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.HasIndex(x => new { x.ZoneId, x.IsActive });

        builder.HasOne(x => x.Zone)
            .WithMany(x => x.Users)
            .HasForeignKey(x => x.ZoneId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ZoneConfiguration : IEntityTypeConfiguration<Zone>
{
    public void Configure(EntityTypeBuilder<Zone> builder)
    {
        builder.ToTable("zones", table =>
        {
            table.HasCheckConstraint(
                "ck_zones_latitude",
                "\"Latitude\" BETWEEN -90 AND 90");

            table.HasCheckConstraint(
                "ck_zones_longitude",
                "\"Longitude\" BETWEEN -180 AND 180");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasMaxLength(64);

        builder.Property(x => x.Name)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(x => x.Location)
            .HasMaxLength(250);

        builder.Property(x => x.Pincode)
            .HasMaxLength(10);

        builder.Property(x => x.Description)
            .HasMaxLength(1000);

        builder.HasOne(x => x.Admin)
            .WithOne()
            .HasForeignKey<Zone>(x => x.AdminId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class MeterConfiguration : IEntityTypeConfiguration<Meter>
{
    public void Configure(EntityTypeBuilder<Meter> builder)
    {
        builder.ToTable("meters", table =>
        {
            table.HasCheckConstraint(
                "ck_meters_last_reading",
                "\"LastReading\" >= 0");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasMaxLength(64);

        builder.Property(x => x.MeterNumber)
            .HasMaxLength(100)
            .IsRequired();

        builder.HasIndex(x => x.MeterNumber).IsUnique();

        builder.Property(x => x.TariffCategory)
            .HasMaxLength(100);

        builder.Property(x => x.Address)
            .HasMaxLength(500);

        builder.Property(x => x.TariffRate)
            .HasPrecision(18, 4);

        builder.Property(x => x.LastReading)
            .HasPrecision(18, 4);

        builder.HasOne(x => x.Owner)
            .WithMany(x => x.Meters)
            .HasForeignKey(x => x.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Zone)
            .WithMany(x => x.Meters)
            .HasForeignKey(x => x.ZoneId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.ZoneId, x.IsActive });
    }
}

public class MeterReadingConfiguration
    : IEntityTypeConfiguration<MeterReading>
{
    public void Configure(EntityTypeBuilder<MeterReading> builder)
    {
        builder.ToTable("meter_readings", table =>
        {
            table.HasCheckConstraint(
                "ck_readings_consumption",
                "\"ConsumptionKwh\" >= 0");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.ConsumptionKwh)
            .HasPrecision(18, 4);

        builder.Property(x => x.CumulativeReading)
            .HasPrecision(18, 4);

        builder.HasIndex(x => new { x.MeterId, x.Timestamp })
            .IsUnique();

        builder.HasOne(x => x.Meter)
            .WithMany(x => x.Readings)
            .HasForeignKey(x => x.MeterId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}


public class BillConfiguration
    : IEntityTypeConfiguration<Bill>
{
    public void Configure(EntityTypeBuilder<Bill> builder)
    {
        builder.ToTable("bills", table =>
        {
            table.HasCheckConstraint(
                "ck_bills_amount",
                "\"Amount\" >= 0");

            table.HasCheckConstraint(
                "ck_bills_period",
                "\"PeriodEnd\" >= \"PeriodStart\"");

            table.HasCheckConstraint(
                "ck_bills_phase3_charges",
                """
                "LateFee" >= 0 AND
                ("EnergyCharge" IS NULL OR "EnergyCharge" >= 0) AND
                ("FixedCharge" IS NULL OR "FixedCharge" >= 0) AND
                ("TaxAmount" IS NULL OR "TaxAmount" >= 0)
                """);

            table.HasCheckConstraint(
                "ck_bills_phase3_total",
                """
                "TariffVersion" IS NULL OR
                (
                    "EnergyCharge" IS NOT NULL AND
                    "FixedCharge" IS NOT NULL AND
                    "TaxAmount" IS NOT NULL AND
                    "Amount" =
                        "EnergyCharge" +
                        "FixedCharge" +
                        "TaxAmount" +
                        "LateFee"
                )
                """);
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasMaxLength(64);

        builder.Property(x => x.BillNumber)
            .HasMaxLength(100)
            .IsRequired();

        builder.HasIndex(x => x.BillNumber)
            .IsUnique();

        builder.Property(x => x.Amount)
            .HasPrecision(18, 2);

        builder.Property(x => x.ConsumptionKwh)
            .HasPrecision(18, 4);

        builder.Property(x => x.EnergyCharge)
            .HasPrecision(18, 2);

        builder.Property(x => x.FixedCharge)
            .HasPrecision(18, 2);

        builder.Property(x => x.TaxAmount)
            .HasPrecision(18, 2);

        builder.Property(x => x.LateFee)
            .HasPrecision(18, 2)
            .HasDefaultValue(0m);

        builder.Property(x => x.Slab1Units)
            .HasPrecision(18, 4);

        builder.Property(x => x.Slab2Units)
            .HasPrecision(18, 4);

        builder.Property(x => x.Slab3Units)
            .HasPrecision(18, 4);

        builder.Property(x => x.Slab1Charge)
            .HasPrecision(18, 2);

        builder.Property(x => x.Slab2Charge)
            .HasPrecision(18, 2);

        builder.Property(x => x.Slab3Charge)
            .HasPrecision(18, 2);

        builder.Property(x => x.TariffVersion)
            .HasMaxLength(50);

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Meter)
            .WithMany(x => x.Bills)
            .HasForeignKey(x => x.MeterId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Zone)
            .WithMany()
            .HasForeignKey(x => x.ZoneId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.GeneratedBy)
            .WithMany()
            .HasForeignKey(x => x.GeneratedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new
        {
            x.ZoneId,
            x.PeriodStart
        });

        builder.HasIndex(x => new
        {
            x.UserId,
            x.PeriodStart
        });

        builder.HasIndex(x => new
        {
            x.MeterId,
            x.PeriodStart
        }).IsUnique();

        builder.HasIndex(x => new
        {
            x.Status,
            x.DueDate
        });
    }
}



public class BillDayConfiguration
    : IEntityTypeConfiguration<BillDay>
{
    public void Configure(
        EntityTypeBuilder<BillDay> builder)
    {
        builder.ToTable("bill_days", table =>
        {
            table.HasCheckConstraint(
                "ck_bill_days_phase3_total",
                """
                (
                    "EnergyCharge" IS NULL AND
                    "FixedCharge" IS NULL AND
                    "TaxAmount" IS NULL AND
                    "LateFee" IS NULL
                )
                OR
                (
                    "EnergyCharge" IS NOT NULL AND
                    "FixedCharge" IS NOT NULL AND
                    "TaxAmount" IS NOT NULL AND
                    "LateFee" IS NOT NULL AND
                    "Cost" =
                        "EnergyCharge" +
                        "FixedCharge" +
                        "TaxAmount" +
                        "LateFee"
                )
                """);
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.ConsumptionKwh)
            .HasPrecision(18, 4);

        builder.Property(x => x.Cost)
            .HasPrecision(18, 2);

        builder.Property(x => x.Reading)
            .HasPrecision(18, 4);

        builder.Property(x => x.EnergyCharge)
            .HasPrecision(18, 2);

        builder.Property(x => x.FixedCharge)
            .HasPrecision(18, 2);

        builder.Property(x => x.TaxAmount)
            .HasPrecision(18, 2);

        builder.Property(x => x.LateFee)
            .HasPrecision(18, 2);

        builder.Property(x => x.Notes)
            .HasMaxLength(500);

        builder.HasIndex(x => new
        {
            x.BillId,
            x.Date
        }).IsUnique();

        builder.HasOne(x => x.Bill)
            .WithMany(x => x.BillDays)
            .HasForeignKey(x => x.BillId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}


public class AlertConfiguration : IEntityTypeConfiguration<Alert>
{
    public void Configure(EntityTypeBuilder<Alert> builder)
    {
        builder.ToTable("alerts");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasMaxLength(64);

        builder.Property(x => x.Title)
            .HasMaxLength(250)
            .IsRequired();

        builder.Property(x => x.Type).HasMaxLength(100);

        builder.Property(x => x.Severity)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.HasOne(x => x.Zone)
            .WithMany()
            .HasForeignKey(x => x.ZoneId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Meter)
            .WithMany()
            .HasForeignKey(x => x.MeterId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new
        {
            x.ZoneId,
            x.Severity,
            x.Status
        });
        builder.Property(x => x.RuleKey)
            .HasMaxLength(100);

        builder.Property(x => x.ObservedValue)
            .HasPrecision(18, 4);

        builder.Property(x => x.ThresholdValue)
            .HasPrecision(18, 4);

        builder.Property(x => x.ResolutionNote)
            .HasMaxLength(2000);

        builder.HasOne(x => x.AcknowledgedBy)
            .WithMany()
            .HasForeignKey(x => x.AcknowledgedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ResolvedBy)
            .WithMany()
            .HasForeignKey(x => x.ResolvedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new
        {
            x.MeterId,
            x.RuleKey
        })
        .IsUnique()
        .HasFilter(
            "\"MeterId\" IS NOT NULL AND " +
            "\"RuleKey\" IS NOT NULL AND " +
            "\"Status\" IN ('Open', 'Acknowledged')");

        builder.HasIndex(x => new
        {
            x.ZoneId,
            x.Status,
            x.Severity
        });
    }
}

public class NotificationConfiguration
    : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("notifications");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasMaxLength(64);

        builder.Property(x => x.Title)
            .HasMaxLength(250)
            .IsRequired();

        builder.Property(x => x.Type)
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Alert)
            .WithMany()
            .HasForeignKey(x => x.AlertId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new
        {
            x.UserId,
            x.IsRead,
            x.CreatedAt
        });
    }
}

public class AuditLogConfiguration
    : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("audit_logs");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).HasMaxLength(64);

        builder.Property(x => x.Action).HasMaxLength(100);

        builder.Property(x => x.ResourceType).HasMaxLength(100);

        builder.Property(x => x.ResourceId).HasMaxLength(100);

        builder.Property(x => x.Result).HasMaxLength(50);

        builder.Property(x => x.OldValues).HasColumnType("jsonb");

        builder.Property(x => x.NewValues).HasColumnType("jsonb");

        builder.HasOne(x => x.Actor)
            .WithMany()
            .HasForeignKey(x => x.ActorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Zone)
            .WithMany()
            .HasForeignKey(x => x.ZoneId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.CreatedAt);

        builder.HasIndex(x => new
        {
            x.ResourceType,
            x.ResourceId
        });
    }
}

public class PasswordResetTokenConfiguration
    : IEntityTypeConfiguration<PasswordResetToken>
{
    public void Configure(
        EntityTypeBuilder<PasswordResetToken> builder)
    {
        builder.ToTable("password_reset_tokens");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.TokenHash)
            .HasMaxLength(128)
            .IsRequired();

        builder.HasIndex(x => x.TokenHash).IsUnique();

        builder.HasIndex(x => new { x.UserId, x.ExpiresAt });

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class UserSettingsConfiguration
    : IEntityTypeConfiguration<UserSettings>
{
    public void Configure(EntityTypeBuilder<UserSettings> builder)
    {
        builder.ToTable("user_settings");

        builder.HasKey(x => x.UserId);

        builder.Property(x => x.Theme)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(x => x.Language).HasMaxLength(10);

        builder.HasOne(x => x.User)
            .WithOne(x => x.Settings)
            .HasForeignKey<UserSettings>(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class ZoneSettingsConfiguration
    : IEntityTypeConfiguration<ZoneSettings>
{
    public void Configure(
        EntityTypeBuilder<ZoneSettings> builder)
    {
        builder.ToTable("zone_settings", table =>
        {
            table.HasCheckConstraint(
                "ck_zone_thresholds",
                "\"LowConsumptionThreshold\" >= 0 AND " +
                "\"HighConsumptionThreshold\" >= " +
                "\"LowConsumptionThreshold\"");

            table.HasCheckConstraint(
                "ck_zone_frequency",
                "\"AbnormalReadingFrequency\" > 0 AND " +
                "\"InactiveMeterDays\" > 0");
        });

        builder.HasKey(x => x.ZoneId);

        builder.Property(x => x.HighConsumptionThreshold)
            .HasPrecision(18, 4);

        builder.Property(x => x.LowConsumptionThreshold)
            .HasPrecision(18, 4);

        builder.HasOne(x => x.Zone)
            .WithOne(x => x.Settings)
            .HasForeignKey<ZoneSettings>(x => x.ZoneId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class EnterpriseSettingsConfiguration
    : IEntityTypeConfiguration<EnterpriseSettings>
{
    public void Configure(
        EntityTypeBuilder<EnterpriseSettings> builder)
    {
        builder.ToTable("enterprise_settings", table =>
        {
            table.HasCheckConstraint(
                "ck_enterprise_singleton",
                "\"Id\" = 1");

            table.HasCheckConstraint(
                "ck_enterprise_timeouts",
                "\"SessionTimeoutMinutes\" > 0 AND " +
                "\"PasswordResetExpiryMinutes\" > 0");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.DefaultLanguage)
            .HasMaxLength(10);

        builder.Property(x => x.TimeZone).HasMaxLength(100);

        builder.Property(x => x.Currency).HasMaxLength(10);
    }
}

public class UserStatusHistoryConfiguration
    : IEntityTypeConfiguration<UserStatusHistory>
{
    public void Configure(
        EntityTypeBuilder<UserStatusHistory> builder)
    {
        builder.ToTable("user_status_history");

        builder.HasKey(x => x.Id);

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ChangedBy)
            .WithMany()
            .HasForeignKey(x => x.ChangedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.UserId, x.ChangedAt });
    }
}

public class UserSessionConfiguration
    : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> builder)
    {
        builder.ToTable("user_sessions");

        builder.HasKey(x => x.Id);

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.UserId, x.RevokedAt });

        builder.HasIndex(x => x.ExpiresAt);
    }
}

public class NotificationDeliveryLogConfiguration
    : IEntityTypeConfiguration<NotificationDeliveryLog>
{
    public void Configure(
        EntityTypeBuilder<NotificationDeliveryLog> builder)
    {
        builder.ToTable("notification_delivery_logs");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Channel)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(x => x.Recipient)
            .HasMaxLength(254);

        builder.Property(x => x.Subject)
            .HasMaxLength(250);

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Notification)
            .WithMany()
            .HasForeignKey(x => x.NotificationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.Status, x.CreatedAt });
    }
}
