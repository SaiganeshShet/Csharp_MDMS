using MDMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Infrastructure.Persistence.Configurations;

internal sealed class ImportJobConfiguration : IEntityTypeConfiguration<ImportJob>
{
    public void Configure(EntityTypeBuilder<ImportJob> builder)
    {
        builder.HasKey(j => j.Id);

        builder.Property(j => j.FileName)
            .IsRequired()
            .HasMaxLength(260);

        builder.Property(j => j.ImportType)
            .IsRequired()
            .HasMaxLength(30);

        builder.Property(j => j.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(j => j.CreatedUtc)
            .IsRequired();

        builder.HasIndex(j => new { j.ZoneId, j.CreatedUtc });

        builder.HasOne(j => j.Zone)
            .WithMany(z => z.ImportJobs)
            .HasForeignKey(j => j.ZoneId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(j => j.UploadedByUser)
            .WithMany()
            .HasForeignKey(j => j.UploadedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
