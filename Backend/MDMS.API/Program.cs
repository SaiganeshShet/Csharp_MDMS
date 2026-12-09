using System.IdentityModel.Tokens.Jwt;
using System.Text;
using MDMS.API.Middleware;
using MDMS.API.Services;
using MDMS.Application;
using MDMS.Application.Abstractions;
using MDMS.Application.Options;
using MDMS.Application.Security;
using MDMS.Domain.Enums;
using MDMS.Infrastructure;
using MDMS.Infrastructure.Persistence.Seed;
using MDMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddControllers();
builder.Services.AddScoped<ICurrentUser, CurrentUserService>();
builder.Services.AddScoped<PasswordResetEmailSender>();
builder.Services.AddScoped<BillPdfRenderer>();
builder.Services.AddScoped<EnterprisePdfRenderer>();
builder.Services.AddScoped<ZoneReportPdfRenderer>();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddOptions<JwtOptions>()
    .BindConfiguration(JwtOptions.SectionName);
builder.Services.AddOptions<SmtpOptions>()
    .BindConfiguration(SmtpOptions.SectionName);
builder.Services.AddOptions<CorsOptions>()
    .BindConfiguration(CorsOptions.SectionName);
builder.Services.AddOptions<FrontendOptions>()
    .BindConfiguration(FrontendOptions.SectionName);

var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
if (string.IsNullOrWhiteSpace(jwtOptions.Key) ||
    Encoding.UTF8.GetByteCount(jwtOptions.Key) < JwtOptions.MinimumKeyBytes)
{
    throw new InvalidOperationException(
        $"Jwt:Key is missing or shorter than {JwtOptions.MinimumKeyBytes} bytes. Supply a strong signing key via user-secrets or environment variables.");
}

if (string.IsNullOrWhiteSpace(jwtOptions.Issuer) || string.IsNullOrWhiteSpace(jwtOptions.Audience))
{
    throw new InvalidOperationException(
        "Jwt:Issuer and Jwt:Audience must be configured via user-secrets or environment variables.");
}

var corsOptions = builder.Configuration.GetSection(CorsOptions.SectionName).Get<CorsOptions>() ?? new CorsOptions();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key)),
            ClockSkew = TimeSpan.Zero,
            NameClaimType = JwtRegisteredClaimNames.Sub,
            RoleClaimType = "role"
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AuthorizationPolicies.EnterpriseAdminOnly, policy =>
        policy.RequireRole(nameof(UserRole.EnterpriseAdmin)));
    options.AddPolicy(AuthorizationPolicies.ZoneAdminOnly, policy =>
        policy.RequireRole(nameof(UserRole.ZoneAdmin)));
    options.AddPolicy(AuthorizationPolicies.EndUserOnly, policy =>
        policy.RequireRole(nameof(UserRole.EndUser)));
    options.AddPolicy(AuthorizationPolicies.ZoneOrEnterprise, policy =>
        policy.RequireRole(nameof(UserRole.ZoneAdmin), nameof(UserRole.EnterpriseAdmin)));
});

const string DefaultCorsPolicy = "DefaultCorsPolicy";
builder.Services.AddCors(options =>
{
    options.AddPolicy(DefaultCorsPolicy, policy =>
    {
        if (corsOptions.AllowedOrigins.Length > 0)
        {
            policy.WithOrigins(corsOptions.AllowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod();
        }
    });
});

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "MDMS API",
            Version = "v1",
            Description = "Meter Data Management System Web API"
        });

        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Paste a JWT Bearer token to authorize requests."
        });

        options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = []
        });
    });
}

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    await MdmsDbSeeder.SeedDevelopmentDataAsync(app.Services, app.Configuration);
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "MDMS API v1");
    });
}

app.UseHttpsRedirection();
app.UseCors(DefaultCorsPolicy);
app.UseAuthentication();
// JWTs remain cryptographically valid until expiry, so check account status on
// every authenticated request to revoke access immediately after deactivation.
app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true)
    {
        var idValue = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? context.User.FindFirstValue("sub");
        if (!Guid.TryParse(idValue, out var userId))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        var db = context.RequestServices.GetRequiredService<MdmsDbContext>();
        var active = await db.Users.AsNoTracking()
            .AnyAsync(user => user.Id == userId && user.Status == UserStatus.Active, context.RequestAborted);
        if (!active)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }
    }

    await next();
});
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program { }
