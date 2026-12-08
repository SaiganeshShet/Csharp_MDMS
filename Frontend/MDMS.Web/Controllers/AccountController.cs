using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text.Json;
using MDMS.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Controllers;

public sealed class AccountController(AuthApiClient auth,IWebHostEnvironment environment) : Controller
{
    private static readonly IReadOnlyList<DemoAccount> DemoAccounts=
    [
        new("Enterprise Admin","enterprise@mdms.test"),
        new("Zone Admin","zone1@mdms.test"),
        new("Zone Admin","zone2@mdms.test"),
        new("Zone Admin","zone3@mdms.test"),
        new("Zone Admin","zone4@mdms.test"),
        new("End User","customer1@mdms.test")
    ];

    [AllowAnonymous,HttpGet("/login")]
    public IActionResult Login(string? returnUrl=null)
        => User.Identity?.IsAuthenticated==true?Redirect(LandingPath(User)):View(LoginViewModel.Create(returnUrl,environment.IsDevelopment(),DemoAccounts));

    [AllowAnonymous,HttpPost("/login"),ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model,CancellationToken ct)
    {
        model.ShowDemoAccounts=environment.IsDevelopment();
        model.DemoAccounts=DemoAccounts;
        if(!ModelState.IsValid)return View(model);
        var result=await auth.LoginAsync(model.Email,model.Password,ct);
        var token=result.Value?.AccessToken??result.Value?.Token;
        if(!result.Succeeded||string.IsNullOrWhiteSpace(token))
        {
            ModelState.AddModelError(string.Empty,result.Problem?.Detail??result.Problem?.Title??"Sign in failed. Check your credentials and try again.");
            return View(model);
        }
        string landingPath;
        try
        {
            var claims=ClaimsFromJwt(token);
            landingPath=LandingPath(new ClaimsPrincipal(new ClaimsIdentity(claims)));
            claims.Add(new Claim("mdms_access_token",token));
            var identity=new ClaimsIdentity(claims,CookieAuthenticationDefaults.AuthenticationScheme,ClaimTypes.Name,ClaimTypes.Role);
            var expires=result.Value?.ExpiresAt??TokenExpiry(token);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,new ClaimsPrincipal(identity),new AuthenticationProperties
            { IsPersistent=model.RememberMe,AllowRefresh=true,ExpiresUtc=expires });
        }
        catch(Exception ex) when(ex is FormatException or IndexOutOfRangeException or JsonException)
        {
            ModelState.AddModelError(string.Empty,"The authentication service returned an invalid token.");
            return View(model);
        }
        return Redirect(landingPath);
    }

    [AllowAnonymous,HttpGet("/forgot-password")]
    public IActionResult ForgotPassword()=>View(new ForgotPasswordViewModel());

    [AllowAnonymous,HttpPost("/forgot-password"),ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model,CancellationToken ct)
    {
        if(!ModelState.IsValid)return View(model);
        var result=await auth.ForgotPasswordAsync(model.Email,ct);
        if(!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty,result.Problem?.Detail??result.Problem?.Title??"We could not process the request. Please try again.");
            return View(model);
        }
        return RedirectToAction(nameof(CheckEmail));
    }

    [AllowAnonymous,HttpGet("/check-email")]
    public IActionResult CheckEmail()=>View();

    [AllowAnonymous,HttpGet("/reset-password")]
    public IActionResult ResetPassword([FromQuery]string? token,[FromQuery]string? email)
    {
        if(string.IsNullOrWhiteSpace(token)||string.IsNullOrWhiteSpace(email))return RedirectToAction(nameof(ForgotPassword));
        return View(new ResetPasswordViewModel{Token=token,Email=email});
    }

    [AllowAnonymous,HttpPost("/reset-password"),ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model,CancellationToken ct)
    {
        if(!ModelState.IsValid)return View(model);
        var result=await auth.ResetPasswordAsync(model.Email,model.Token,model.NewPassword,ct);
        if(!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty,result.Problem?.Detail??result.Problem?.Title??"The reset link is invalid or expired.");
            return View(model);
        }
        return RedirectToAction(nameof(PasswordUpdated));
    }

    [AllowAnonymous,HttpGet("/password-updated")]
    public IActionResult PasswordUpdated()=>View();

    [Authorize,HttpPost("/logout"),ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout(){await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);return RedirectToAction(nameof(Login));}

    [AllowAnonymous,HttpGet("/access-denied")]
    public IActionResult AccessDenied()=>View();

    private static string LandingPath(ClaimsPrincipal principal)=>principal.FindFirst(ClaimTypes.Role)?.Value switch
    {"EndUser"=>"/user/dashboard","ZoneAdmin"=>"/zone/dashboard","EnterpriseAdmin"=>"/enterprise/dashboard",_=>"/login"};

    private static List<Claim> ClaimsFromJwt(string token)
    {
        var payload=token.Split('.')[1];payload=payload.Replace('-','+').Replace('_','/');payload+=new string('=',(4-payload.Length%4)%4);
        using var doc=JsonDocument.Parse(Convert.FromBase64String(payload));var claims=new List<Claim>();
        foreach(var property in doc.RootElement.EnumerateObject())
        {
            if(property.NameEquals("exp"))continue;
            if(property.Value.ValueKind==JsonValueKind.Array){foreach(var item in property.Value.EnumerateArray())AddClaim(claims,property.Name,item);}
            else AddClaim(claims,property.Name,property.Value);
        }
        if(!claims.Any(c=>c.Type==ClaimTypes.NameIdentifier)){var id=claims.FirstOrDefault(c=>c.Type=="sub")?.Value;if(id is not null)claims.Add(new Claim(ClaimTypes.NameIdentifier,id));}
        if(!claims.Any(c=>c.Type==ClaimTypes.Name)){var name=claims.FirstOrDefault(c=>c.Type=="name"||c.Type=="unique_name"||c.Type=="email")?.Value;if(name is not null)claims.Add(new Claim(ClaimTypes.Name,name));}
        if(!claims.Any(c=>c.Type==ClaimTypes.Role)){foreach(var role in claims.Where(c=>c.Type=="role"||c.Type=="roles").Select(c=>c.Value).ToArray())claims.Add(new Claim(ClaimTypes.Role,role));}
        return claims;
    }
    private static void AddClaim(List<Claim> claims,string type,JsonElement value){if(value.ValueKind is JsonValueKind.String or JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False)claims.Add(new Claim(type,value.ToString()));}
    private static DateTimeOffset? TokenExpiry(string token)
    {var payload=token.Split('.')[1].Replace('-','+').Replace('_','/');payload+=new string('=',(4-payload.Length%4)%4);using var doc=JsonDocument.Parse(Convert.FromBase64String(payload));return doc.RootElement.TryGetProperty("exp",out var exp)?DateTimeOffset.FromUnixTimeSeconds(exp.GetInt64()):null;}
}

public sealed class LoginViewModel
{
    public static LoginViewModel Create(string? returnUrl,bool showDemo,IReadOnlyList<DemoAccount> accounts)=>new(){ReturnUrl=returnUrl,ShowDemoAccounts=showDemo,DemoAccounts=accounts};
    [Required,EmailAddress] public string Email{get;set;}=string.Empty;
    [Required,DataType(DataType.Password)] public string Password{get;set;}=string.Empty;
    public bool RememberMe{get;set;}
    public string? ReturnUrl{get;set;}
    public bool ShowDemoAccounts{get;set;}
    public IReadOnlyList<DemoAccount> DemoAccounts{get;set;}=[];
}
public sealed record DemoAccount(string Role,string Email);

public sealed class ForgotPasswordViewModel
{
    [Required,EmailAddress] public string Email{get;set;}=string.Empty;
}
public sealed class ResetPasswordViewModel
{
    [Required,EmailAddress] public string Email{get;set;}=string.Empty;
    [Required] public string Token{get;set;}=string.Empty;
    [Required,DataType(DataType.Password),RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{8,}$",ErrorMessage="Use at least 8 characters with uppercase, lowercase, a number, and a symbol.")] public string NewPassword{get;set;}=string.Empty;
    [Required,DataType(DataType.Password),Compare(nameof(NewPassword),ErrorMessage="The passwords do not match.")] public string ConfirmPassword{get;set;}=string.Empty;
}
