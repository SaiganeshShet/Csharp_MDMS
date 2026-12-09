using System.Text;
using MDMS.API.Options;
using MDMS.Infrastructure;
using MDMS.Infrastructure.Persistence.Seed;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddControllers();
builder.Services.AddScoped<MDMS.API.Services.PasswordResetEmailSender>();
builder.Services.AddSingleton<MDMS.API.Services.BillPdfRenderer>();
builder.Services.AddSingleton<MDMS.API.Services.ZoneReportPdfRenderer>();
builder.Services.AddSingleton<MDMS.API.Services.EnterprisePdfRenderer>();

// Bind externalized configuration (supplied via dotnet user-secrets or environment variables).
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddOptions<JwtOptions>()
    .BindConfiguration(JwtOptions.SectionName);
builder.Services.AddOptions<SmtpOptions>()
    .BindConfiguration(SmtpOptions.SectionName);
builder.Services.AddOptions<CorsOptions>()
    .BindConfiguration(CorsOptions.SectionName);

var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
var corsOptions = builder.Configuration.GetSection(CorsOptions.SectionName).Get<CorsOptions>() ?? new CorsOptions();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = !string.IsNullOrWhiteSpace(jwtOptions.Issuer),
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = !string.IsNullOrWhiteSpace(jwtOptions.Audience),
            ValidAudience = jwtOptions.Audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = !string.IsNullOrWhiteSpace(jwtOptions.Key),
            IssuerSigningKey = string.IsNullOrWhiteSpace(jwtOptions.Key)
                ? null
                : new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key)),
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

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
app.Use(async (context,next)=>
{
    if(context.User.Identity?.IsAuthenticated==true)
    {
        var raw=context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value??context.User.FindFirst("sub")?.Value;
        if(!Guid.TryParse(raw,out var userId)||!await context.RequestServices.GetRequiredService<MDMS.Infrastructure.Persistence.MdmsDbContext>().Users.AsNoTracking().AnyAsync(u=>u.Id==userId&&u.Status==MDMS.Domain.Enums.UserStatus.Active,context.RequestAborted))
        {
            context.Response.StatusCode=StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new ProblemDetails{Status=403,Title="Forbidden",Detail="The account is unavailable."},context.RequestAborted);
            return;
        }
    }
    await next();
});
app.UseAuthorization();

app.MapControllers();

app.Run();
