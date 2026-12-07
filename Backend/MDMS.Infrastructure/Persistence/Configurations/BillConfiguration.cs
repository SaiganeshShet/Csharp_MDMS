using MDMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Infrastructure.Persistence.Configurations;

internal sealed class BillConfiguration : IEntityTypeConfiguration<Bill>
{
    public void Configure(EntityTypeBuilder<Bill> builder)
    {
        builder.HasKey(b => b.Id);

        builder.Property(b => b.Month)
            .IsRequired()
            .HasMaxLength(7);

        builder.Property(b => b.Amount)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(b => b.DueDate)
            .IsRequired();

        builder.Property(b => b.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.HasIndex(b => new { b.MeterId, b.Month })
            .IsUnique();

        builder.HasIndex(b => new { b.CustomerId, b.Month });

        builder.HasOne(b => b.Customer)
            .WithMany(u => u.Bills)
            .HasForeignKey(b => b.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.Meter)
            .WithMany(m => m.Bills)
            .HasForeignKey(b => b.MeterId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
