using MDMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Infrastructure.Persistence.Configurations;

internal sealed class ImportJobRowConfiguration : IEntityTypeConfiguration<ImportJobRow>
{
    public void Configure(EntityTypeBuilder<ImportJobRow> builder)
    {
        builder.HasKey(r => r.Id);

        builder.Property(r => r.MeterNumber)
            .HasMaxLength(64);

        builder.Property(r => r.ReadingValueKwh)
            .HasPrecision(18, 4);

        builder.Property(r => r.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(r => r.ErrorMessage)
            .HasMaxLength(1000);

        builder.Property(r => r.RawData)
            .HasMaxLength(2000);

        builder.HasIndex(r => new { r.ImportJobId, r.RowNumber });

        builder.HasOne(r => r.ImportJob)
            .WithMany(j => j.Rows)
            .HasForeignKey(r => r.ImportJobId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
