using MDMS.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Api.Data.Configurations;

public class PaymentOrderConfiguration
    : IEntityTypeConfiguration<PaymentOrder>
{
    public void Configure(
        EntityTypeBuilder<PaymentOrder> builder)
    {
        builder.ToTable("payment_orders", table =>
        {
            table.HasCheckConstraint(
                "ck_payment_orders_amount",
                """
                "Amount" > 0 AND
                "AmountInPaise" > 0 AND
                "AmountInPaise" = "Amount" * 100
                """);

            table.HasCheckConstraint(
                "ck_payment_orders_currency",
                "\"Currency\" = 'INR'");

            table.HasCheckConstraint(
                "ck_payment_orders_test_mode",
                "\"IsTestMode\" = TRUE");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasMaxLength(64);

        builder.HasAlternateKey(x => new
        {
            x.Id,
            x.BillId
        });

        builder.Property(x => x.RazorpayOrderId)
            .HasMaxLength(100);

        builder.HasIndex(x => x.RazorpayOrderId)
            .IsUnique();

        builder.Property(x => x.Receipt)
            .HasMaxLength(40)
            .IsRequired();

        builder.HasIndex(x => x.Receipt)
            .IsUnique();

        builder.Property(x => x.IdempotencyKey)
            .HasMaxLength(100)
            .IsRequired();

        builder.HasIndex(x => x.IdempotencyKey)
            .IsUnique();

        builder.Property(x => x.Amount)
            .HasPrecision(18, 2);

        builder.Property(x => x.Currency)
            .HasMaxLength(3)
            .IsRequired();

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(40);

        builder.Property(x => x.FailureReason)
            .HasMaxLength(1000);

        builder.HasOne(x => x.Bill)
            .WithMany(x => x.PaymentOrders)
            .HasForeignKey(x => x.BillId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.RequestedBy)
            .WithMany()
            .HasForeignKey(x => x.RequestedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new
        {
            x.BillId,
            x.Status
        });

        builder.HasIndex(x => x.BillId)
            .IsUnique()
            .HasFilter(
                "\"Status\" IN " +
                "('Creating', 'Created', 'Attempted', " +
                "'RequiresReconciliation')");
    }
}

public class PaymentConfiguration
    : IEntityTypeConfiguration<Payment>
{
    public void Configure(
        EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("payments", table =>
        {
            table.HasCheckConstraint(
                "ck_payments_amount",
                """
                "Amount" > 0 AND
                "AmountInPaise" > 0 AND
                "AmountInPaise" = "Amount" * 100
                """);

            table.HasCheckConstraint(
                "ck_payments_currency",
                "\"Currency\" = 'INR'");

            table.HasCheckConstraint(
                "ck_payments_test_mode",
                "\"IsTestMode\" = TRUE");

            table.HasCheckConstraint(
                "ck_payments_settlement",
                """
                "SettlesBill" = FALSE OR
                (
                    "Status" IN ('Captured', 'Refunded') AND
                    "SignatureVerified" = TRUE AND
                    "CapturedAt" IS NOT NULL AND
                    "VerifiedAt" IS NOT NULL
                )
                """);
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasMaxLength(64);

        builder.Property(x => x.RazorpayPaymentId)
            .HasMaxLength(100)
            .IsRequired();

        builder.HasIndex(x => x.RazorpayPaymentId)
            .IsUnique();

        builder.Property(x => x.ReceiptNumber)
            .HasMaxLength(100);

        builder.HasIndex(x => x.ReceiptNumber)
            .IsUnique();

        builder.Property(x => x.Amount)
            .HasPrecision(18, 2);

        builder.Property(x => x.Currency)
            .HasMaxLength(3)
            .IsRequired();

        builder.Property(x => x.Method)
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(x => x.FailureCode)
            .HasMaxLength(100);

        builder.Property(x => x.FailureReason)
            .HasMaxLength(1000);

        builder.HasOne(x => x.PaymentOrder)
            .WithMany(x => x.Payments)
            .HasForeignKey(x => new
            {
                x.PaymentOrderId,
                x.BillId
            })
            .HasPrincipalKey(x => new
            {
                x.Id,
                x.BillId
            })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Bill)
            .WithMany()
            .HasForeignKey(x => x.BillId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.BillId)
            .IsUnique()
            .HasFilter("\"SettlesBill\" = TRUE");

        builder.HasIndex(x => new
        {
            x.Status,
            x.CreatedAt
        });
    }
}

public class PaymentWebhookEventConfiguration
    : IEntityTypeConfiguration<PaymentWebhookEvent>
{
    public void Configure(
        EntityTypeBuilder<PaymentWebhookEvent> builder)
    {
        builder.ToTable("payment_webhook_events");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasMaxLength(64);

        builder.Property(x => x.ProviderEventId)
            .HasMaxLength(150)
            .IsRequired();

        builder.HasIndex(x => x.ProviderEventId)
            .IsUnique();

        builder.Property(x => x.EventType)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.RazorpayOrderId)
            .HasMaxLength(100);

        builder.Property(x => x.RazorpayPaymentId)
            .HasMaxLength(100);

        builder.Property(x => x.PayloadHash)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(x => x.ErrorMessage)
            .HasMaxLength(1000);

        builder.HasIndex(x => x.RazorpayOrderId);

        builder.HasIndex(x => x.RazorpayPaymentId);

        builder.HasIndex(x => new
        {
            x.Status,
            x.ReceivedAt
        });
    }
}

public class CustomerBudgetConfiguration
    : IEntityTypeConfiguration<CustomerBudget>
{
    public void Configure(
        EntityTypeBuilder<CustomerBudget> builder)
    {
        builder.ToTable("customer_budgets", table =>
        {
            table.HasCheckConstraint(
                "ck_customer_budgets_limit",
                "\"MonthlyLimit\" > 0");

            table.HasCheckConstraint(
                "ck_customer_budgets_warning",
                "\"WarningPercentage\" BETWEEN 1 AND 100");

            table.HasCheckConstraint(
                "ck_customer_budgets_month",
                "EXTRACT(DAY FROM \"MonthStart\") = 1");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasMaxLength(64);

        builder.Property(x => x.MonthlyLimit)
            .HasPrecision(18, 2);

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new
        {
            x.UserId,
            x.MonthStart
        }).IsUnique();
    }
}

public class RolePermissionConfiguration
    : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(
        EntityTypeBuilder<RolePermission> builder)
    {
        builder.ToTable("role_permissions");

        builder.HasKey(x => new
        {
            x.Role,
            x.PermissionKey
        });

        builder.Property(x => x.Role)
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(x => x.PermissionKey)
            .HasMaxLength(100)
            .IsRequired();

        builder.HasOne(x => x.UpdatedBy)
            .WithMany()
            .HasForeignKey(x => x.UpdatedById)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ScheduledJobExecutionConfiguration
    : IEntityTypeConfiguration<ScheduledJobExecution>
{
    public void Configure(
        EntityTypeBuilder<ScheduledJobExecution> builder)
    {
        builder.ToTable(
            "scheduled_job_executions",
            table =>
            {
                table.HasCheckConstraint(
                    "ck_scheduled_jobs_counts",
                    """
                    "AttemptCount" > 0 AND
                    "ProcessedCount" >= 0
                    """);
            });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasMaxLength(64);

        builder.Property(x => x.JobName)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.ExecutionKey)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(x => x.ErrorMessage)
            .HasMaxLength(2000);

        builder.Property(x => x.WorkerId)
            .HasMaxLength(100);

        builder.HasIndex(x => new
        {
            x.JobName,
            x.ExecutionKey
        }).IsUnique();

        builder.HasIndex(x => new
        {
            x.Status,
            x.LeaseExpiresAt
        });
    }
}
