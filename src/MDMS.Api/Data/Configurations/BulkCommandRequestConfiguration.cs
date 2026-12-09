using MDMS.Api.Models;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Api.Data.Configurations;

public sealed class BulkCommandRequestConfiguration
    : IEntityTypeConfiguration<BulkCommandRequest>
{
    public void Configure(
        EntityTypeBuilder<BulkCommandRequest> builder)
    {
        builder.ToTable(
            "bulk_command_requests",
            table =>
            {
                table.HasCheckConstraint(
                    "CK_bulk_command_requests_total",
                    "\"TotalCommands\" > 0");

                table.HasCheckConstraint(
                    "CK_bulk_command_requests_type",
                    "\"CommandType\" IN " +
                    "('PingMeter', 'RequestLatestReading')");
            });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasMaxLength(64);

        builder.Property(x => x.RequestNumber)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.RequestedById)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(x => x.ZoneId)
            .HasMaxLength(64);

        builder.Property(x => x.CommandType)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.IdempotencyKey)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.RequestHash)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasMaxLength(1000);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.HasOne(x => x.RequestedBy)
            .WithMany()
            .HasForeignKey(x => x.RequestedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Zone)
            .WithMany()
            .HasForeignKey(x => x.ZoneId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.RequestNumber)
            .IsUnique();

        builder.HasIndex(x => new
        {
            x.RequestedById,
            x.IdempotencyKey
        })
        .IsUnique();

        builder.HasIndex(x => new
        {
            x.RequestedById,
            x.CreatedAt
        });

        builder.HasIndex(x => new
        {
            x.ZoneId,
            x.CreatedAt
        });

        builder.HasIndex(x => x.CreatedAt);
    }
}
