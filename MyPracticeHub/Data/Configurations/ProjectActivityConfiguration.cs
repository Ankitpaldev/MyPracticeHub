using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyPracticeHub.Models.Entities;

namespace MyPracticeHub.Data.Configurations;

public sealed class ProjectActivityConfiguration : IEntityTypeConfiguration<ProjectActivity>
{
    public void Configure(EntityTypeBuilder<ProjectActivity> builder)
    {
        builder.ToTable("ProjectActivities");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Title)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(a => a.Description)
            .HasMaxLength(500);

        builder.Property(a => a.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.HasIndex(a => new { a.UserId, a.CreatedAt });
        builder.HasIndex(a => a.PracticeProjectId);

        builder.HasOne(a => a.PracticeProject)
            .WithMany(p => p.Activities)
            .HasForeignKey(a => a.PracticeProjectId)
            .OnDelete(DeleteBehavior.SetNull);

        // NoAction avoids SQL Server multiple cascade path conflicts alongside PracticeProject.
        builder.HasOne(a => a.User)
            .WithMany(u => u.Activities)
            .HasForeignKey(a => a.UserId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
