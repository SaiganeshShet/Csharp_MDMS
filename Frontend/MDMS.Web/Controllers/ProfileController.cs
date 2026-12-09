using MDMS.Web.Models;
using MDMS.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Web.Controllers;

[Authorize,Route("profile")]
public sealed class ProfileController(SettingsApiClient settings,AuthApiClient auth):Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery]string tab="profile",CancellationToken ct=default)
    {
        if(tab is not("profile" or "security" or "notifications"))tab="profile";
        var profile=await settings.GetProfileAsync(ct);var preferences=await settings.GetNotificationPreferencesAsync(ct);
        var model=new ProfilePageViewModel{Tab=tab,Profile=profile.Value,Preferences=preferences.Value,Error=profile.Problem?.Detail??preferences.Problem?.Detail,
            Success=TempData["ProfileSuccess"] as string,
            ProfileForm=profile.Value is null?new():new ProfileFormModel{FullName=profile.Value.FullName,Email=profile.Value.Email,Phone=profile.Value.Phone},
            PreferencesForm=new NotificationPreferencesFormModel{EmailEnabled=preferences.Value?.EmailEnabled??true,SmsEnabled=preferences.Value?.SmsEnabled??false}};
        return View(model);
    }

    [HttpPost("profile"),ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveProfile([Bind(Prefix="ProfileForm")]ProfileFormModel model,CancellationToken ct)
    {
        if(!ModelState.IsValid)return await RebuildView("profile",model,null,null,ct);
        var result=await settings.UpdateProfileAsync(model,ct);
        if(!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty,result.Problem?.Detail??"Profile could not be saved.");
            return await RebuildView("profile",model,null,null,ct);
        }
        TempData["ProfileSuccess"]="Profile updated successfully.";return RedirectToAction(nameof(Index),new{tab="profile"});
    }

    [HttpPost("security"),ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSecurity([Bind(Prefix="SecurityForm")]SecurityFormModel model,CancellationToken ct)
    {
        if(!ModelState.IsValid)return await RebuildView("security",null,model,null,ct);
        var result=await auth.ChangePasswordAsync(model.CurrentPassword,model.NewPassword,ct);
        if(!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty,result.Problem?.Detail??"Password could not be changed.");
            return await RebuildView("security",null,model,null,ct);
        }
        TempData["ProfileSuccess"]="Password changed successfully.";return RedirectToAction(nameof(Index),new{tab="security"});
    }

    [HttpPost("notifications"),ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveNotifications([Bind(Prefix="PreferencesForm")]NotificationPreferencesFormModel model,CancellationToken ct)
    {
        var result=await settings.UpdateNotificationPreferencesAsync(model,ct);
        if(!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty,result.Problem?.Detail??"Notification preferences could not be saved.");
            return await RebuildView("notifications",null,null,model,ct);
        }
        TempData["ProfileSuccess"]="Notification preferences saved.";return RedirectToAction(nameof(Index),new{tab="notifications"});
    }

    private async Task<IActionResult> RebuildView(string tab,ProfileFormModel? profileForm,SecurityFormModel? securityForm,NotificationPreferencesFormModel? preferencesForm,CancellationToken ct)
    {
        var profile=await settings.GetProfileAsync(ct);var prefs=await settings.GetNotificationPreferencesAsync(ct);
        return View("Index",new ProfilePageViewModel{Tab=tab,Profile=profile.Value,Preferences=prefs.Value,Error=profile.Problem?.Detail??prefs.Problem?.Detail,
            ProfileForm=profileForm??(profile.Value is null?new():new ProfileFormModel{FullName=profile.Value.FullName,Email=profile.Value.Email,Phone=profile.Value.Phone}),
            SecurityForm=securityForm??new(),PreferencesForm=preferencesForm??new NotificationPreferencesFormModel{EmailEnabled=prefs.Value?.EmailEnabled??true,SmsEnabled=prefs.Value?.SmsEnabled??false}});
    }
}
