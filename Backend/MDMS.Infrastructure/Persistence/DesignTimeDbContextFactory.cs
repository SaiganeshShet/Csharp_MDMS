using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

[assembly: Microsoft.Extensions.Configuration.UserSecrets.UserSecretsId("9474e0c0-4394-4913-8994-2f64e9de170c")]

namespace MDMS.Infrastructure.Persistence;

/// <summary>
/// Design-time factory that uses the API project's normal configuration sources.
/// </summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<MdmsDbContext>
{
    public MdmsDbContext CreateDbContext(string[] args)
    {
        var apiProjectPath = FindApiProjectPath();
        var configuration = new ConfigurationBuilder()
            .SetBasePath(apiProjectPath)
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
            .AddJsonFile("appsettings.Development.json", optional: true, reloadOnChange: false)
            .AddUserSecrets<DesignTimeDbContextFactory>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:DefaultConnection is missing. Configure it in the MDMS.API appsettings files, user-secrets, or environment variables.");
        }
        if (connectionString.Contains("CHANGE_ME", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:DefaultConnection still contains the CHANGE_ME placeholder. Set a real connection string in MDMS.API user-secrets or an environment variable.");
        }

        var optionsBuilder = new DbContextOptionsBuilder<MdmsDbContext>();
        optionsBuilder.UseNpgsql(
            connectionString,
            npgsql => npgsql.MigrationsAssembly(typeof(MdmsDbContext).Assembly.FullName));

        return new MdmsDbContext(optionsBuilder.Options);
    }

    private static string FindApiProjectPath()
    {
        var locations = new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory };
        foreach (var location in locations)
        {
            var directory = new DirectoryInfo(location);
            while (directory is not null)
            {
                var candidates = new[]
                {
                    directory.FullName,
                    Path.Combine(directory.FullName, "Backend", "MDMS.API"),
                    Path.Combine(directory.FullName, "..", "MDMS.API")
                };

                var match = candidates
                    .Select(Path.GetFullPath)
                    .FirstOrDefault(path => File.Exists(Path.Combine(path, "MDMS.API.csproj")));
                if (match is not null)
                {
                    return match;
                }

                directory = directory.Parent;
            }
        }

        throw new DirectoryNotFoundException(
            "Could not locate the MDMS.API project folder required to load design-time configuration.");
    }
}
