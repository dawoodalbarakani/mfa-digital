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

public sealed class CitizenServicesModuleTests
{
    private static WebApplicationFactory<Program> CreateFactory()
    {
        var databaseName = $"citizen-services-{Guid.NewGuid()}";
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.RemoveAll<AppDbContext>();
                services.AddAuthentication(options => options.DefaultAuthenticateScheme = "CitizenTest")
                    .AddScheme<AuthenticationSchemeOptions, CitizenTestAuthHandler>("CitizenTest", _ => { });
                services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(databaseName));
            });
        });
    }

    [Fact]
    public async Task Service_catalog_is_readable_anonymously_but_writes_require_administrator()
    {
        using var factory = CreateFactory();
        using var anonymous = factory.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await anonymous.GetAsync("/api/v1/services")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await anonymous.PostAsJsonAsync("/api/v1/services", new
            {
                code = "PASSPORT-RENEWAL", nameAr = "تجديد جواز السفر",
                nameEn = "Passport renewal", descriptionAr = "خدمة تجريبية",
                descriptionEn = "Synthetic service"
            })).StatusCode);

        using var administrator = factory.CreateClient();
        administrator.DefaultRequestHeaders.Add("X-Test-Role", "Administrator");
        var created = await administrator.PostAsJsonAsync("/api/v1/services", new
        {
            code = "PASSPORT-RENEWAL", nameAr = "تجديد جواز السفر",
            nameEn = "Passport renewal", descriptionAr = "خدمة تجريبية",
            descriptionEn = "Synthetic service"
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
    }

    [Fact]
    public async Task Service_codes_are_unique_without_case_sensitivity()
    {
        using var factory = CreateFactory();
        using var administrator = factory.CreateClient();
        administrator.DefaultRequestHeaders.Add("X-Test-Role", "Administrator");
        var payload = new
        {
            code = "VISA-INFO", nameAr = "معلومات التأشيرة",
            nameEn = "Visa information", descriptionAr = "وصف تجريبي",
            descriptionEn = "Synthetic description"
        };

        Assert.Equal(HttpStatusCode.Created,
            (await administrator.PostAsJsonAsync("/api/v1/services", payload)).StatusCode);
        var duplicate = await administrator.PostAsJsonAsync("/api/v1/services", new
        {
            code = "visa-info", nameAr = "معلومات أخرى",
            nameEn = "Other information", descriptionAr = "وصف",
            descriptionEn = "Description"
        });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Fact]
    public async Task Service_request_creation_requires_an_authenticated_mission_officer()
    {
        using var factory = CreateFactory();
        using var anonymous = factory.CreateClient();
        var response = await anonymous.PostAsJsonAsync("/api/v1/service-requests", new
        {
            serviceId = Guid.NewGuid(), beneficiaryId = Guid.NewGuid(),
            missionId = Guid.NewGuid(), applicantNotes = "Synthetic test"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private sealed class CitizenTestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.ContainsKey("X-Test-Role"))
                return Task.FromResult(AuthenticateResult.NoResult());
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
                new(ClaimTypes.Role, Request.Headers["X-Test-Role"].ToString())
            };
            claims.AddRange(Request.Headers["X-Test-Mission-Id"].Select(id => new Claim("mission_id", id)));
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "CitizenTest"));
            return Task.FromResult(AuthenticateResult.Success(
                new AuthenticationTicket(principal, "CitizenTest")));
        }
    }
}
