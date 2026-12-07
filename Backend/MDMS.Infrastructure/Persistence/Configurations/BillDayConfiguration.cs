using MDMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Infrastructure.Persistence.Configurations;

internal sealed class BillDayConfiguration : IEntityTypeConfiguration<BillDay>
{
    public void Configure(EntityTypeBuilder<BillDay> builder)
    {
        builder.HasKey(d => d.Id);

        builder.Property(d => d.Date)
            .IsRequired();

        builder.Property(d => d.Reading)
            .HasPrecision(18, 4)
            .IsRequired();

        builder.Property(d => d.Consumption)
            .HasPrecision(18, 4)
            .IsRequired();

        builder.Property(d => d.Cost)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.HasIndex(d => new { d.BillId, d.Date });

        builder.HasOne(d => d.Bill)
            .WithMany(b => b.BillDays)
            .HasForeignKey(d => d.BillId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
