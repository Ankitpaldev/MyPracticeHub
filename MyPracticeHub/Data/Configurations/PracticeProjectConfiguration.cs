using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyPracticeHub.Models.Entities;

namespace MyPracticeHub.Data.Configurations;

public sealed class PracticeProjectConfiguration : IEntityTypeConfiguration<PracticeProject>
{
    public void Configure(EntityTypeBuilder<PracticeProject> builder)
    {
        builder.ToTable("PracticeProjects", t =>
        {
            t.HasCheckConstraint("CK_PracticeProjects_Progress", "[ProgressPercentage] >= 0 AND [ProgressPercentage] <= 100");
        });

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(p => p.Description)
            .IsRequired()
            .HasMaxLength(2000);

        builder.Property(p => p.LearningNotes)
            .HasMaxLength(4000);

        builder.Property(p => p.RepositoryUrl)
            .HasMaxLength(300);

        builder.Property(p => p.DemoUrl)
            .HasMaxLength(300);

        builder.Property(p => p.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.Property(p => p.UpdatedAt)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.HasIndex(p => p.UserId);
        builder.HasIndex(p => p.CategoryId);
        builder.HasIndex(p => p.Status);
        builder.HasIndex(p => p.DifficultyLevel);
        builder.HasIndex(p => new { p.UserId, p.Status });

        builder.HasOne(p => p.Category)
            .WithMany(c => c.Projects)
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.User)
            .WithMany(u => u.Projects)
            .HasForeignKey(p => p.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
