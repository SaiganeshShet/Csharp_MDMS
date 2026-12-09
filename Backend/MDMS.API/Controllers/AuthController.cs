using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using MDMS.Application.Options;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace MDMS.API.Controllers;

[ApiController, AllowAnonymous, Route("api/auth")]
public sealed class AuthController(UserManager<ApplicationUser> users,IOptions<JwtOptions> options):ControllerBase
{
    [AllowAnonymous,HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login([FromBody]LoginRequest request,CancellationToken ct)
    {
        var user=await users.FindByEmailAsync(request.Email.Trim());
        if(user is null||user.Status!=UserStatus.Active||!await users.CheckPasswordAsync(user,request.Password))return Unauthorized(new ProblemDetails{Status=401,Title="Sign in failed",Detail="Email or password is incorrect, or account is unavailable."});
        var cfg=options.Value;if(string.IsNullOrWhiteSpace(cfg.Key)||Encoding.UTF8.GetByteCount(cfg.Key)<32)return Problem(statusCode:500,title:"Authentication is not configured");
        var now=DateTime.UtcNow;var expires=now.AddMinutes(Math.Clamp(cfg.ExpiryMinutes,1,1440));var claims=new List<Claim>{new(JwtRegisteredClaimNames.Sub,user.Id.ToString()),new(ClaimTypes.NameIdentifier,user.Id.ToString()),new(ClaimTypes.Name,user.Email??string.Empty),new("role",user.Role.ToString())};if(user.ZoneId.HasValue)claims.Add(new Claim("zoneId",user.ZoneId.Value.ToString()));
        var token=new JwtSecurityToken(cfg.Issuer,cfg.Audience,claims,now,expires,new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(cfg.Key)),SecurityAlgorithms.HmacSha256));return Ok(new LoginResponse(new JwtSecurityTokenHandler().WriteToken(token),expires));
    }
}
public sealed record LoginRequest(string Email,string Password);
public sealed record LoginResponse(string AccessToken,DateTime ExpiresAtUtc);
