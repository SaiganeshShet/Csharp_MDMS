using MDMS.Domain.Entities;

namespace MDMS.Application.Abstractions;

public sealed record JwtTokenResult(string AccessToken, DateTime ExpiresAtUtc);

/// <summary>
/// Issues signed JWT Bearer access tokens for authenticated users.
/// </summary>
public interface IJwtTokenGenerator
{
    JwtTokenResult GenerateToken(ApplicationUser user);
}
