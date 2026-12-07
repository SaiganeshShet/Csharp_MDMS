using MDMS.Domain.Enums;

namespace MDMS.Application.Abstractions;

/// <summary>
/// Database-backed user role and zone assignment snapshot used to validate JWT claims.
/// </summary>
public sealed record UserScopeRecord(
    Guid UserId,
    UserRole Role,
    UserStatus Status,
    Guid? AssignedZoneId,
    IReadOnlyCollection<Guid> AdministeredZoneIds);

/// <summary>
/// Reads authoritative user role and zone scope from persistence.
/// </summary>
public interface IUserScopeLookup
{
    Task<UserScopeRecord?> GetUserScopeAsync(Guid userId, CancellationToken cancellationToken = default);
}
