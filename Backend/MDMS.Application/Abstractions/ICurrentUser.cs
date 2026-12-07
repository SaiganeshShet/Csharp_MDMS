using MDMS.Domain.Enums;

namespace MDMS.Application.Abstractions;

/// <summary>
/// Exposes authenticated user identity derived from validated JWT claims.
/// </summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    Guid? UserId { get; }
    UserRole? Role { get; }
    Guid? ZoneId { get; }
}
