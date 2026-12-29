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
using MfaDigital.Api.Modules.CitizenServices.Domain;
using MfaDigital.Api.Modules.ConsularCases.Domain;
using Xunit;

namespace MfaDigital.Api.Tests;

public sealed class OperationalDashboardTests
{
    [Fact]
    public async Task Dashboard_requires_authentication()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/operations/dashboard")).StatusCode);
    }

    [Fact]
    public async Task Read_only_role_can_view_dashboard_but_cannot_export()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", "ReadOnly");
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/operations/dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/operations/exports/consular-cases")).StatusCode);
    }

    [Fact]
    public async Task Mission_officer_dashboard_is_scoped_to_assigned_missions()
    {
        using var factory = CreateFactory();
        var missionA = Guid.NewGuid();
        var missionB = Guid.NewGuid();
        await SeedRequestAsync(factory, missionA, ServiceRequestStatus.Submitted);
        await SeedRequestAsync(factory, missionB, ServiceRequestStatus.Approved);

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", "MissionOfficer");
        client.DefaultRequestHeaders.Add("X-Test-Mission", missionA.ToString());
        var response = await client.GetFromJsonAsync<DashboardResponse>("/api/v1/operations/dashboard");

        Assert.NotNull(response);
        Assert.Equal(1, response.ServiceRequests.Total);
        Assert.Equal(1, response.ServiceRequests.ByStatus.Single().Count);
        Assert.Equal("Submitted", response.ServiceRequests.ByStatus.Single().Status);
    }

    private static async Task SeedRequestAsync(WebApplicationFactory<Program> factory, Guid missionId, ServiceRequestStatus status)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = new ServiceDefinition { Code = Guid.NewGuid().ToString("N"), NameAr = "خدمة", NameEn = "Service", DescriptionAr = "وصف", DescriptionEn = "Description" };
        var beneficiary = new BeneficiaryProfile { MissionId = missionId, ReferenceCode = Guid.NewGuid().ToString("N"), FullNameAr = "مستفيد", FullNameEn = "Beneficiary" };
        db.ServiceDefinitions.Add(service);
        db.BeneficiaryProfiles.Add(beneficiary);
        db.ServiceRequests.Add(new ServiceRequest { TrackingNumber = Guid.NewGuid().ToString("N"), MissionId = missionId, ServiceDefinition = service, Beneficiary = beneficiary, Status = status });
        await db.SaveChangesAsync();
    }

    private static WebApplicationFactory<Program> CreateFactory()
    {
        var name = $"operations-{Guid.NewGuid()}";
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.RemoveAll<AppDbContext>();
                services.AddAuthentication(options => options.DefaultAuthenticateScheme = "OperationsTest")
                    .AddScheme<AuthenticationSchemeOptions, OperationsTestAuthHandler>("OperationsTest", _ => { });
                services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(name));
            });
        });
    }

    private sealed record DashboardResponse(ServiceRequestSummary ServiceRequests);
    private sealed record ServiceRequestSummary(int Total, IReadOnlyList<StatusCount> ByStatus);
    private sealed record StatusCount(string Status, int Count);

    private sealed class OperationsTestAuthHandler(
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
                new(ClaimTypes.NameIdentifier, "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
                new(ClaimTypes.Role, role.ToString())
            };
            claims.AddRange(Request.Headers["X-Test-Mission"].Select(value => new Claim("mission_id", value!)));
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(
                new ClaimsPrincipal(new ClaimsIdentity(claims, "OperationsTest")), "OperationsTest")));
        }
    }
}
