using MDMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MDMS.Infrastructure.Persistence.Configurations;

internal sealed class EnterpriseSettingsConfiguration : IEntityTypeConfiguration<EnterpriseSettings>
{
    public void Configure(EntityTypeBuilder<EnterpriseSettings> builder)
    {
        builder.HasKey(s => s.Id);

        builder.Property(s => s.TimeZone)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(s => s.DefaultLanguage)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(s => s.Currency)
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(s => s.UpdatedUtc)
            .IsRequired()
            .IsConcurrencyToken();
    }
}
