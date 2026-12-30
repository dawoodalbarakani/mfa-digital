using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MfaDigital.Api.Infrastructure.Persistence;
using Xunit;

namespace MfaDigital.Api.Tests;

public sealed class IdentityModuleTests
{
    private static readonly string SigningKey = new string('S', 48);
    private static readonly string BootstrapKey = new string('B', 48);
    private static readonly string TestPassword = "Aa1!" + new string('x', 12);

    private static WebApplicationFactory<Program> CreateFactory()
    {
        var databaseName = $"identity-tests-{Guid.NewGuid()}";
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Authentication:SigningKey"] = SigningKey,
                    ["Bootstrap:Key"] = BootstrapKey
                }));
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.RemoveAll<AppDbContext>();
                services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(databaseName));
            });
        });
    }

    [Fact]
    public async Task Bootstrap_creates_first_administrator_and_closes_afterward()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var first = await client.PostAsJsonAsync("/api/v1/identity/bootstrap", new
        {
            bootstrapKey = BootstrapKey,
            email = "admin@example.test",
            password = TestPassword
        });
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        var second = await client.PostAsJsonAsync("/api/v1/identity/bootstrap", new
        {
            bootstrapKey = BootstrapKey,
            email = "second@example.test",
            password = TestPassword
        });
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Login_issues_tokens_and_refresh_rotates_token()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var bootstrap = await client.PostAsJsonAsync("/api/v1/identity/bootstrap", new
        {
            bootstrapKey = BootstrapKey,
            email = "admin@example.test",
            password = TestPassword
        });
        Assert.Equal(HttpStatusCode.OK, bootstrap.StatusCode);

        var login = await client.PostAsJsonAsync("/api/v1/identity/login", new
        {
            email = "admin@example.test",
            password = TestPassword
        });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var loginTokens = await login.Content.ReadFromJsonAsync<TokenDto>();
        Assert.NotNull(loginTokens);
        Assert.False(string.IsNullOrWhiteSpace(loginTokens.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(loginTokens.RefreshToken));

        var refresh = await client.PostAsJsonAsync("/api/v1/identity/refresh", new { refreshToken = loginTokens.RefreshToken });
        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);
        var rotated = await refresh.Content.ReadFromJsonAsync<TokenDto>();
        Assert.NotNull(rotated);
        Assert.NotEqual(loginTokens.RefreshToken, rotated.RefreshToken);

        var reuse = await client.PostAsJsonAsync("/api/v1/identity/refresh", new { refreshToken = loginTokens.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);
    }

    [Fact]
    public async Task Invalid_bootstrap_key_is_rejected()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/v1/identity/bootstrap", new
        {
            bootstrapKey = new string('Z', 48),
            email = "admin@example.test",
            password = TestPassword
        });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Mission_endpoints_reject_anonymous_requests()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var response = await client.GetAsync("/api/v1/missions");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task User_listing_filters_by_email_and_applies_server_pagination()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var bootstrap = await client.PostAsJsonAsync("/api/v1/identity/bootstrap", new
        {
            bootstrapKey = BootstrapKey,
            email = "admin@example.test",
            password = TestPassword
        });
        var tokens = await bootstrap.Content.ReadFromJsonAsync<TokenDto>();
        Assert.NotNull(tokens);
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", tokens.AccessToken);

        foreach (var email in new[] { "staff.one@example.test", "staff.two@example.test", "other@example.test" })
        {
            var created = await client.PostAsJsonAsync("/api/v1/identity/users", new
            {
                email,
                password = TestPassword,
                role = "MissionOfficer",
                organizationUnitId = (Guid?)null,
                missionIds = Array.Empty<Guid>(),
                reason = "Create synthetic staff account"
            });
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        }

        var response = await client.GetAsync("/api/v1/identity/users?search=STAFF&page=1&pageSize=1");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<UserPageDto>();
        Assert.NotNull(page);
        Assert.Equal(2, page.TotalCount);
        Assert.Single(page.Items);
        Assert.Equal(1, page.Page);
        Assert.Equal(1, page.PageSize);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(3, await db.AuditEvents.CountAsync(x => x.Action == "UserCreated"));
    }

    [Fact]
    public async Task Last_active_administrator_cannot_disable_themselves()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var bootstrap = await client.PostAsJsonAsync("/api/v1/identity/bootstrap", new { bootstrapKey = BootstrapKey, email = "admin@example.test", password = TestPassword });
        var tokens = await bootstrap.Content.ReadFromJsonAsync<TokenDto>();
        Assert.NotNull(tokens);
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", tokens.AccessToken);
        var me = await client.GetFromJsonAsync<UserDto>("/api/v1/identity/me");
        Assert.NotNull(me);
        var response = await client.PutAsJsonAsync($"/api/v1/identity/users/{me.Id}/access", new { isEnabled = false, role = "Administrator", organizationUnitId = (Guid?)null, missionIds = Array.Empty<Guid>(), reason = "Attempt to disable final admin" });
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Empty(await db.AuditEvents.ToListAsync());
    }

    private sealed record UserPageDto(UserDto[] Items, int Page, int PageSize, int TotalCount);
    private sealed record UserDto(Guid Id, string Email, bool IsEnabled, string[] Roles, Guid? OrganizationUnitId, Guid[] MissionIds);

    private sealed record TokenDto(string AccessToken, DateTime AccessTokenExpiresAtUtc, string RefreshToken, DateTime RefreshTokenExpiresAtUtc);
}
