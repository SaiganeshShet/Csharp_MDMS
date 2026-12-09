using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using MDMS.API.Options;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.API.Services;
using MDMS.Application.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace MDMS.API.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(UserManager<ApplicationUser> users,IOptions<JwtOptions> jwtOptions,PasswordResetEmailSender resetEmail,IEndUserService endUser):ControllerBase
{
    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request,CancellationToken ct)
    {
        var user=await users.FindByEmailAsync(request.Email.Trim());
        if(user is null||user.Status!=UserStatus.Active||!await users.CheckPasswordAsync(user,request.Password))
            return Unauthorized(new ProblemDetails{Status=StatusCodes.Status401Unauthorized,Title="Sign in failed",Detail="The email or password is incorrect, or the account is unavailable."});

        var options=jwtOptions.Value;
        if(string.IsNullOrWhiteSpace(options.Key)||options.Key.Contains("CHANGE_ME",StringComparison.OrdinalIgnoreCase))
            return Problem(statusCode:StatusCodes.Status500InternalServerError,title:"Authentication is not configured",detail:"Set Jwt:Key in API user-secrets before signing in.");
        var key=Encoding.UTF8.GetBytes(options.Key);
        if(key.Length<32)return Problem(statusCode:StatusCodes.Status500InternalServerError,title:"Authentication is not configured",detail:"Jwt:Key must contain at least 32 UTF-8 bytes.");

        var now=DateTime.UtcNow;
        var expires=now.AddMinutes(Math.Clamp(options.ExpiryMinutes,1,1440));
        var claims=new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub,user.Id.ToString()),
            new(ClaimTypes.NameIdentifier,user.Id.ToString()),
            new(ClaimTypes.Name,user.Email??user.UserName??string.Empty),
            new(ClaimTypes.Email,user.Email??string.Empty),
            new(ClaimTypes.Role,user.Role.ToString())
        };
        if(user.ZoneId.HasValue)claims.Add(new Claim("zoneId",user.ZoneId.Value.ToString()));
        var token=new JwtSecurityToken(
            issuer:string.IsNullOrWhiteSpace(options.Issuer)?null:options.Issuer,
            audience:string.IsNullOrWhiteSpace(options.Audience)?null:options.Audience,
            claims:claims,
            notBefore:now,
            expires:expires,
            signingCredentials:new SigningCredentials(new SymmetricSecurityKey(key),SecurityAlgorithms.HmacSha256));
        return Ok(new LoginResponse(new JwtSecurityTokenHandler().WriteToken(token),expires));
    }

    [AllowAnonymous]
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request,CancellationToken ct)
    {
        var user=await users.FindByEmailAsync(request.Email.Trim());
        if(user is not null&&user.Status==UserStatus.Active&&user.EmailConfirmed)
        {
            var token=await users.GeneratePasswordResetTokenAsync(user);
            await resetEmail.TrySendAsync(user.Email!,token,ct);
        }
        // Keep the same response for known and unknown accounts.
        return Ok(new PasswordFlowResponse("If an active account uses that email, password reset instructions have been sent."));
    }

    [AllowAnonymous]
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request)
    {
        var user=await users.FindByEmailAsync(request.Email.Trim());
        if(user is null||user.Status!=UserStatus.Active)
            return BadRequest(new ProblemDetails{Status=StatusCodes.Status400BadRequest,Title="Password reset failed",Detail="The reset link is invalid or has expired."});
        var result=await users.ResetPasswordAsync(user,request.Token,request.NewPassword);
        if(!result.Succeeded)
            return BadRequest(new ProblemDetails{Status=StatusCodes.Status400BadRequest,Title="Password reset failed",Detail="The reset link is invalid or expired, or the new password does not meet the password policy.",Extensions={ ["errors"]=result.Errors.Select(x=>x.Description).ToArray() }});
        return Ok(new PasswordFlowResponse("Password updated."));
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request,CancellationToken ct)
    {
        try{await endUser.ChangePasswordAsync(request.CurrentPassword,request.NewPassword,ct);return Ok(new PasswordFlowResponse("Password updated."));}
        catch(ArgumentException ex){return BadRequest(new ProblemDetails{Status=400,Title="Password change failed",Detail=ex.Message});}
    }
}

public sealed record LoginRequest(
    [property:System.ComponentModel.DataAnnotations.Required,System.ComponentModel.DataAnnotations.EmailAddress] string Email,
    [property:System.ComponentModel.DataAnnotations.Required] string Password);
public sealed record LoginResponse(string AccessToken,DateTimeOffset ExpiresAt);
public sealed record ForgotPasswordRequest([property:System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.EmailAddress]string Email);
public sealed record ResetPasswordRequest(
    [property:System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.EmailAddress]string Email,
    [property:System.ComponentModel.DataAnnotations.Required]string Token,
    [property:System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.MinLength(8)]string NewPassword);
public sealed record ChangePasswordRequest(
    [property:System.ComponentModel.DataAnnotations.Required]string CurrentPassword,
    [property:System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.MinLength(8)]string NewPassword);
public sealed record PasswordFlowResponse(string Message);
