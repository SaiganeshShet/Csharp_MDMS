using MDMS.Domain.Entities;
using MDMS.Infrastructure.Persistence;
using MDMS.Infrastructure.Queries;
using MDMS.Application.Abstractions;
using MDMS.Application.Security;
using MDMS.Application.Validation;
using FluentValidation;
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
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<MdmsDbContext>();

        services.AddScoped<IReadService, ReadService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IScopeService, ScopeService>();
        services.AddScoped<MDMS.Application.Abstractions.IWriteService, WriteService>();
        services.AddValidatorsFromAssemblyContaining<ZoneWriteValidator>();
        services.AddScoped<MDMS.Application.Abstractions.IAccountSetupNotifier, AccountSetupNotifier>();
        services.AddScoped<IImportExportService, ImportExportService>();
        services.AddHttpContextAccessor();

        return services;
    }
}
