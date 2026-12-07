using MDMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Infrastructure.Persistence.Configurations;

internal sealed class MeterConfiguration : IEntityTypeConfiguration<Meter>
{
    public void Configure(EntityTypeBuilder<Meter> builder)
    {
        builder.HasKey(m => m.Id);

        builder.Property(m => m.MeterNumber)
            .IsRequired()
            .HasMaxLength(64);

        builder.HasIndex(m => m.MeterNumber)
            .IsUnique();

        builder.Property(m => m.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(m => m.LastReadingKwh)
            .HasPrecision(18, 4);

        builder.Property(m => m.InstalledDate)
            .IsRequired();

        builder.Property(m => m.TariffCategory)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(m => m.Address)
            .IsRequired()
            .HasMaxLength(300);

        builder.Property(m => m.RowVersion)
            .IsRowVersion();

        builder.HasOne(m => m.Owner)
            .WithMany(u => u.OwnedMeters)
            .HasForeignKey(m => m.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(m => m.Zone)
            .WithMany(z => z.Meters)
            .HasForeignKey(m => m.ZoneId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
