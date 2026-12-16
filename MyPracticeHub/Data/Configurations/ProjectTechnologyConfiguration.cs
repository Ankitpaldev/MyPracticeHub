using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyPracticeHub.Models.Entities;

namespace MyPracticeHub.Data.Configurations;

public sealed class ProjectTechnologyConfiguration : IEntityTypeConfiguration<ProjectTechnology>
{
    public void Configure(EntityTypeBuilder<ProjectTechnology> builder)
    {
        builder.ToTable("ProjectTechnologies");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Name)
            .IsRequired()
            .HasMaxLength(80);

        builder.Property(t => t.Version)
            .HasMaxLength(40);

        builder.Property(t => t.CategoryTag)
            .HasMaxLength(50);

        builder.Property(t => t.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.HasIndex(t => new { t.PracticeProjectId, t.Name }).IsUnique();
        builder.HasIndex(t => t.Name);

        builder.HasOne(t => t.PracticeProject)
            .WithMany(p => p.Technologies)
            .HasForeignKey(t => t.PracticeProjectId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
