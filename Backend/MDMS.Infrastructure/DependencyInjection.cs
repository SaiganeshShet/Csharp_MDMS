using FluentValidation;
using MDMS.Application.Abstractions;
using MDMS.Application.Security;
using MDMS.Application.Validation;
using MDMS.Domain.Entities;
using MDMS.Infrastructure.Email;
using MDMS.Infrastructure.Persistence;
using MDMS.Infrastructure.Queries;
using MDMS.Infrastructure.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MDMS.Infrastructure;

/// <summary>
/// Registers Infrastructure persistence, Identity, JWT, scope lookup, and SMTP email services.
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

        services.AddDataProtection();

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
            .AddEntityFrameworkStores<MdmsDbContext>()
            .AddDefaultTokenProviders();

        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddScoped<IUserScopeLookup, UserScopeLookup>();
        services.AddScoped<IAuthService, AuthService>();

        services.AddScoped<ISecurityResourceService,SecurityResourceService>();

        services.AddScoped<IReadService, ReadService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IScopeService, MDMS.Application.Security.ScopeService>();
        services.AddScoped<MDMS.Application.Abstractions.IWriteService, WriteService>();
        services.AddValidatorsFromAssemblyContaining<ZoneWriteValidator>();
        services.AddScoped<MDMS.Application.Abstractions.IAccountSetupNotifier, AccountSetupNotifier>();
        services.AddScoped<IImportExportService, ImportExportService>();
        services.AddHttpContextAccessor();

        return services;
    }
}
