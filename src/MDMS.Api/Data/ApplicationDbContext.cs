
using MDMS.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();

    public DbSet<Zone> Zones => Set<Zone>();

    public DbSet<Meter> Meters => Set<Meter>();

    public DbSet<MeterReading> MeterReadings
        => Set<MeterReading>();

    public DbSet<Bill> Bills => Set<Bill>();

    public DbSet<BillDay> BillDays => Set<BillDay>();

    public DbSet<Alert> Alerts => Set<Alert>();

    public DbSet<Notification> Notifications
        => Set<Notification>();

    public DbSet<AuditLog> AuditLogs
        => Set<AuditLog>();

    public DbSet<PasswordResetToken> PasswordResetTokens
        => Set<PasswordResetToken>();

    public DbSet<UserSettings> UserSettings
        => Set<UserSettings>();

    public DbSet<ZoneSettings> ZoneSettings
        => Set<ZoneSettings>();

    public DbSet<EnterpriseSettings> EnterpriseSettings
        => Set<EnterpriseSettings>();

    public DbSet<UserStatusHistory> UserStatusHistory
        => Set<UserStatusHistory>();

    public DbSet<UserSession> UserSessions
        => Set<UserSession>();

    public DbSet<NotificationDeliveryLog>
        NotificationDeliveryLogs
        => Set<NotificationDeliveryLog>();

    public DbSet<PaymentOrder> PaymentOrders
        => Set<PaymentOrder>();

    public DbSet<Payment> Payments
        => Set<Payment>();

    public DbSet<PaymentWebhookEvent> PaymentWebhookEvents
        => Set<PaymentWebhookEvent>();

    public DbSet<CustomerBudget> CustomerBudgets
        => Set<CustomerBudget>();

    public DbSet<RolePermission> RolePermissions
        => Set<RolePermission>();

    public DbSet<ScheduledJobExecution> ScheduledJobExecutions
        => Set<ScheduledJobExecution>();

    public DbSet<BulkCommandRequest> BulkCommandRequests
        => Set<BulkCommandRequest>();

    public DbSet<MeterCommand> MeterCommands
        => Set<MeterCommand>();

    public DbSet<CommandOutboxMessage> CommandOutboxMessages
        => Set<CommandOutboxMessage>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasCollation(
            "mdms_email_ci",
            locale: "und-u-ks-level2",
            provider: "icu",
            deterministic: false);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(ApplicationDbContext).Assembly);
    }
}
