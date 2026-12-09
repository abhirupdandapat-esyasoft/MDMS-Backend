using MDMS.Api.Models;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Api.Data.Configurations;

public sealed class CommandOutboxMessageConfiguration
    : IEntityTypeConfiguration<CommandOutboxMessage>
{
    public void Configure(
        EntityTypeBuilder<CommandOutboxMessage> builder)
    {
        builder.ToTable(
            "command_outbox_messages",
            table =>
            {
                table.HasCheckConstraint(
                    "CK_command_outbox_publish_attempts",
                    "\"PublishAttempts\" >= 0");
            });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasMaxLength(64);

        builder.Property(x => x.MeterCommandId)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(x => x.MessageType)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.PayloadJson)
            .HasColumnType("jsonb")
            .IsRequired();

        builder.Property(x => x.PublisherId)
            .HasMaxLength(100);

        builder.Property(x => x.PublishToken)
            .HasMaxLength(64);

        builder.Property(x => x.LastError)
            .HasMaxLength(2000);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.AvailableAt)
            .IsRequired();

        builder.HasOne(x => x.MeterCommand)
            .WithMany(x => x.OutboxMessages)
            .HasForeignKey(x => x.MeterCommandId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new
        {
            x.AvailableAt,
            x.CreatedAt
        })
        .HasFilter("\"PublishedAt\" IS NULL");

        builder.HasIndex(x => new
        {
            x.MeterCommandId,
            x.MessageType
        })
        .IsUnique()
        .HasFilter("\"PublishedAt\" IS NULL");

        builder.HasIndex(x => new
        {
            x.PublishedAt,
            x.CreatedAt
        });

        builder.HasIndex(x => x.LeaseExpiresAt)
            .HasFilter("\"PublishedAt\" IS NULL");
    }
}
