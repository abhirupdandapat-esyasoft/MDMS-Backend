using MDMS.Api.Models;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Api.Data.Configurations;

public sealed class MeterCommandConfiguration
    : IEntityTypeConfiguration<MeterCommand>
{
    public void Configure(
        EntityTypeBuilder<MeterCommand> builder)
    {
        builder.ToTable(
            "meter_commands",
            table =>
            {
                table.HasCheckConstraint(
                    "CK_meter_commands_attempts",
                    "\"AttemptCount\" >= 0 AND " +
                    "\"MaxAttempts\" > 0 AND " +
                    "\"AttemptCount\" <= \"MaxAttempts\"");

                table.HasCheckConstraint(
                    "CK_meter_commands_type",
                    "\"CommandType\" IN " +
                    "('PingMeter', 'RequestLatestReading')");

                table.HasCheckConstraint(
                    "CK_meter_commands_status",
                    "\"Status\" IN " +
                    "('Pending', 'Queued', 'Processing', " +
                    "'Succeeded', 'Failed')");

                table.HasCheckConstraint(
                    "CK_meter_commands_completion",
                    "(" +
                    "\"Status\" IN ('Succeeded', 'Failed') " +
                    "AND \"CompletedAt\" IS NOT NULL" +
                    ") OR (" +
                    "\"Status\" IN " +
                    "('Pending', 'Queued', 'Processing') " +
                    "AND \"CompletedAt\" IS NULL" +
                    ")");

                table.HasCheckConstraint(
                    "CK_meter_commands_processing_lease",
                    "\"Status\" <> 'Processing' OR (" +
                    "\"WorkerId\" IS NOT NULL AND " +
                    "\"ProcessingToken\" IS NOT NULL AND " +
                    "\"LeaseExpiresAt\" IS NOT NULL)");
            });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasMaxLength(64);

        builder.Property(x => x.BulkCommandRequestId)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(x => x.MeterId)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(x => x.ZoneId)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(x => x.CommandType)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.AttemptCount)
            .HasDefaultValue(0);

        builder.Property(x => x.WorkerId)
            .HasMaxLength(100);

        builder.Property(x => x.ProcessingToken)
            .HasMaxLength(64);

        builder.Property(x => x.ResultJson)
            .HasColumnType("jsonb");

        builder.Property(x => x.ErrorCode)
            .HasMaxLength(100);

        builder.Property(x => x.ErrorMessage)
            .HasMaxLength(2000);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .IsRequired();

        builder.HasOne(x => x.BulkCommandRequest)
            .WithMany(x => x.Commands)
            .HasForeignKey(x => x.BulkCommandRequestId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Meter)
            .WithMany()
            .HasForeignKey(x => x.MeterId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Zone)
            .WithMany()
            .HasForeignKey(x => x.ZoneId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new
        {
            x.BulkCommandRequestId,
            x.MeterId
        })
        .IsUnique();

        builder.HasIndex(x => new
        {
            x.BulkCommandRequestId,
            x.Status
        });

        builder.HasIndex(x => new
        {
            x.ZoneId,
            x.Status,
            x.CreatedAt
        });

        builder.HasIndex(x => new
        {
            x.MeterId,
            x.CreatedAt
        });

        builder.HasIndex(x => new
        {
            x.Status,
            x.LeaseExpiresAt
        });

        builder.HasIndex(x => new
        {
            x.Status,
            x.NextAttemptAt
        });
    }
}
