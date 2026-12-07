using MDMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Infrastructure.Persistence.Configurations;

internal sealed class MeterReadingConfiguration : IEntityTypeConfiguration<MeterReading>
{
    public void Configure(EntityTypeBuilder<MeterReading> builder)
    {
        builder.HasKey(r => r.Id);

        builder.Property(r => r.ValueKwh)
            .HasPrecision(18, 4)
            .IsRequired();

        builder.Property(r => r.Timestamp)
            .IsRequired();

        builder.Property(r => r.Source)
            .HasMaxLength(100);

        builder.Property(r => r.Notes)
            .HasMaxLength(500);

        builder.HasIndex(r => new { r.MeterId, r.Timestamp });

        builder.HasOne(r => r.Meter)
            .WithMany(m => m.Readings)
            .HasForeignKey(r => r.MeterId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
