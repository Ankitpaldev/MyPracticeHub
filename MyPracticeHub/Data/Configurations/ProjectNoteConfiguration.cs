using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyPracticeHub.Models.Entities;

namespace MyPracticeHub.Data.Configurations;

public sealed class ProjectNoteConfiguration : IEntityTypeConfiguration<ProjectNote>
{
    public void Configure(EntityTypeBuilder<ProjectNote> builder)
    {
        builder.ToTable("ProjectNotes");

        builder.HasKey(n => n.Id);

        builder.Property(n => n.Title)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(n => n.Content)
            .IsRequired()
            .HasMaxLength(4000);

        builder.Property(n => n.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.Property(n => n.UpdatedAt)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.HasIndex(n => new { n.PracticeProjectId, n.CreatedAt });

        builder.HasOne(n => n.PracticeProject)
            .WithMany(p => p.Notes)
            .HasForeignKey(n => n.PracticeProjectId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
