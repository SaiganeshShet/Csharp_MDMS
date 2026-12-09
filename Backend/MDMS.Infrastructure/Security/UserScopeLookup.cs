using MDMS.Application.Abstractions;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Security;

/// <summary>
/// Queries authoritative user role, status, and zone assignments from PostgreSQL.
/// </summary>
public sealed class UserScopeLookup(MdmsDbContext dbContext) : IUserScopeLookup
{
    public async Task<UserScopeRecord?> GetUserScopeAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new { u.Id, u.Role, u.Status, u.ZoneId })
            .FirstOrDefaultAsync(cancellationToken);

        if (user is null)
        {
            return null;
        }

        Guid[] administeredZoneIds = [];
        if (user.Role == UserRole.ZoneAdmin)
        {
            administeredZoneIds = await dbContext.Zones
                .AsNoTracking()
                .Where(z => z.AdminUserId == userId && z.Status == ZoneStatus.Active)
                .Select(z => z.Id)
                .ToArrayAsync(cancellationToken);
        }

        return new UserScopeRecord(
            user.Id,
            user.Role,
            user.Status,
            user.ZoneId,
            administeredZoneIds);
    }
}
