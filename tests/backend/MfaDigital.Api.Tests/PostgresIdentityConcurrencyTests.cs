using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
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

public sealed class PostgresIdentityConcurrencyTests
{
    private const string SigningKey = "SSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSS";
    private const string BootstrapKey = "BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB";
    private const string Password = "Aa1!" + "xxxxxxxxxxxx";

    private static string ConnectionString =>
        Environment.GetEnvironmentVariable("MFA_TEST_POSTGRES_CONNECTION")
        ?? throw new InvalidOperationException("MFA_TEST_POSTGRES_CONNECTION must be set; PostgreSQL concurrency tests must not be skipped.");

    private static async Task ResetDatabaseAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(ConnectionString)
            .Options;
        await using var db = new AppDbContext(options);
        await db.Database.EnsureDeletedAsync();
        await db.Database.EnsureCreatedAsync();
    }

    private static WebApplicationFactory<Program> CreateFactory() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] = ConnectionString,
                    ["Authentication:SigningKey"] = SigningKey,
                    ["Bootstrap:Key"] = BootstrapKey
                }));
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.RemoveAll<AppDbContext>();
                services.AddDbContext<AppDbContext>(options => options.UseNpgsql(ConnectionString));
            });
        });

    [Fact]
    public async Task Concurrent_refresh_rotation_allows_one_winner_and_replay_revokes_family()
    {
        await ResetDatabaseAsync();
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var bootstrap = await client.PostAsJsonAsync("/api/v1/identity/bootstrap", new
        {
            bootstrapKey = BootstrapKey, email = "pg-refresh-admin@example.test", password = Password
        });
        Assert.Equal(HttpStatusCode.OK, bootstrap.StatusCode);
        var original = await bootstrap.Content.ReadFromJsonAsync<TokenDto>();
        Assert.NotNull(original);

        var attempts = await Task.WhenAll(
            client.PostAsJsonAsync("/api/v1/identity/refresh", new { refreshToken = original.RefreshToken }),
            client.PostAsJsonAsync("/api/v1/identity/refresh", new { refreshToken = original.RefreshToken }));

        Assert.Single(attempts, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Single(attempts, response => response.StatusCode == HttpStatusCode.Unauthorized);
        var winner = attempts.Single(response => response.StatusCode == HttpStatusCode.OK);
        var rotated = await winner.Content.ReadFromJsonAsync<TokenDto>();
        Assert.NotNull(rotated);

        var replayAfterRace = await client.PostAsJsonAsync("/api/v1/identity/refresh", new { refreshToken = rotated.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, replayAfterRace.StatusCode);
    }

    [Fact]
    public async Task Concurrent_mfa_challenge_consumption_allows_exactly_one_login()
    {
        await ResetDatabaseAsync();
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var bootstrap = await client.PostAsJsonAsync("/api/v1/identity/bootstrap", new
        {
            bootstrapKey = BootstrapKey, email = "pg-mfa-admin@example.test", password = Password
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

        client.DefaultRequestHeaders.Authorization = null;
        var login = await client.PostAsJsonAsync("/api/v1/identity/login", new
        {
            email = "pg-mfa-admin@example.test", password = Password
        });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var challenge = await login.Content.ReadFromJsonAsync<MfaChallengeDto>();
        Assert.NotNull(challenge);
        Assert.True(challenge.TwoFactorRequired);

        var code = Totp(setupData.SharedKey);
        var attempts = await Task.WhenAll(
            client.PostAsJsonAsync("/api/v1/identity/login/2fa", new { challengeToken = challenge.ChallengeToken, code }),
            client.PostAsJsonAsync("/api/v1/identity/login/2fa", new { challengeToken = challenge.ChallengeToken, code }));

        Assert.Single(attempts, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Single(attempts, response => response.StatusCode == HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Concurrent_admin_demotions_never_remove_the_last_active_administrator()
    {
        await ResetDatabaseAsync();
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var bootstrap = await client.PostAsJsonAsync("/api/v1/identity/bootstrap", new
        {
            bootstrapKey = BootstrapKey, email = "pg-admin-one@example.test", password = Password
        });
        var adminTokens = await bootstrap.Content.ReadFromJsonAsync<TokenDto>();
        Assert.NotNull(adminTokens);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminTokens.AccessToken);

        var me = await client.GetFromJsonAsync<UserDto>("/api/v1/identity/me");
        Assert.NotNull(me);
        var createSecondAdmin = await client.PostAsJsonAsync("/api/v1/identity/users", new
        {
            email = "pg-admin-two@example.test", password = Password, role = "Administrator",
            organizationUnitId = (Guid?)null, missionIds = Array.Empty<Guid>(),
            reason = "Create second synthetic administrator"
        });
        Assert.Equal(HttpStatusCode.Created, createSecondAdmin.StatusCode);
        var secondAdmin = await createSecondAdmin.Content.ReadFromJsonAsync<UserDto>();
        Assert.NotNull(secondAdmin);

        var firstDemotion = client.PutAsJsonAsync($"/api/v1/identity/users/{me.Id}/access", new
        {
            isEnabled = true, role = "MissionOfficer", organizationUnitId = (Guid?)null,
            missionIds = Array.Empty<Guid>(), reason = "Concurrent administrator demotion A"
        });
        var secondDemotion = client.PutAsJsonAsync($"/api/v1/identity/users/{secondAdmin.Id}/access", new
        {
            isEnabled = true, role = "MissionOfficer", organizationUnitId = (Guid?)null,
            missionIds = Array.Empty<Guid>(), reason = "Concurrent administrator demotion B"
        });
        var attempts = await Task.WhenAll(firstDemotion, secondDemotion);

        Assert.Single(attempts, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Single(attempts, response => response.StatusCode == HttpStatusCode.Conflict);

        var page = await client.GetFromJsonAsync<UserPageDto>("/api/v1/identity/users?page=1&pageSize=100");
        Assert.NotNull(page);
        Assert.Equal(1, page.Items.Count(user => user.IsEnabled && user.Roles.Contains("Administrator")));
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

    private sealed record TokenDto(string AccessToken, DateTime AccessTokenExpiresAtUtc, string RefreshToken, DateTime RefreshTokenExpiresAtUtc);
    private sealed record UserDto(Guid Id, string Email, bool IsEnabled, string[] Roles, Guid? OrganizationUnitId, Guid[] MissionIds);
    private sealed record UserPageDto(UserDto[] Items, int Page, int PageSize, int TotalCount);
    private sealed record MfaSetupDto(string SharedKey, string AuthenticatorUri);
    private sealed record MfaChallengeDto(bool TwoFactorRequired, string ChallengeToken, DateTime ExpiresAtUtc);
}
