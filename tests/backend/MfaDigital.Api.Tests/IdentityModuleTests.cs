using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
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
            bootstrapKey = BootstrapKey, email = "admin@example.test", password = TestPassword
        });
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        var second = await client.PostAsJsonAsync("/api/v1/identity/bootstrap", new
        {
            bootstrapKey = BootstrapKey, email = "second@example.test", password = TestPassword
        });
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Refresh_token_reuse_revokes_the_entire_session_family()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var bootstrap = await client.PostAsJsonAsync("/api/v1/identity/bootstrap", new
        {
            bootstrapKey = BootstrapKey, email = "admin@example.test", password = TestPassword
        });
        var initial = await bootstrap.Content.ReadFromJsonAsync<TokenDto>();
        Assert.NotNull(initial);

        var refresh = await client.PostAsJsonAsync("/api/v1/identity/refresh", new { refreshToken = initial.RefreshToken });
        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);
        var rotated = await refresh.Content.ReadFromJsonAsync<TokenDto>();
        Assert.NotNull(rotated);

        var replay = await client.PostAsJsonAsync("/api/v1/identity/refresh", new { refreshToken = initial.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);

        var revokedFamily = await client.PostAsJsonAsync("/api/v1/identity/refresh", new { refreshToken = rotated.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, revokedFamily.StatusCode);
    }

    [Fact]
    public async Task Session_can_be_listed_and_revoked_by_its_owner()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var bootstrap = await client.PostAsJsonAsync("/api/v1/identity/bootstrap", new
        {
            bootstrapKey = BootstrapKey, email = "admin@example.test", password = TestPassword
        });
        var tokens = await bootstrap.Content.ReadFromJsonAsync<TokenDto>();
        Assert.NotNull(tokens);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);

        var sessions = await client.GetFromJsonAsync<SessionDto[]>("/api/v1/identity/sessions");
        Assert.NotNull(sessions);
        var session = Assert.Single(sessions);
        Assert.True(session.IsActive);
        Assert.True(session.IsCurrent);

        var revoke = await client.DeleteAsync($"/api/v1/identity/sessions/{session.Id}");
        Assert.Equal(HttpStatusCode.NoContent, revoke.StatusCode);
        var refresh = await client.PostAsJsonAsync("/api/v1/identity/refresh", new { refreshToken = tokens.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);

        var access = await client.GetAsync("/api/v1/identity/me");
        Assert.Equal(HttpStatusCode.Unauthorized, access.StatusCode);
    }

    [Fact]
    public async Task Authenticator_mfa_is_required_to_complete_login_and_recovery_codes_are_issued()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var bootstrap = await client.PostAsJsonAsync("/api/v1/identity/bootstrap", new
        {
            bootstrapKey = BootstrapKey, email = "admin@example.test", password = TestPassword
        });
        var bootstrapTokens = await bootstrap.Content.ReadFromJsonAsync<TokenDto>();
        Assert.NotNull(bootstrapTokens);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bootstrapTokens.AccessToken);

        var setup = await client.PostAsJsonAsync("/api/v1/identity/mfa/setup", new { });
        Assert.Equal(HttpStatusCode.OK, setup.StatusCode);
        var setupData = await setup.Content.ReadFromJsonAsync<MfaSetupDto>();
        Assert.NotNull(setupData);

        var enable = await client.PostAsJsonAsync("/api/v1/identity/mfa/enable", new { code = Totp(setupData.SharedKey) });
        Assert.Equal(HttpStatusCode.OK, enable.StatusCode);
        var enabled = await enable.Content.ReadFromJsonAsync<RecoveryCodesDto>();
        Assert.NotNull(enabled);
        Assert.Equal(10, enabled.RecoveryCodes.Length);

        client.DefaultRequestHeaders.Authorization = null;
        var login = await client.PostAsJsonAsync("/api/v1/identity/login", new { email = "admin@example.test", password = TestPassword });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var challenge = await login.Content.ReadFromJsonAsync<MfaChallengeDto>();
        Assert.NotNull(challenge);
        Assert.True(challenge.TwoFactorRequired);
        Assert.False(string.IsNullOrWhiteSpace(challenge.ChallengeToken));

        var complete = await client.PostAsJsonAsync("/api/v1/identity/login/2fa", new
        {
            challengeToken = challenge.ChallengeToken, code = Totp(setupData.SharedKey)
        });
        Assert.Equal(HttpStatusCode.OK, complete.StatusCode);
        var tokens = await complete.Content.ReadFromJsonAsync<TokenDto>();
        Assert.NotNull(tokens);
        Assert.False(string.IsNullOrWhiteSpace(tokens.AccessToken));

        var replay = await client.PostAsJsonAsync("/api/v1/identity/login/2fa", new
        {
            challengeToken = challenge.ChallengeToken, code = Totp(setupData.SharedKey)
        });
        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);
    }

    [Fact]
    public async Task Invalid_bootstrap_key_is_rejected()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/v1/identity/bootstrap", new
        {
            bootstrapKey = new string('Z', 48), email = "admin@example.test", password = TestPassword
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
            bootstrapKey = BootstrapKey, email = "admin@example.test", password = TestPassword
        });
        var tokens = await bootstrap.Content.ReadFromJsonAsync<TokenDto>();
        Assert.NotNull(tokens);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);

        foreach (var email in new[] { "staff.one@example.test", "staff.two@example.test", "other@example.test" })
        {
            var created = await client.PostAsJsonAsync("/api/v1/identity/users", new
            {
                email, password = TestPassword, role = "MissionOfficer",
                organizationUnitId = (Guid?)null, missionIds = Array.Empty<Guid>(),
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
        var bootstrap = await client.PostAsJsonAsync("/api/v1/identity/bootstrap", new
        {
            bootstrapKey = BootstrapKey, email = "admin@example.test", password = TestPassword
        });
        var tokens = await bootstrap.Content.ReadFromJsonAsync<TokenDto>();
        Assert.NotNull(tokens);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);
        var me = await client.GetFromJsonAsync<UserDto>("/api/v1/identity/me");
        Assert.NotNull(me);
        var response = await client.PutAsJsonAsync($"/api/v1/identity/users/{me.Id}/access", new
        {
            isEnabled = false, role = "Administrator", organizationUnitId = (Guid?)null,
            missionIds = Array.Empty<Guid>(), reason = "Attempt to disable final admin"
        });
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Empty(await db.AuditEvents.ToListAsync());
    }

    private static string Totp(string base32Key)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var output = new List<byte>();
        var buffer = 0;
        var bitsLeft = 0;
        foreach (var character in base32Key.TrimEnd('=').ToUpperInvariant())
        {
            var value = alphabet.IndexOf(character);
            if (value < 0) throw new ArgumentException("Invalid Base32 key.", nameof(base32Key));
            buffer = (buffer << 5) | value;
            bitsLeft += 5;
            if (bitsLeft >= 8)
            {
                output.Add((byte)((buffer >> (bitsLeft - 8)) & 0xff));
                bitsLeft -= 8;
            }
        }

        var counter = (ulong)(DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30);
        var counterBytes = BitConverter.GetBytes(System.Net.IPAddress.HostToNetworkOrder((long)counter));
        using var hmac = new HMACSHA1(output.ToArray());
        var hash = hmac.ComputeHash(counterBytes);
        var offset = hash[^1] & 0x0f;
        var binary = ((hash[offset] & 0x7f) << 24) |
                     ((hash[offset + 1] & 0xff) << 16) |
                     ((hash[offset + 2] & 0xff) << 8) |
                     (hash[offset + 3] & 0xff);
        return (binary % 1_000_000).ToString("D6");
    }

    private sealed record UserPageDto(UserDto[] Items, int Page, int PageSize, int TotalCount);
    private sealed record UserDto(Guid Id, string Email, bool IsEnabled, string[] Roles, Guid? OrganizationUnitId, Guid[] MissionIds);
    private sealed record TokenDto(string AccessToken, DateTime AccessTokenExpiresAtUtc, string RefreshToken, DateTime RefreshTokenExpiresAtUtc);
    private sealed record SessionDto(Guid Id, DateTime CreatedAtUtc, DateTime LastActivityAtUtc, bool IsActive, bool IsCurrent);
    private sealed record MfaSetupDto(string SharedKey, string AuthenticatorUri);
    private sealed record RecoveryCodesDto(bool Enabled, string[] RecoveryCodes);
    private sealed record MfaChallengeDto(bool TwoFactorRequired, string ChallengeToken, DateTime ExpiresAtUtc);
}
