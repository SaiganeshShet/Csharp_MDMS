using MDMS.Application.Security;
using Microsoft.Extensions.DependencyInjection;

namespace MDMS.Application;

/// <summary>
/// Registers Application layer services.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IScopeService, MDMS.Application.Security.ScopeService>();
        return services;
    }
}
