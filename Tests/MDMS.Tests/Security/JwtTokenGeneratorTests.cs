using System.IdentityModel.Tokens.Jwt;
using System.Text;
using MDMS.Application.Options;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Security;
using Microsoft.IdentityModel.Tokens;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace MDMS.Tests.Security;

public sealed class JwtTokenGeneratorTests
{
    private const string ValidKey = "SuperSecretTestSigningKeyAtLeast32BytesLong!";

    [Fact]
    public void GenerateToken_IncludesExpectedClaimsAndValidatesWithZeroClockSkew()
    {
        var options = new JwtOptions
        {
            Issuer = "MDMS.API",
            Audience = "MDMS.Web",
            Key = ValidKey,
            ExpiryMinutes = 15
        };

        var generator = new JwtTokenGenerator(MsOptions.Create(options));
        var userId = Guid.NewGuid();
        var zoneId = Guid.NewGuid();
        var user = new ApplicationUser
        {
            Id = userId,
            Email = "zone1@mdms.test",
            Phone = "+91-9999999999",
            Role = UserRole.ZoneAdmin,
            ZoneId = zoneId
        };

        var result = generator.GenerateToken(user);

        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        var principal = handler.ValidateToken(result.AccessToken, new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = options.Issuer,
            ValidateAudience = true,
            ValidAudience = options.Audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.Key)),
            ClockSkew = TimeSpan.Zero,
            NameClaimType = JwtRegisteredClaimNames.Sub,
            RoleClaimType = "role"
        }, out _);

        Assert.Equal(userId.ToString(), principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value);
        Assert.Equal(nameof(UserRole.ZoneAdmin), principal.FindFirst("role")?.Value);
        Assert.Equal(zoneId.ToString(), principal.FindFirst("zoneId")?.Value);
        Assert.False(string.IsNullOrWhiteSpace(principal.FindFirst(JwtRegisteredClaimNames.Jti)?.Value));
        Assert.Null(principal.FindFirst(JwtRegisteredClaimNames.Email));
        Assert.Null(principal.FindFirst("phone"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("too-short-key")]
    public void GenerateToken_MissingOrShortKey_Throws(string key)
    {
        var generator = new JwtTokenGenerator(MsOptions.Create(new JwtOptions
        {
            Issuer = "MDMS.API",
            Audience = "MDMS.Web",
            Key = key,
            ExpiryMinutes = 15
        }));

        Assert.Throws<InvalidOperationException>(() => generator.GenerateToken(new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Role = UserRole.EndUser
        }));
    }
}
