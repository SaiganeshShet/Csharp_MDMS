using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MDMS.Application.Abstractions;
using MDMS.Domain.Enums;

namespace MDMS.API.Services;

/// <summary>
/// Resolves authenticated user identity and role claims from the current HTTP context.
/// </summary>
public sealed class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated ?? false;

    public Guid? UserId
    {
        get
        {
            var raw = Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub)
                ?? Principal?.FindFirstValue(ClaimTypes.NameIdentifier);

            return Guid.TryParse(raw, out var id) ? id : null;
        }
    }

    public UserRole? Role
    {
        get
        {
            var raw = Principal?.FindFirstValue("role")
                ?? Principal?.FindFirstValue(ClaimTypes.Role);

            return Enum.TryParse<UserRole>(raw, ignoreCase: false, out var role) ? role : null;
        }
    }

    public Guid? ZoneId
    {
        get
        {
            var raw = Principal?.FindFirstValue("zoneId");
            return Guid.TryParse(raw, out var zoneId) ? zoneId : null;
        }
    }
}
