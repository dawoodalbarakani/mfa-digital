using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MfaDigital.Api.Infrastructure.Persistence;
using Xunit;

namespace MfaDigital.Api.Tests;

public sealed class SlaAuditTests
{
    private static readonly Guid ActorId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    [Fact]
    public async Task Administrator_can_configure_sla_and_policy_change_is_audited()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", "Administrator");

        var response = await client.PostAsJsonAsync("/api/v1/operations/sla/policies", new
        {
            missionId = (Guid?)null,
            targetHours = 72,
            warningThresholdPercent = 80,
            enabled = true,
            reason = "Initial prototype SLA policy"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(1, await db.SlaPolicies.CountAsync());
        var audit = await db.AuditEvents.SingleAsync();
        Assert.Equal(ActorId, audit.ActorUserId);
        Assert.Equal("SlaPolicyCreated", audit.Action);
    }

    [Fact]
    public async Task Mission_officer_cannot_change_sla_policy_or_read_audit_events()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", "MissionOfficer");
        client.DefaultRequestHeaders.Add("X-Test-Mission", Guid.NewGuid().ToString());

        var write = await client.PostAsJsonAsync("/api/v1/operations/sla/policies", new
        {
            missionId = (Guid?)null,
            targetHours = 48,
            warningThresholdPercent = 75,
            enabled = true
        });
        var audit = await client.GetAsync("/api/v1/operations/audit/events");

        Assert.Equal(HttpStatusCode.Forbidden, write.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, audit.StatusCode);
    }

    [Fact]
    public async Task Sla_policy_rejects_invalid_target_and_warning_threshold()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", "Administrator");

        var response = await client.PostAsJsonAsync("/api/v1/operations/sla/policies", new
        {
            missionId = (Guid?)null,
            targetHours = 0,
            warningThresholdPercent = 100,
            enabled = true
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Empty(await db.SlaPolicies.ToListAsync());
        Assert.Empty(await db.AuditEvents.ToListAsync());
    }

    private static WebApplicationFactory<Program> CreateFactory()
    {
        var name = $"sla-audit-{Guid.NewGuid()}";
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.RemoveAll<AppDbContext>();
                services.AddAuthentication(options => options.DefaultAuthenticateScheme = "SlaAuditTest")
                    .AddScheme<AuthenticationSchemeOptions, SlaAuditTestAuthHandler>("SlaAuditTest", _ => { });
                services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(name));
            });
        });
    }

    private sealed class SlaAuditTestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue("X-Test-Role", out var role))
                return Task.FromResult(AuthenticateResult.NoResult());
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, ActorId.ToString()),
                new(ClaimTypes.Role, role.ToString())
            };
            claims.AddRange(Request.Headers["X-Test-Mission"].Select(value => new Claim("mission_id", value!)));
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(
                new ClaimsPrincipal(new ClaimsIdentity(claims, "SlaAuditTest")), "SlaAuditTest")));
        }
    }
}
