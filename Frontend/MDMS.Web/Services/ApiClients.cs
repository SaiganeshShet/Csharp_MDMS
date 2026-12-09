using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MDMS.Web.Models;
using Microsoft.AspNetCore.Authentication;

namespace MDMS.Web.Services;

public sealed record ApiProblem(string? Title, string? Detail, int? Status, IDictionary<string, string[]>? Errors = null);
public sealed record ApiResult<T>(T? Value, ApiProblem? Problem, HttpStatusCode StatusCode)
{
    public bool Succeeded => Problem is null && (int)StatusCode is >= 200 and < 300;
}
public sealed record LoginApiResponse(string? AccessToken, string? Token, DateTimeOffset? ExpiresAt);
public sealed record LoginApiRequest(string Email, string Password);
public sealed record ForgotPasswordApiRequest(string Email);
public sealed record ResetPasswordApiRequest(string Email,string Token,string NewPassword);
public sealed record ChangePasswordApiRequest(string CurrentPassword,string NewPassword);

public sealed class ApiBearerHandler(IHttpContextAccessor accessor) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var context = accessor.HttpContext;
        var token = context?.User.FindFirst("mdms_access_token")?.Value;
        var authenticatedRequest=!string.IsNullOrWhiteSpace(token);
        if (authenticatedRequest) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await base.SendAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.Unauthorized && authenticatedRequest && context is not null) context.Items[ApiUnauthorizedRedirectMiddleware.ItemKey] = true;
        return response;
    }
}

public sealed class ApiUnauthorizedRedirectMiddleware(RequestDelegate next)
{
    public const string ItemKey = "MDMS.ApiUnauthorized";
    public async Task InvokeAsync(HttpContext context)
    {
        await next(context);
        if (context.Items.ContainsKey(ItemKey) && !context.Response.HasStarted)
        {
            await context.SignOutAsync();
            context.Response.Clear();
            context.Response.Redirect("/login?expired=1");
        }
    }
}

public abstract class ApiClient(HttpClient client)
{
    public async Task<ApiResult<T>> GetAsync<T>(string path, CancellationToken ct = default) => await SendAsync<T>(new HttpRequestMessage(HttpMethod.Get, path), ct);
    public async Task<ApiResult<TOut>> PostAsync<TIn,TOut>(string path,TIn body,CancellationToken ct = default) => await SendAsync<TOut>(new HttpRequestMessage(HttpMethod.Post,path){Content=JsonContent.Create(body)},ct);
    public async Task<ApiResult<TOut>> PutAsync<TIn,TOut>(string path,TIn body,CancellationToken ct = default) => await SendAsync<TOut>(new HttpRequestMessage(HttpMethod.Put,path){Content=JsonContent.Create(body)},ct);
    public async Task<ApiResult<TOut>> PatchAsync<TIn,TOut>(string path,TIn body,CancellationToken ct = default) => await SendAsync<TOut>(new HttpRequestMessage(HttpMethod.Patch,path){Content=JsonContent.Create(body)},ct);
    public async Task<ApiResult<byte[]>> GetFileAsync(string path,CancellationToken ct = default)
    {
        using var request=new HttpRequestMessage(HttpMethod.Get,path); using var response=await client.SendAsync(request,ct);
        if(response.IsSuccessStatusCode) return new(await response.Content.ReadAsByteArrayAsync(ct),null,response.StatusCode);
        return new(default,await ReadProblem(response,ct),response.StatusCode);
    }
    private async Task<ApiResult<T>> SendAsync<T>(HttpRequestMessage request,CancellationToken ct)
    {
        using(request) using(var response=await client.SendAsync(request,ct))
        {
            if(response.IsSuccessStatusCode)
            {
                if(response.Content.Headers.ContentLength==0) return new(default,null,response.StatusCode);
                try{return new(await response.Content.ReadFromJsonAsync<T>(cancellationToken:ct),null,response.StatusCode);}
                catch(JsonException){return new(default,new("Invalid API response","The API returned data in an unexpected format.",(int)response.StatusCode),response.StatusCode);}
            }
            return new(default,await ReadProblem(response,ct),response.StatusCode);
        }
    }
    private static async Task<ApiProblem> ReadProblem(HttpResponseMessage response,CancellationToken ct)
    {
        try{return await response.Content.ReadFromJsonAsync<ApiProblem>(cancellationToken:ct) ?? new("API request failed",response.ReasonPhrase,(int)response.StatusCode);}
        catch{return new("API request failed",response.ReasonPhrase,(int)response.StatusCode);}
    }
}

public sealed class AuthApiClient(HttpClient client) : ApiClient(client)
{
    public Task<ApiResult<LoginApiResponse>> LoginAsync(string email,string password,CancellationToken ct=default)=>PostAsync<LoginApiRequest,LoginApiResponse>("api/auth/login",new(email,password),ct);
    public Task<ApiResult<JsonElement>> ForgotPasswordAsync(string email,CancellationToken ct=default)=>PostAsync<ForgotPasswordApiRequest,JsonElement>("api/auth/forgot-password",new(email),ct);
    public Task<ApiResult<JsonElement>> ResetPasswordAsync(string email,string token,string newPassword,CancellationToken ct=default)=>PostAsync<ResetPasswordApiRequest,JsonElement>("api/auth/reset-password",new(email,token,newPassword),ct);
    public Task<ApiResult<JsonElement>> ChangePasswordAsync(string currentPassword,string newPassword,CancellationToken ct=default)=>PostAsync<ChangePasswordApiRequest,JsonElement>("api/auth/change-password",new(currentPassword,newPassword),ct);
}
public sealed class ZonesApiClient(HttpClient c):ApiClient(c)
{
    public Task<ApiResult<WebPagedResult<EnterpriseZoneData>>> ListEnterpriseAsync(int page,int pageSize,string? search,string? status,CancellationToken ct=default)=>GetAsync<WebPagedResult<EnterpriseZoneData>>($"api/enterprise/zones?page={page}&pageSize={pageSize}&search={Uri.EscapeDataString(search??"")}&status={Uri.EscapeDataString(status??"")}",ct);
    public Task<ApiResult<EnterpriseZoneDetailsData>> GetEnterpriseAsync(Guid id,CancellationToken ct=default)=>GetAsync<EnterpriseZoneDetailsData>($"api/enterprise/zones/{id}",ct);
    public Task<ApiResult<EnterpriseZoneData>> CreateEnterpriseAsync(EnterpriseZoneFormModel model,CancellationToken ct=default)=>PostAsync<EnterpriseZoneWriteData,EnterpriseZoneData>("api/enterprise/zones",model.ToRequest(),ct);
    public Task<ApiResult<EnterpriseZoneData>> UpdateEnterpriseAsync(Guid id,EnterpriseZoneFormModel model,CancellationToken ct=default)=>PutAsync<EnterpriseZoneWriteData,EnterpriseZoneData>($"api/enterprise/zones/{id}",model.ToRequest(),ct);
    public Task<ApiResult<JsonElement>> SetEnterpriseStatusAsync(Guid id,bool active,CancellationToken ct=default)=>PatchAsync<bool,JsonElement>($"api/enterprise/zones/{id}/status",active,ct);
}
public sealed class MetersApiClient(HttpClient c):ApiClient(c)
{
    public Task<ApiResult<EnterpriseDashboardData>> EnterpriseDashboardAsync(CancellationToken ct=default)=>GetAsync<EnterpriseDashboardData>("api/enterprise/dashboard",ct);
    public Task<ApiResult<ZoneDashboardData>> DashboardAsync(CancellationToken ct=default)=>GetAsync<ZoneDashboardData>("api/zone/dashboard",ct);
    public Task<ApiResult<WebPagedResult<ZoneMeterData>>> ListZoneAsync(int page,int pageSize,string? search,string? status,string? sort,string? sortDir,CancellationToken ct=default)=>GetAsync<WebPagedResult<ZoneMeterData>>($"api/zone/meters?page={page}&pageSize={pageSize}&search={Uri.EscapeDataString(search??"")}&status={Uri.EscapeDataString(status??"")}&sort={Uri.EscapeDataString(sort??"")}&sortDir={Uri.EscapeDataString(sortDir??"")}",ct);
    public Task<ApiResult<ZoneMeterDetailData>> GetZoneAsync(Guid id,CancellationToken ct=default)=>GetAsync<ZoneMeterDetailData>($"api/zone/meters/{id}",ct);
    public Task<ApiResult<IReadOnlyList<string>>> ZoneNumbersAsync(CancellationToken ct=default)=>GetAsync<IReadOnlyList<string>>("api/zone/meters/numbers",ct);
    public Task<ApiResult<ZoneMeterData>> CreateZoneAsync(ZoneMeterFormModel m,CancellationToken ct=default)=>PostAsync<ZoneMeterFormModel,ZoneMeterData>("api/zone/meters",m,ct);
    public Task<ApiResult<ZoneMeterData>> UpdateZoneAsync(Guid id,ZoneMeterFormModel m,CancellationToken ct=default)=>PutAsync<ZoneMeterFormModel,ZoneMeterData>($"api/zone/meters/{id}",m,ct);
    public Task<ApiResult<JsonElement>> SetZoneStatusAsync(Guid id,bool active,CancellationToken ct=default)=>PatchAsync<bool,JsonElement>($"api/zone/meters/{id}/status",active,ct);
    public Task<ApiResult<JsonElement>> BulkDeactivateZoneAsync(Guid[] ids,CancellationToken ct=default)=>PostAsync<Guid[],JsonElement>("api/zone/meters/bulk-deactivate",ids,ct);
    public Task<ApiResult<byte[]>> ExportZoneAsync(string? search,string? status,CancellationToken ct=default)=>GetFileAsync($"api/zone/meters/export?search={Uri.EscapeDataString(search??"")}&status={Uri.EscapeDataString(status??"")}",ct);
    public Task<ApiResult<JsonElement>> ImportZoneAsync(ZoneMeterImportRow[] rows,CancellationToken ct=default)=>PostAsync<ZoneMeterImportRow[],JsonElement>("api/zone/meters/import/confirm",rows,ct);
    public Task<ApiResult<WebPagedResult<EnterpriseMeterData>>> ListEnterpriseAsync(int page,int pageSize,string? search,string? status,Guid? zoneId,CancellationToken ct=default)=>GetAsync<WebPagedResult<EnterpriseMeterData>>($"api/enterprise/meters?page={page}&pageSize={pageSize}&search={Uri.EscapeDataString(search??"")}&status={Uri.EscapeDataString(status??"")}&zoneId={zoneId}",ct);
    public Task<ApiResult<byte[]>> ExportEnterpriseAsync(string? search,string? status,Guid? zoneId,CancellationToken ct=default)=>GetFileAsync($"api/enterprise/meters/export?search={Uri.EscapeDataString(search??"")}&status={Uri.EscapeDataString(status??"")}&zoneId={zoneId}",ct);
}
public sealed class CustomersApiClient(HttpClient c):ApiClient(c)
{
    public Task<ApiResult<WebPagedResult<ZoneCustomerData>>> ListZoneAsync(int page,int pageSize,string? search,string? status,CancellationToken ct=default)=>GetAsync<WebPagedResult<ZoneCustomerData>>($"api/zone/customers?page={page}&pageSize={pageSize}&search={Uri.EscapeDataString(search??"")}&status={Uri.EscapeDataString(status??"")}",ct);
    public Task<ApiResult<ZoneCustomerDetailData>> GetZoneAsync(Guid id,CancellationToken ct=default)=>GetAsync<ZoneCustomerDetailData>($"api/zone/customers/{id}",ct);
    public Task<ApiResult<ZoneCustomerData>> CreateZoneAsync(ZoneCustomerFormModel m,CancellationToken ct=default)=>PostAsync<ZoneCustomerFormModel,ZoneCustomerData>("api/zone/customers",m,ct);
    public Task<ApiResult<ZoneCustomerData>> UpdateZoneAsync(Guid id,ZoneCustomerFormModel m,CancellationToken ct=default)=>PutAsync<ZoneCustomerFormModel,ZoneCustomerData>($"api/zone/customers/{id}",m,ct);
    public Task<ApiResult<JsonElement>> SetZoneStatusAsync(Guid id,bool active,CancellationToken ct=default)=>PatchAsync<bool,JsonElement>($"api/zone/customers/{id}/status",active,ct);
    public Task<ApiResult<WebPagedResult<EnterpriseUserData>>> ListEnterpriseAsync(int page,int pageSize,string? search,string? role,string? status,Guid? zoneId,CancellationToken ct=default)=>GetAsync<WebPagedResult<EnterpriseUserData>>($"api/enterprise/users?page={page}&pageSize={pageSize}&search={Uri.EscapeDataString(search??"")}&role={Uri.EscapeDataString(role??"")}&status={Uri.EscapeDataString(status??"")}&zoneId={zoneId}",ct);
    public Task<ApiResult<EnterpriseUserData>> UpdateEnterpriseAsync(Guid id,EnterpriseUserFormModel model,CancellationToken ct=default)=>PutAsync<EnterpriseUserWriteData,EnterpriseUserData>($"api/enterprise/users/{id}",new(model.FullName,model.Email,model.Phone,model.Role,model.ZoneId),ct);
    public Task<ApiResult<EnterpriseUserData>> GetEnterpriseAsync(Guid id,CancellationToken ct=default)=>GetAsync<EnterpriseUserData>($"api/enterprise/users/{id}",ct);
    public Task<ApiResult<JsonElement>> SetEnterpriseStatusAsync(Guid id,bool active,CancellationToken ct=default)=>PatchAsync<bool,JsonElement>($"api/enterprise/users/{id}/status",active,ct);
    public Task<ApiResult<EnterpriseUserCountsData>> EnterpriseCountsAsync(int year,CancellationToken ct=default)=>GetAsync<EnterpriseUserCountsData>($"api/enterprise/users/counts?year={year}",ct);
}
public sealed class BillsApiClient(HttpClient c):ApiClient(c)
{
    public Task<ApiResult<WebPagedResult<BillItemData>>> ListAsync(int page,int pageSize,string? status,CancellationToken ct=default)
        =>GetAsync<WebPagedResult<BillItemData>>($"api/end-user/bills?page={page}&pageSize={pageSize}&status={Uri.EscapeDataString(status??"")}",ct);
    public Task<ApiResult<BillDetailsData>> GetBillAsync(Guid id,CancellationToken ct=default)=>GetAsync<BillDetailsData>($"api/end-user/bills/{id}",ct);
    public Task<ApiResult<byte[]>> DownloadPdfAsync(Guid id,CancellationToken ct=default)=>GetFileAsync($"api/bills/{id}/pdf",ct);
}
public sealed class ConsumptionApiClient(HttpClient c):ApiClient(c)
{
    public Task<ApiResult<UserDashboardData>> GetDashboardAsync(CancellationToken ct=default)=>GetAsync<UserDashboardData>("api/end-user/dashboard",ct);
    public Task<ApiResult<MeterDataPageData>> GetMeterDataAsync(DateTime from,DateTime to,string period,CancellationToken ct=default)
        =>GetAsync<MeterDataPageData>($"api/end-user/meter-data?from={Uri.EscapeDataString(from.ToString("yyyy-MM-dd"))}&to={Uri.EscapeDataString(to.ToString("yyyy-MM-dd"))}&period={Uri.EscapeDataString(period)}",ct);
    public Task<ApiResult<JsonElement>> GetMeterDataSeriesAsync(DateTime from,DateTime to,string period,CancellationToken ct=default)
        =>GetAsync<JsonElement>($"api/end-user/meter-data?from={Uri.EscapeDataString(from.ToString("yyyy-MM-dd"))}&to={Uri.EscapeDataString(to.ToString("yyyy-MM-dd"))}&period={Uri.EscapeDataString(period)}",ct);
    public Task<ApiResult<JsonElement>> GetSeriesAsync(string period,DateTime? from=null,DateTime? to=null,CancellationToken ct=default)
    {
        var query=$"?period={Uri.EscapeDataString(period)}";
        if(from.HasValue)query+=$"&from={Uri.EscapeDataString(from.Value.ToUniversalTime().ToString("O"))}";
        if(to.HasValue)query+=$"&to={Uri.EscapeDataString(to.Value.ToUniversalTime().ToString("O"))}";
        return GetAsync<JsonElement>("api/consumption"+query,ct);
    }
}
public sealed class AlertsApiClient(HttpClient c):ApiClient(c)
{
    public Task<ApiResult<IReadOnlyList<AlertData>>> ListAsync(string filter,CancellationToken ct=default)=>GetAsync<IReadOnlyList<AlertData>>($"api/end-user/alerts?filter={Uri.EscapeDataString(filter)}",ct);
    public Task<ApiResult<JsonElement>> MarkReadAsync(Guid id,CancellationToken ct=default)=>PatchAsync<object,JsonElement>($"api/end-user/alerts/{id}/read",new{},ct);
    public Task<ApiResult<JsonElement>> MarkAllReadAsync(CancellationToken ct=default)=>PostAsync<object,JsonElement>("api/end-user/alerts/read-all",new{},ct);
    public Task<ApiResult<IReadOnlyList<ZoneAlertData>>> ListZoneAsync(string? severity,string? status,CancellationToken ct=default)=>GetAsync<IReadOnlyList<ZoneAlertData>>($"api/zone/alerts?severity={Uri.EscapeDataString(severity??"")}&status={Uri.EscapeDataString(status??"")}",ct);
    public Task<ApiResult<IReadOnlyList<EnterpriseAlertData>>> ListEnterpriseAsync(string? severity,string? status,Guid? zoneId,CancellationToken ct=default)=>GetAsync<IReadOnlyList<EnterpriseAlertData>>($"api/enterprise/alerts?severity={Uri.EscapeDataString(severity??"")}&status={Uri.EscapeDataString(status??"")}&zoneId={zoneId}",ct);
}
public sealed class NotificationsApiClient(HttpClient c):ApiClient(c)
{
    public Task<ApiResult<JsonElement>> ListLatestAsync(CancellationToken ct=default)=>GetAsync<JsonElement>("api/notifications?page=1&pageSize=200&sort=date&sortDir=desc",ct);
    public Task<ApiResult<JsonElement>> MarkReadAsync(Guid id,CancellationToken ct=default)=>PatchAsync<object,JsonElement>($"api/notifications/{id}/read",new{},ct);
    public Task<ApiResult<JsonElement>> MarkAllReadAsync(CancellationToken ct=default)=>PostAsync<object,JsonElement>("api/notifications/read-all",new{},ct);
}
public sealed class AuditLogsApiClient(HttpClient c):ApiClient(c)
{
    public Task<ApiResult<WebPagedResult<EnterpriseAuditData>>> ListEnterpriseAsync(int page,int pageSize,string? user,string? status,DateTime? from,DateTime? to,CancellationToken ct=default)=>GetAsync<WebPagedResult<EnterpriseAuditData>>($"api/enterprise/audit-logs?page={page}&pageSize={pageSize}&user={Uri.EscapeDataString(user??"")}&status={Uri.EscapeDataString(status??"")}&from={from?.ToString("yyyy-MM-dd")}&to={to?.ToString("yyyy-MM-dd")}",ct);
    public Task<ApiResult<byte[]>> ExportEnterpriseAsync(string? user,string? status,DateTime? from,DateTime? to,string format,CancellationToken ct=default)=>GetFileAsync($"api/enterprise/audit-logs/export?user={Uri.EscapeDataString(user??"")}&status={Uri.EscapeDataString(status??"")}&from={from?.ToString("yyyy-MM-dd")}&to={to?.ToString("yyyy-MM-dd")}&format={Uri.EscapeDataString(format)}",ct);
}
public sealed class SettingsApiClient(HttpClient c):ApiClient(c)
{
    public Task<ApiResult<UserProfileData>> GetProfileAsync(CancellationToken ct=default)=>GetAsync<UserProfileData>("api/users/me/profile",ct);
    public Task<ApiResult<UserProfileData>> UpdateProfileAsync(ProfileFormModel model,CancellationToken ct=default)=>PutAsync<ProfileFormModel,UserProfileData>("api/users/me/profile",model,ct);
    public Task<ApiResult<NotificationPreferencesData>> GetNotificationPreferencesAsync(CancellationToken ct=default)=>GetAsync<NotificationPreferencesData>("api/users/me/notification-preferences",ct);
    public Task<ApiResult<NotificationPreferencesData>> UpdateNotificationPreferencesAsync(NotificationPreferencesFormModel model,CancellationToken ct=default)=>PutAsync<NotificationPreferencesFormModel,NotificationPreferencesData>("api/users/me/notification-preferences",model,ct);
    public Task<ApiResult<ZoneSettingsData>> GetZoneSettingsAsync(CancellationToken ct=default)=>GetAsync<ZoneSettingsData>("api/zone/settings",ct);
    public Task<ApiResult<ZoneSettingsData>> UpdateZoneSettingsAsync(ZoneSettingsData model,CancellationToken ct=default)=>PutAsync<ZoneSettingsData,ZoneSettingsData>("api/zone/settings",model,ct);
    public Task<ApiResult<EnterpriseSettingsData>> GetEnterpriseSettingsAsync(CancellationToken ct=default)=>GetAsync<EnterpriseSettingsData>("api/enterprise/settings",ct);
    public Task<ApiResult<EnterpriseSettingsData>> UpdateEnterpriseSettingsAsync(EnterpriseSettingsData model,CancellationToken ct=default)=>PutAsync<EnterpriseSettingsData,EnterpriseSettingsData>("api/enterprise/settings",model,ct);
}
public sealed class ReportsApiClient(HttpClient c):ApiClient(c)
{
    public Task<ApiResult<ZoneReportData>> GetZoneReportAsync(DateTime from,DateTime to,Guid? meterId,CancellationToken ct=default)=>GetAsync<ZoneReportData>($"api/zone/reports/consumption?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}&meterId={meterId}",ct);
    public Task<ApiResult<byte[]>> ExportZoneReportAsync(DateTime from,DateTime to,Guid? meterId,string format,CancellationToken ct=default)=>GetFileAsync($"api/zone/reports/consumption/export?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}&meterId={meterId}&format={Uri.EscapeDataString(format)}",ct);
    public Task<ApiResult<EnterpriseReportData>> GetEnterpriseComparisonAsync(string period,CancellationToken ct=default)=>GetAsync<EnterpriseReportData>($"api/enterprise/reports/comparison?period={Uri.EscapeDataString(period)}",ct);
    public Task<ApiResult<byte[]>> ExportEnterpriseComparisonAsync(string period,string format,CancellationToken ct=default)=>GetFileAsync($"api/enterprise/reports/comparison/export?period={Uri.EscapeDataString(period)}&format={Uri.EscapeDataString(format)}",ct);
}
public sealed class ImportApiClient(HttpClient c):ApiClient(c) { }
public sealed class MapApiClient(HttpClient c):ApiClient(c)
{
    public Task<ApiResult<IReadOnlyList<EnterpriseMapZoneData>>> ZonesAsync(CancellationToken ct=default)=>GetAsync<IReadOnlyList<EnterpriseMapZoneData>>("api/enterprise/map/zones",ct);
    public Task<ApiResult<EnterpriseMapSummaryData>> SummaryAsync(Guid id,CancellationToken ct=default)=>GetAsync<EnterpriseMapSummaryData>($"api/enterprise/map/zones/{id}/summary",ct);
}
