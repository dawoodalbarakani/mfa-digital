using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MfaDigital.Api.Infrastructure.Persistence;
using Xunit;

namespace MfaDigital.Api.Tests;

public sealed class OrganizationModuleTests
{
    private static WebApplicationFactory<Program> CreateFactory()
    {
        var databaseName = $"mfa-tests-{Guid.NewGuid()}";
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.RemoveAll<AppDbContext>();
                services.AddAuthentication(options => options.DefaultAuthenticateScheme = "Test")
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { });
                services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(databaseName));
            });
        });
    }
    [Fact]
    public async Task Organization_unit_can_be_created_and_retrieved()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var create = await client.PostAsJsonAsync("/api/v1/organization-units", new
        {
            code = "HQ",
            nameAr = "الإدارة المركزية",
            nameEn = "Headquarters",
            type = "Ministry",
            parentId = (Guid?)null
        });

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var created = await create.Content.ReadFromJsonAsync<CreatedOrganizationUnit>();
        Assert.NotNull(created);
        var read = await client.GetAsync($"/api/v1/organization-units/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
    }

    [Fact]
    public async Task Organization_unit_code_is_case_insensitively_unique()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var payload = new { code = "HQ", nameAr = "المركز", nameEn = "Headquarters", type = "Ministry", parentId = (Guid?)null };

        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/v1/organization-units", payload)).StatusCode);
        var duplicate = await client.PostAsJsonAsync("/api/v1/organization-units", new
        {
            code = "hq", nameAr = "مركز آخر", nameEn = "Other HQ", type = "Ministry", parentId = (Guid?)null
        });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Fact]
    public async Task Mission_requires_an_active_organization_unit_and_valid_country_code()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var missingUnit = await client.PostAsJsonAsync("/api/v1/missions", new
        {
            organizationUnitId = Guid.NewGuid(), code = "EMB-001",
            nameAr = "سفارة نموذجية", nameEn = "Sample Embassy",
            countryCode = "US", city = "Washington"
        });
        Assert.Equal(HttpStatusCode.BadRequest, missingUnit.StatusCode);

        var invalidCountry = await client.PostAsJsonAsync("/api/v1/missions", new
        {
            organizationUnitId = Guid.NewGuid(), code = "EMB-002",
            nameAr = "سفارة نموذجية", nameEn = "Sample Embassy",
            countryCode = "USA", city = "Washington"
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidCountry.StatusCode);
    }

    [Fact]
    public async Task Organization_unit_with_active_missions_cannot_be_archived()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var createUnit = await client.PostAsJsonAsync("/api/v1/organization-units", new
        {
            code = "HQ", nameAr = "المركز", nameEn = "Headquarters", type = "Ministry", parentId = (Guid?)null
        });
        var unit = await createUnit.Content.ReadFromJsonAsync<CreatedOrganizationUnit>();
        Assert.NotNull(unit);

        var createMission = await client.PostAsJsonAsync("/api/v1/missions", new
        {
            organizationUnitId = unit.Id, code = "MIS-001",
            nameAr = "بعثة تجريبية", nameEn = "Sample Mission",
            countryCode = "US", city = "Washington"
        });
        Assert.Equal(HttpStatusCode.Created, createMission.StatusCode);

        var archive = await client.DeleteAsync($"/api/v1/organization-units/{unit.Id}");
        Assert.Equal(HttpStatusCode.Conflict, archive.StatusCode);
    }

    [Fact]
    public async Task Updating_a_unit_to_be_its_own_descendant_is_rejected()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var rootResponse = await client.PostAsJsonAsync("/api/v1/organization-units", new
        {
            code = "ROOT", nameAr = "الجذر", nameEn = "Root", type = "Ministry", parentId = (Guid?)null
        });
        var root = await rootResponse.Content.ReadFromJsonAsync<CreatedOrganizationUnit>();
        Assert.NotNull(root);

        var childResponse = await client.PostAsJsonAsync("/api/v1/organization-units", new
        {
            code = "CHILD", nameAr = "فرع", nameEn = "Child", type = "Department", parentId = root.Id
        });
        var child = await childResponse.Content.ReadFromJsonAsync<CreatedOrganizationUnit>();
        Assert.NotNull(child);

        var update = await client.PutAsJsonAsync($"/api/v1/organization-units/{root.Id}", new
        {
            code = "ROOT", nameAr = "الجذر", nameEn = "Root", type = "Ministry", parentId = child.Id
        });

        Assert.Equal(HttpStatusCode.BadRequest, update.StatusCode);
    }

    [Fact]
    public async Task Mission_reader_can_only_list_and_read_assigned_missions()
    {
        using var factory = CreateFactory();
        using var administrator = factory.CreateClient();
        var unitResponse = await administrator.PostAsJsonAsync("/api/v1/organization-units", new
        {
            code = "HQ", nameAr = "المركز", nameEn = "Headquarters", type = "Ministry", parentId = (Guid?)null
        });
        Assert.Equal(HttpStatusCode.Created, unitResponse.StatusCode);
        var unit = await unitResponse.Content.ReadFromJsonAsync<CreatedOrganizationUnit>();
        Assert.NotNull(unit);
        var firstResponse = await administrator.PostAsJsonAsync("/api/v1/missions", new
        {
            organizationUnitId = unit.Id, code = "MIS-101", nameAr = "بعثة أولى", nameEn = "First Mission", countryCode = "US", city = "Washington"
        });
        var secondResponse = await administrator.PostAsJsonAsync("/api/v1/missions", new
        {
            organizationUnitId = unit.Id, code = "MIS-102", nameAr = "بعثة ثانية", nameEn = "Second Mission", countryCode = "FR", city = "Paris"
        });
        var first = await firstResponse.Content.ReadFromJsonAsync<CreatedMission>();
        var second = await secondResponse.Content.ReadFromJsonAsync<CreatedMission>();
        Assert.NotNull(first);
        Assert.NotNull(second);
        using var reader = factory.CreateClient();
        reader.DefaultRequestHeaders.Add("X-Test-Role", "ReadOnly");
        reader.DefaultRequestHeaders.Add("X-Test-Mission-Id", first.Id.ToString());
        var list = await reader.GetAsync("/api/v1/missions");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        using var document = System.Text.Json.JsonDocument.Parse(await list.Content.ReadAsStringAsync());
        Assert.Equal(1, document.RootElement.GetProperty("items").GetArrayLength());
        var allowed = await reader.GetAsync($"/api/v1/missions/{first.Id}");
        var denied = await reader.GetAsync($"/api/v1/missions/{second.Id}");
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
    }
    private sealed class TestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
                new(ClaimTypes.Role, Request.Headers["X-Test-Role"].FirstOrDefault() ?? "Administrator")
            };
            claims.AddRange(Request.Headers["X-Test-Mission-Id"].Select(id => new Claim("mission_id", id)));
            var identity = new ClaimsIdentity(claims, "Test");
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, "Test");
            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }

    private sealed record CreatedOrganizationUnit(Guid Id);
    private sealed record CreatedMission(Guid Id);
}