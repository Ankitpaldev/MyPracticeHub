using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyPracticeHub.Models.Entities;

namespace MyPracticeHub.Data.Configurations;

public sealed class BackgroundJobConfiguration : IEntityTypeConfiguration<BackgroundJob>
{
    public void Configure(EntityTypeBuilder<BackgroundJob> builder)
    {
        builder.ToTable("BackgroundJobs", t =>
        {
            t.HasCheckConstraint("CK_BackgroundJobs_RetryCount", "[RetryCount] >= 0");
            t.HasCheckConstraint("CK_BackgroundJobs_MaxRetries", "[MaxRetries] >= 0");
            t.HasCheckConstraint("CK_BackgroundJobs_Priority", "[Priority] >= 0 AND [Priority] <= 100");
        });

        builder.HasKey(j => j.Id);

        builder.Property(j => j.JobType)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(j => j.Payload)
            .IsRequired();

        builder.Property(j => j.Status)
            .IsRequired();

        builder.Property(j => j.Priority)
            .ValueGeneratedNever();

        builder.Property(j => j.RetryCount)
            .ValueGeneratedNever();

        builder.Property(j => j.MaxRetries)
            .ValueGeneratedNever();

        builder.Property(j => j.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.Property(j => j.LastError)
            .HasMaxLength(4000);

        builder.Property(j => j.CorrelationId)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(j => j.IdempotencyKey)
            .HasMaxLength(128);

        builder.Property(j => j.LockedBy)
            .HasMaxLength(128);

        builder.Property(j => j.CreatedByUserId)
            .HasMaxLength(450);

        builder.Property(j => j.RowVersion)
            .IsRowVersion();

        // Supports ordered dequeuing of ready Pending jobs by Priority DESC, CreatedAt ASC.
        builder.HasIndex(j => new { j.Status, j.NextRetryAt, j.Priority, j.CreatedAt })
            .HasDatabaseName("IX_BackgroundJobs_Dequeue");

        // Supports stale-lease crash recovery queries on Processing jobs.
        builder.HasIndex(j => new { j.Status, j.LockedUntil })
            .HasDatabaseName("IX_BackgroundJobs_LockedUntil");

        builder.HasIndex(j => j.JobType);
        builder.HasIndex(j => j.CorrelationId);
        builder.HasIndex(j => j.CreatedAt);

        // Enforces idempotency across concurrent job submissions.
        builder.HasIndex(j => j.IdempotencyKey)
            .IsUnique()
            .HasFilter("[IdempotencyKey] IS NOT NULL");
    }
}
