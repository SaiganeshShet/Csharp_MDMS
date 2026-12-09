using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using MDMS.Application.Abstractions;
using MDMS.Application.DTOs;
using MDMS.Application.DTOs.Reads;
using MDMS.Application.DTOs.Writes;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;

namespace MDMS.Tests;

[Collection("Security API")]
public sealed class SecurityApiTests : IClassFixture<SecurityApiFactory>
{
    private readonly SecurityApiFactory _factory;
    private readonly HttpClient _client;

    public SecurityApiTests(SecurityApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Protected_endpoint_without_token_returns_401()
    {
        var response = await _client.GetAsync($"/api/zones/{SecurityApiFactory.ZoneA}");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("malformed")]
    [InlineData("tampered")]
    [InlineData("expired")]
    public async Task Invalid_tokens_return_401(string kind)
    {
        var token = kind switch
        {
            "malformed" => "this-is-not-a-jwt",
            "tampered" => _factory.CreateToken(SecurityApiFactory.ZoneAdminA, UserRole.ZoneAdmin) + "x",
            _ => _factory.CreateToken(SecurityApiFactory.ZoneAdminA, UserRole.ZoneAdmin, DateTime.UtcNow.AddMinutes(-1))
        };

        var response = await SendWithToken(HttpMethod.Get, $"/api/zones/{SecurityApiFactory.ZoneA}", token);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/zones/11111111-1111-1111-1111-111111111111")]
    [InlineData("/api/enterprise/zones/11111111-1111-1111-1111-111111111111")]
    public async Task End_user_cannot_call_admin_or_enterprise_endpoint(string path)
    {
        var response = await SendWithToken(HttpMethod.Get, path,
            _factory.CreateToken(SecurityApiFactory.CustomerA, UserRole.EndUser, zoneId: SecurityApiFactory.ZoneA));
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("meter")]
    [InlineData("customer")]
    [InlineData("zone")]
    public async Task Zone_admin_cannot_read_or_edit_another_zones_resource(string resource)
    {
        string path;
        object body;
        if (resource == "meter")
        {
            path = $"/api/meters/{SecurityApiFactory.MeterB}";
            body = new MeterWriteRequest("MTR-B", SecurityApiFactory.CustomerB, SecurityApiFactory.ZoneB, "B", DateTime.UtcNow, "residential");
        }
        else if (resource == "customer")
        {
            path = $"/api/customers/{SecurityApiFactory.CustomerB}";
            body = new CustomerWriteRequest("Changed", "b@mdms.test", "Abcd123!", null, SecurityApiFactory.ZoneB);
        }
        else
        {
            path = $"/api/zones/{SecurityApiFactory.ZoneB}";
            body = new ZoneWrite("Changed", "B", "100002", null, null, null, "Zone Admin B", "zone-b-admin@mdms.test", null, 1);
        }
        var token = _factory.CreateToken(SecurityApiFactory.ZoneAdminA, UserRole.ZoneAdmin, zoneId: SecurityApiFactory.ZoneA);

        var read = await SendWithToken(HttpMethod.Get, path, token);
        var edit = await SendWithToken(HttpMethod.Put, path, token, body);

        Assert.Equal(HttpStatusCode.NotFound, read.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, edit.StatusCode);
        await _factory.AssertZoneBUnchanged(resource);
    }

    [Theory]
    [InlineData("bill")]
    [InlineData("meter")]
    public async Task End_user_cannot_read_another_customers_bill_or_meter(string resource)
    {
        var path = resource == "bill"
            ? $"/api/bills/{SecurityApiFactory.BillB}"
            : $"/api/end-user/meters/{SecurityApiFactory.MeterB}";
        var response = await SendWithToken(HttpMethod.Get, path,
            _factory.CreateToken(SecurityApiFactory.CustomerA, UserRole.EndUser, zoneId: SecurityApiFactory.ZoneA));
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Zone_admin_customer_create_ignores_forged_zone_id_and_uses_own_zone()
    {
        var response = await SendWithToken(HttpMethod.Post, "/api/customers",
            _factory.CreateToken(SecurityApiFactory.ZoneAdminA, UserRole.ZoneAdmin, zoneId: SecurityApiFactory.ZoneA),
            new CustomerWriteRequest("New Customer", "new-customer@mdms.test", "Abcd123!", "123", SecurityApiFactory.ZoneB));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<WriteResultDto>();
        Assert.NotNull(result);
        Assert.NotEqual(Guid.Empty, result.Id);
        var detail = await SendWithToken(HttpMethod.Get, $"/api/customers/{result.Id}",
            _factory.CreateToken(SecurityApiFactory.ZoneAdminA, UserRole.ZoneAdmin, zoneId: SecurityApiFactory.ZoneA));
        Assert.Equal(HttpStatusCode.OK, detail.StatusCode);
        var customer = await detail.Content.ReadFromJsonAsync<ReadRecordDto>();
        Assert.NotNull(customer);
        Assert.Equal(SecurityApiFactory.ZoneA, customer.ZoneId);
    }

    [Fact]
    public async Task Enterprise_cannot_create_customer()
    {
        var response = await SendWithToken(HttpMethod.Post, "/api/customers",
            _factory.CreateToken(SecurityApiFactory.Enterprise, UserRole.EnterpriseAdmin),
            new CustomerWriteRequest("Forbidden", "forbidden@mdms.test", "Abcd123!", null, SecurityApiFactory.ZoneA));
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Deactivated_user_cannot_login_or_use_an_existing_token()
    {
        await _factory.DeactivateUser(SecurityApiFactory.DeactivatedCustomer);
        var login = await _client.PostAsJsonAsync("/api/auth/login", new { email = "deactivated@mdms.test", password = SecurityApiFactory.Password });
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);

        var token = _factory.CreateToken(SecurityApiFactory.DeactivatedCustomer, UserRole.EndUser, zoneId: SecurityApiFactory.ZoneA);
        var request = await SendWithToken(HttpMethod.Get, $"/api/end-user/meters/{SecurityApiFactory.MeterA}", token);
        Assert.Equal(HttpStatusCode.Unauthorized, request.StatusCode);
    }

    [Fact]
    public async Task Duplicate_meter_number_is_rejected()
    {
        var request = new MeterWriteRequest("MTR-A", SecurityApiFactory.CustomerA, SecurityApiFactory.ZoneA, "A", DateTime.UtcNow, "residential");
        var response = await SendWithToken(HttpMethod.Post, "/api/meters",
            _factory.CreateToken(SecurityApiFactory.ZoneAdminA, UserRole.ZoneAdmin, zoneId: SecurityApiFactory.ZoneA), request);
        Assert.True(response.StatusCode == HttpStatusCode.Conflict,
            $"Expected conflict but got {(int)response.StatusCode}; challenge={response.Headers.WwwAuthenticate}; body={await response.Content.ReadAsStringAsync()}");
    }

    [Fact]
    public async Task Duplicate_customer_email_is_rejected()
    {
        var request = new CustomerWriteRequest("Duplicate", "customer-a@mdms.test", "Abcd123!", null, SecurityApiFactory.ZoneA);
        var response = await SendWithToken(HttpMethod.Post, "/api/customers",
            _factory.CreateToken(SecurityApiFactory.ZoneAdminA, UserRole.ZoneAdmin, zoneId: SecurityApiFactory.ZoneA), request);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Meter_cannot_be_assigned_to_owner_from_another_zone()
    {
        var request = new MeterWriteRequest("MTR-CROSS", SecurityApiFactory.CustomerB, SecurityApiFactory.ZoneA, "A", DateTime.UtcNow, "residential");
        var response = await SendWithToken(HttpMethod.Post, "/api/meters",
            _factory.CreateToken(SecurityApiFactory.ZoneAdminA, UserRole.ZoneAdmin, zoneId: SecurityApiFactory.ZoneA), request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<HttpResponseMessage> SendWithToken(HttpMethod method, string path, string token, object? body = null)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null) request.Content = JsonContent.Create(body);
        return await _client.SendAsync(request);
    }
}

[CollectionDefinition("Security API", DisableParallelization = true)]
public sealed class SecurityApiCollection { }

public sealed class SecurityApiFactory : WebApplicationFactory<Program>
{
    private const string Issuer = "mdms-test-issuer";
    private const string Audience = "mdms-test-audience";
    private const string Key = "test-only-signing-key-that-is-at-least-32-bytes-long";
    public const string Password = "Abcd123!";
    public static readonly Guid ZoneA = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid ZoneB = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid ZoneAdminA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1");
    public static readonly Guid ZoneAdminB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb1");
    public static readonly Guid Enterprise = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeee1");
    public static readonly Guid CustomerA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa2");
    public static readonly Guid CustomerB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb2");
    public static readonly Guid DeactivatedCustomer = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa3");
    public static readonly Guid MeterA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa4");
    public static readonly Guid MeterB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb4");
    public static readonly Guid BillB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb5");
    private readonly string _databaseName = $"mdms-security-tests-{Guid.NewGuid():N}";
    private bool _seeded;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Jwt:Issuer", Issuer);
        builder.UseSetting("Jwt:Audience", Audience);
        builder.UseSetting("Jwt:Key", Key);
        builder.UseSetting("Jwt:ExpiryMinutes", "30");
        builder.ConfigureLogging(logging => { logging.ClearProviders(); logging.AddConsole(); });
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Issuer"] = Issuer,
            ["Jwt:Audience"] = Audience,
            ["Jwt:Key"] = Key,
            ["Jwt:ExpiryMinutes"] = "30",
            ["ConnectionStrings:DefaultConnection"] = "Host=localhost;Database=mdms_test;Username=test;Password=test"
        }));
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<MdmsDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<MdmsDbContext>>();
            services.RemoveAll<IAccountSetupNotifier>();
            services.AddSingleton<IAccountSetupNotifier, SuccessfulAccountSetupNotifier>();
            services.AddDbContext<MdmsDbContext>(options => options
                .UseInMemoryDatabase(_databaseName)
                .ConfigureWarnings(warnings => warnings.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning)));
        });
    }

    public new HttpClient CreateClient()
    {
        var client = base.CreateClient();
        EnsureSeededAsync().GetAwaiter().GetResult();
        return client;
    }

    public string CreateToken(Guid userId, UserRole role, DateTime? expires = null, Guid? zoneId = null)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new("role", role.ToString())
        };
        if (zoneId.HasValue) claims.Add(new Claim("zoneId", zoneId.Value.ToString()));
        var token = new JwtSecurityToken(Issuer, Audience, claims, DateTime.UtcNow.AddMinutes(-10), expires ?? DateTime.UtcNow.AddMinutes(30),
            new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Key)), SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public async Task DeactivateUser(Guid id)
    {
        await EnsureSeededAsync();
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MdmsDbContext>();
        var user = await db.Users.SingleAsync(x => x.Id == id);
        user.Status = UserStatus.Deactivated;
        await db.SaveChangesAsync();
    }

    public async Task AssertZoneBUnchanged(string resource)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MdmsDbContext>();
        if (resource == "zone") Assert.Equal("Zone B", (await db.Zones.FindAsync(ZoneB))!.Name);
        if (resource == "meter") Assert.Equal("MTR-B", (await db.Meters.FindAsync(MeterB))!.MeterNumber);
        if (resource == "customer") Assert.Equal("Customer B", (await db.Users.FindAsync(CustomerB))!.FullName);
    }

    private async Task EnsureSeededAsync()
    {
        if (_seeded) return;
        using var scope = Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var db = scope.ServiceProvider.GetRequiredService<MdmsDbContext>();
        foreach (var role in Enum.GetNames<UserRole>())
            if (!await roles.RoleExistsAsync(role))
                await roles.CreateAsync(new IdentityRole<Guid>(role) { Id = Guid.NewGuid(), NormalizedName = role.ToUpperInvariant() });
        await CreateUser(users, ZoneAdminA, "zone-a-admin@mdms.test", UserRole.ZoneAdmin, "Zone Admin A");
        await CreateUser(users, ZoneAdminB, "zone-b-admin@mdms.test", UserRole.ZoneAdmin, "Zone Admin B");
        await CreateUser(users, Enterprise, "enterprise@mdms.test", UserRole.EnterpriseAdmin, "Enterprise Admin");
        await CreateUser(users, CustomerA, "customer-a@mdms.test", UserRole.EndUser, "Customer A");
        await CreateUser(users, CustomerB, "customer-b@mdms.test", UserRole.EndUser, "Customer B");
        await CreateUser(users, DeactivatedCustomer, "deactivated@mdms.test", UserRole.EndUser, "Deactivated Customer");
        db.Zones.AddRange(new Zone { Id = ZoneA, Name = "Zone A", Location = "A", Pincode = "100001", AdminUserId = ZoneAdminA },
            new Zone { Id = ZoneB, Name = "Zone B", Location = "B", Pincode = "100002", AdminUserId = ZoneAdminB });
        await db.SaveChangesAsync();
        foreach (var (id, zoneId) in new[] { (ZoneAdminA, (Guid?)ZoneA), (ZoneAdminB, (Guid?)ZoneB), (CustomerA, (Guid?)ZoneA), (CustomerB, (Guid?)ZoneB), (DeactivatedCustomer, (Guid?)ZoneA) })
            (await db.Users.SingleAsync(user => user.Id == id)).ZoneId = zoneId;
        db.Meters.AddRange(new Meter { Id = MeterA, MeterNumber = "MTR-A", OwnerId = CustomerA, ZoneId = ZoneA, Address = "A", InstalledDate = DateTime.UtcNow, TariffCategory = "residential" },
            new Meter { Id = MeterB, MeterNumber = "MTR-B", OwnerId = CustomerB, ZoneId = ZoneB, Address = "B", InstalledDate = DateTime.UtcNow, TariffCategory = "residential" });
        db.Bills.Add(new Bill { Id = BillB, CustomerId = CustomerB, MeterId = MeterB, Month = "2026-01", Amount = 100, DueDate = DateTime.UtcNow.AddDays(10) });
        await db.SaveChangesAsync();
        _seeded = true;
    }

    private static async Task CreateUser(UserManager<ApplicationUser> users, Guid id, string email, UserRole role, string name)
    {
        var result = await users.CreateAsync(new ApplicationUser
        {
            Id = id, UserName = email, Email = email, EmailConfirmed = true, FullName = name,
            Role = role, Status = UserStatus.Active, CreatedUtc = DateTime.UtcNow
        }, Password);
        if (!result.Succeeded) throw new InvalidOperationException(string.Join("; ", result.Errors.Select(error => error.Description)));
    }
}

internal sealed class SuccessfulAccountSetupNotifier : IAccountSetupNotifier
{
    public Task SendAsync(string email, string displayName, string resetToken, CancellationToken cancellationToken) => Task.CompletedTask;
}
