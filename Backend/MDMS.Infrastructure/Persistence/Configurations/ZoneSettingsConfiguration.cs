using MDMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Infrastructure.Persistence.Configurations;

internal sealed class ZoneSettingsConfiguration : IEntityTypeConfiguration<ZoneSettings>
{
    public void Configure(EntityTypeBuilder<ZoneSettings> builder)
    {
        builder.HasKey(s => s.Id);

        builder.Property(s => s.HighConsumptionThresholdKwh)
            .HasPrecision(18, 4);

        builder.Property(s => s.LowConsumptionThresholdKwh)
            .HasPrecision(18, 4);

        builder.Property(s => s.UpdatedUtc)
            .IsRequired()
            .IsConcurrencyToken();

        builder.HasIndex(s => s.ZoneId)
            .IsUnique();

        builder.HasOne(s => s.Zone)
            .WithOne(z => z.Settings)
            .HasForeignKey<ZoneSettings>(s => s.ZoneId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
