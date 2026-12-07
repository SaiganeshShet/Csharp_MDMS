using MDMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Infrastructure.Persistence.Configurations;

internal sealed class ZoneConfiguration : IEntityTypeConfiguration<Zone>
{
    public void Configure(EntityTypeBuilder<Zone> builder)
    {
        builder.HasKey(z => z.Id);

        builder.Property(z => z.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(z => z.Location)
            .IsRequired()
            .HasMaxLength(250);

        builder.Property(z => z.Pincode)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(z => z.Description)
            .HasMaxLength(1000);

        builder.Property(z => z.Latitude)
            .HasPrecision(9, 6);

        builder.Property(z => z.Longitude)
            .HasPrecision(9, 6);

        builder.Property(z => z.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(z => z.RowVersion)
            .IsRowVersion();

        builder.HasIndex(z => z.Name);

        builder.HasOne(z => z.AdminUser)
            .WithMany(u => u.AdministeredZones)
            .HasForeignKey(z => z.AdminUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
