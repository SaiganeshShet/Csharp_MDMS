using MDMS.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.Cookie.Name = "MDMS.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.SlidingExpiration = true;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.LoginPath = "/login";
    options.AccessDeniedPath = "/access-denied";
    options.Events.OnRedirectToLogin = ctx => { ctx.Response.Redirect("/login?returnUrl=" + Uri.EscapeDataString(ctx.Request.Path + ctx.Request.QueryString)); return Task.CompletedTask; };
    options.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.Redirect("/access-denied"); return Task.CompletedTask; };
});
builder.Services.AddAuthorization();

var apiBaseUrl = builder.Configuration["Api:BaseUrl"];
if (string.IsNullOrWhiteSpace(apiBaseUrl) || !Uri.TryCreate(apiBaseUrl, UriKind.Absolute, out var baseUri))
    throw new InvalidOperationException("Api:BaseUrl must be configured as an absolute API URL.");
builder.Services.AddTransient<ApiBearerHandler>();
builder.Services.AddHttpClient<AuthApiClient>(client => client.BaseAddress = baseUri).AddHttpMessageHandler<ApiBearerHandler>();
builder.Services.AddHttpClient<ZonesApiClient>(client => client.BaseAddress = baseUri).AddHttpMessageHandler<ApiBearerHandler>();
builder.Services.AddHttpClient<MetersApiClient>(client => client.BaseAddress = baseUri).AddHttpMessageHandler<ApiBearerHandler>();
builder.Services.AddHttpClient<CustomersApiClient>(client => client.BaseAddress = baseUri).AddHttpMessageHandler<ApiBearerHandler>();
builder.Services.AddHttpClient<BillsApiClient>(client => client.BaseAddress = baseUri).AddHttpMessageHandler<ApiBearerHandler>();
builder.Services.AddHttpClient<ConsumptionApiClient>(client => client.BaseAddress = baseUri).AddHttpMessageHandler<ApiBearerHandler>();
builder.Services.AddHttpClient<AlertsApiClient>(client => client.BaseAddress = baseUri).AddHttpMessageHandler<ApiBearerHandler>();
builder.Services.AddHttpClient<NotificationsApiClient>(client => client.BaseAddress = baseUri).AddHttpMessageHandler<ApiBearerHandler>();
builder.Services.AddHttpClient<AuditLogsApiClient>(client => client.BaseAddress = baseUri).AddHttpMessageHandler<ApiBearerHandler>();
builder.Services.AddHttpClient<SettingsApiClient>(client => client.BaseAddress = baseUri).AddHttpMessageHandler<ApiBearerHandler>();
builder.Services.AddHttpClient<ReportsApiClient>(client => client.BaseAddress = baseUri).AddHttpMessageHandler<ApiBearerHandler>();
builder.Services.AddHttpClient<ImportApiClient>(client => client.BaseAddress = baseUri).AddHttpMessageHandler<ApiBearerHandler>();
builder.Services.AddHttpClient<MapApiClient>(client => client.BaseAddress = baseUri).AddHttpMessageHandler<ApiBearerHandler>();
builder.Services.AddHttpClient<IMdmsApiClient, MdmsApiClient>(client => client.BaseAddress = baseUri).AddHttpMessageHandler<ApiBearerHandler>();
builder.Services.AddScoped<MDMS.Web.ViewComponents.NotificationsViewComponent>();

var app = builder.Build();
app.UseExceptionHandler("/500");
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseStatusCodePagesWithReExecute("/errors/{0}");
app.UseAuthentication();
app.UseMiddleware<ApiUnauthorizedRedirectMiddleware>();
app.UseAuthorization();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.Run();
