using System.Security.Claims;
using System.Text.Json;
using MDMS.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Controllers;

[Route("")]
public sealed class AccountController(AuthApiClient auth) : Controller
{
    [AllowAnonymous, HttpGet("login")]
    public IActionResult Login(string? returnUrl=null) => User.Identity?.IsAuthenticated==true ? RedirectToAction("Index","Home") : View(new LoginViewModel(returnUrl));

    [AllowAnonymous, HttpPost("login"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model,CancellationToken ct)
    {
        if(!ModelState.IsValid)return View(model);
        var result=await auth.LoginAsync(model.Email,model.Password,ct);
        var token=result.Value?.AccessToken??result.Value?.Token;
        if(!result.Succeeded||string.IsNullOrWhiteSpace(token))
        { ModelState.AddModelError(string.Empty,result.Problem?.Detail??result.Problem?.Title??"Sign in failed.");return View(model); }
        try
        {
            var claims=ClaimsFromJwt(token);
            claims.Add(new Claim("mdms_access_token",token));
            var identity=new ClaimsIdentity(claims,CookieAuthenticationDefaults.AuthenticationScheme,ClaimTypes.Name,ClaimTypes.Role);
            var expires=result.Value?.ExpiresAt??TokenExpiry(token);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,new ClaimsPrincipal(identity),new AuthenticationProperties
            { IsPersistent=model.RememberMe,AllowRefresh=true,ExpiresUtc=expires });
        }
        catch(FormatException){ModelState.AddModelError(string.Empty,"The authentication service returned an invalid token.");return View(model);}
        return Url.IsLocalUrl(model.ReturnUrl)?Redirect(model.ReturnUrl!):RedirectToAction("Index","Home");
    }

    [Authorize, HttpPost("logout"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout(){await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);return RedirectToAction(nameof(Login));}

    [AllowAnonymous, HttpGet("access-denied")]
    public IActionResult AccessDenied()=>View();

    private static List<Claim> ClaimsFromJwt(string token)
    {
        var payload=token.Split('.')[1]; payload=payload.Replace('-','+').Replace('_','/'); payload+=new string('=',(4-payload.Length%4)%4);
        using var doc=JsonDocument.Parse(Convert.FromBase64String(payload)); var claims=new List<Claim>();
        foreach(var property in doc.RootElement.EnumerateObject())
        {
            if(property.NameEquals("exp"))continue;
            if(property.Value.ValueKind==JsonValueKind.Array){foreach(var item in property.Value.EnumerateArray()) AddClaim(claims,property.Name,item);}
            else AddClaim(claims,property.Name,property.Value);
        }
        if(!claims.Any(c=>c.Type==ClaimTypes.NameIdentifier)) { var sub=claims.FirstOrDefault(c=>c.Type=="sub")?.Value;if(sub is not null)claims.Add(new Claim(ClaimTypes.NameIdentifier,sub)); }
        if(!claims.Any(c=>c.Type==ClaimTypes.Name)) { var name=claims.FirstOrDefault(c=>c.Type=="name"||c.Type=="unique_name"||c.Type=="email")?.Value;if(name is not null)claims.Add(new Claim(ClaimTypes.Name,name)); }
        if(!claims.Any(c=>c.Type==ClaimTypes.Role)) { foreach(var role in claims.Where(c=>c.Type=="role"||c.Type=="roles").Select(c=>c.Value).ToArray())claims.Add(new Claim(ClaimTypes.Role,role)); }
        return claims;
    }
    private static void AddClaim(List<Claim> claims,string type,JsonElement value)
    { if(value.ValueKind is JsonValueKind.String or JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False)claims.Add(new Claim(type,value.ToString())); }
    private static DateTimeOffset? TokenExpiry(string token)
    {
        var payload=token.Split('.')[1].Replace('-','+').Replace('_','/');payload+=new string('=',(4-payload.Length%4)%4);
        using var doc=JsonDocument.Parse(Convert.FromBase64String(payload));return doc.RootElement.TryGetProperty("exp",out var exp)?DateTimeOffset.FromUnixTimeSeconds(exp.GetInt64()):null;
    }
}

public sealed class LoginViewModel
{
    public LoginViewModel() { }
    public LoginViewModel(string? returnUrl) => ReturnUrl=returnUrl;
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.EmailAddress]
    public string Email { get; set; }=string.Empty;
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.DataType(System.ComponentModel.DataAnnotations.DataType.Password)]
    public string Password { get; set; }=string.Empty;
    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}
