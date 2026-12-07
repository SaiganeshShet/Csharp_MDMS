using MDMS.Domain.Entities;
using MDMS.Infrastructure.Persistence;
using MDMS.Infrastructure.Queries;
using MDMS.Application.Abstractions;
using MDMS.Application.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MDMS.Infrastructure;

/// <summary>
/// Registers Infrastructure persistence and Identity services.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");

        services.AddDbContext<MdmsDbContext>(options =>
        {
            options.UseNpgsql(
                connectionString,
                npgsql => npgsql.MigrationsAssembly(typeof(MdmsDbContext).Assembly.FullName));
        });

        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<MdmsDbContext>();

        services.AddScoped<IReadService, ReadService>();
        services.AddScoped<IScopeService, ScopeService>();

        return services;
    }
}
