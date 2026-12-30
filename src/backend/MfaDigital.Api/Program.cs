using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Identity;
using System.Threading.RateLimiting;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using MfaDigital.Api.Infrastructure.Persistence;
using MfaDigital.Api.Modules.Identity;
using MfaDigital.Api.Modules.Identity.Domain;
using MfaDigital.Api.Modules.Identity.Services;
using MfaDigital.Api.Modules.Missions;
using MfaDigital.Api.Modules.Organizations;
using MfaDigital.Api.Modules.CitizenServices;
using MfaDigital.Api.Modules.ConsularCases;
using MfaDigital.Api.Modules.Operations;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is required.");
builder.Services.AddOpenApi();
builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddIdentityCore<ApplicationUser>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 12;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
})
.AddRoles<ApplicationRole>().AddEntityFrameworkStores<AppDbContext>().AddDefaultTokenProviders();
builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<NotificationOutboxDispatcher>();
builder.Services.AddSingleton<INotificationFakeProvider, FakeNotificationProvider>();
builder.Services.AddHostedService<NotificationOutboxWorker>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = TokenService.ValidationParameters(builder.Configuration);
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var principal = context.Principal;
                if (!Guid.TryParse(principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ||
                    !Guid.TryParse(principal?.FindFirstValue("sid"), out var familyId))
                {
                    context.Fail("The access token has no valid session identity.");
                    return;
                }

                var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                var now = DateTime.UtcNow;
                var sessionActive = await db.RefreshTokens.AnyAsync(
                    token => token.UserId == userId && token.FamilyId == familyId &&
                             token.RevokedAtUtc == null && token.ExpiresAtUtc > now,
                    context.HttpContext.RequestAborted);
                var userEnabled = await db.Users.AnyAsync(
                    user => user.Id == userId && user.IsEnabled,
                    context.HttpContext.RequestAborted);

                if (!sessionActive || !userEnabled)
                    context.Fail("The access token session is no longer active.");
            }
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("identity-auth", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true }));
});
builder.Services.AddHealthChecks()
    .AddCheck("self", () => HealthCheckResult.Healthy(), tags: ["live"])
    .AddDbContextCheck<AppDbContext>("postgres", tags: ["ready"]);
var app = builder.Build();
if (app.Environment.IsDevelopment()) app.MapOpenApi();
app.MapGet("/api/v1", () => Results.Ok(new { name = "MFA Digital API", status = "prototype", notice = "Independent planning prototype; not an official government service." }));
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapIdentityEndpoints();
app.MapOrganizationEndpoints();
app.MapMissionEndpoints();
app.MapCitizenServiceEndpoints();
app.MapConsularCaseEndpoints();
app.MapOperationalEndpoints();
app.MapSlaAuditEndpoints();
app.MapNotificationOutboxEndpoints();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = check => check.Tags.Contains("live") });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });
app.Run();
public partial class Program { }
