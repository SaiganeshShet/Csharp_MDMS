using MDMS.Application.Abstractions;
using MDMS.Application.Exceptions;
using MDMS.Application.Security;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;

namespace MDMS.Tests.Security;

public sealed class ScopeServiceTests
{
    private sealed class StubCurrentUser(bool isAuthenticated, Guid? userId, UserRole? role, Guid? zoneId) : ICurrentUser
    {
        public bool IsAuthenticated { get; } = isAuthenticated;
        public Guid? UserId { get; } = userId;
        public UserRole? Role { get; } = role;
        public Guid? ZoneId { get; } = zoneId;
    }

    private sealed class StubUserScopeLookup(UserScopeRecord? record) : IUserScopeLookup
    {
        public Task<UserScopeRecord?> GetUserScopeAsync(Guid userId, CancellationToken cancellationToken = default)
            => Task.FromResult(record);
    }

    [Fact]
    public async Task GetScopeAsync_Unauthenticated_Throws401()
    {
        var sut = new ScopeService(
            new StubCurrentUser(false, null, null, null),
            new StubUserScopeLookup(null));

        await Assert.ThrowsAsync<UnauthenticatedException>(() => sut.GetScopeAsync());
    }

    [Fact]
    public async Task GetScopeAsync_DeactivatedUser_Throws403()
    {
        var userId = Guid.NewGuid();
        var sut = new ScopeService(
            new StubCurrentUser(true, userId, UserRole.EndUser, null),
            new StubUserScopeLookup(new UserScopeRecord(userId, UserRole.EndUser, UserStatus.Deactivated, null, [])));

        await Assert.ThrowsAsync<ForbiddenException>(() => sut.GetScopeAsync());
    }

    [Fact]
    public async Task GetScopeAsync_ZoneAdminClaimMismatchAgainstDb_Throws403()
    {
        var userId = Guid.NewGuid();
        var dbZoneId = Guid.NewGuid();
        var spoofedZoneId = Guid.NewGuid();

        var sut = new ScopeService(
            new StubCurrentUser(true, userId, UserRole.ZoneAdmin, spoofedZoneId),
            new StubUserScopeLookup(new UserScopeRecord(userId, UserRole.ZoneAdmin, UserStatus.Active, dbZoneId, [dbZoneId])));

        await Assert.ThrowsAsync<ForbiddenException>(() => sut.GetScopeAsync());
    }

    [Fact]
    public async Task GetScopeAsync_RoleClaimMismatchAgainstDb_Throws403()
    {
        var userId = Guid.NewGuid();
        var sut = new ScopeService(
            new StubCurrentUser(true, userId, UserRole.EnterpriseAdmin, null),
            new StubUserScopeLookup(new UserScopeRecord(userId, UserRole.EndUser, UserStatus.Active, null, [])));

        await Assert.ThrowsAsync<ForbiddenException>(() => sut.GetScopeAsync());
    }

    [Fact]
    public async Task FilterMeters_AppliesRoleAndZoneScope()
    {
        var zoneA = Guid.NewGuid();
        var zoneB = Guid.NewGuid();
        var owner1 = Guid.NewGuid();
        var owner2 = Guid.NewGuid();
        var zoneAdminId = Guid.NewGuid();

        var meters = new[]
        {
            new Meter { Id = Guid.NewGuid(), MeterNumber = "M1", OwnerId = owner1, ZoneId = zoneA },
            new Meter { Id = Guid.NewGuid(), MeterNumber = "M2", OwnerId = owner2, ZoneId = zoneA },
            new Meter { Id = Guid.NewGuid(), MeterNumber = "M3", OwnerId = owner1, ZoneId = zoneB }
        }.AsQueryable();

        var enterpriseService = new ScopeService(
            new StubCurrentUser(true, Guid.NewGuid(), UserRole.EnterpriseAdmin, null),
            new StubUserScopeLookup(new UserScopeRecord(Guid.NewGuid(), UserRole.EnterpriseAdmin, UserStatus.Active, null, [])));
        var enterpriseScope = new ScopeContext(Guid.NewGuid(), UserRole.EnterpriseAdmin, []);
        Assert.Equal(3, enterpriseService.FilterMeters(meters, enterpriseScope).Count());

        var zoneService = new ScopeService(
            new StubCurrentUser(true, zoneAdminId, UserRole.ZoneAdmin, zoneA),
            new StubUserScopeLookup(new UserScopeRecord(zoneAdminId, UserRole.ZoneAdmin, UserStatus.Active, zoneA, [zoneA])));
        var zoneScope = await zoneService.GetScopeAsync();
        Assert.Equal(["M1", "M2"], zoneService.FilterMeters(meters, zoneScope).Select(m => m.MeterNumber).ToArray());

        var endUserService = new ScopeService(
            new StubCurrentUser(true, owner1, UserRole.EndUser, zoneA),
            new StubUserScopeLookup(new UserScopeRecord(owner1, UserRole.EndUser, UserStatus.Active, zoneA, [])));
        var endUserScope = await endUserService.GetScopeAsync();
        Assert.Equal(["M1", "M3"], endUserService.FilterMeters(meters, endUserScope).Select(m => m.MeterNumber).ToArray());
    }
}
