using MDMS.Api.Models;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Api.Data.Configurations;

public sealed class ScheduledJobExecutionConfiguration
    : IEntityTypeConfiguration<ScheduledJobExecution>
{
    public void Configure(
        EntityTypeBuilder<ScheduledJobExecution> builder)
    {
        builder.ToTable("scheduled_job_executions", table =>
        {
            table.HasCheckConstraint(
                "ck_scheduled_jobs_counts",
                "\"AttemptCount\" > 0 AND\r\n\"ProcessedCount\" >= 0");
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
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.WorkerId)
            .HasMaxLength(100);

        builder.Property(x => x.ErrorMessage)
            .HasMaxLength(2000);

        builder.HasIndex(x => new
        {
            x.JobName,
            x.ExecutionKey
        })
        .IsUnique();

        builder.HasIndex(x => new
        {
            x.Status,
            x.LeaseExpiresAt
        });
    }
}