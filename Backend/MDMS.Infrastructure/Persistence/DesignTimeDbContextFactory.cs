using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MDMS.Infrastructure.Persistence;

/// <summary>
/// Design-time factory enabling EF Core CLI tools to scaffold migrations without requiring live database credentials.
/// </summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<MdmsDbContext>
{
    public MdmsDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<MdmsDbContext>();
        optionsBuilder.UseNpgsql(
            "Host=localhost;Port=5432;Database=cs_mdms_db;Username=postgres;Password=design_time_only",
            npgsql => npgsql.MigrationsAssembly(typeof(MdmsDbContext).Assembly.FullName));

        return new MdmsDbContext(optionsBuilder.Options);
    }
}
