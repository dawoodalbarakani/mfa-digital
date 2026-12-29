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
using MfaDigital.Api.Modules.ConsularCases.Domain;
using Xunit;

namespace MfaDigital.Api.Tests;

public sealed class ConsularCaseManagementTests
{
    [Theory]
    [InlineData(ConsularCaseStatus.Open, ConsularCaseStatus.Assigned, true)]
    [InlineData(ConsularCaseStatus.Assigned, ConsularCaseStatus.InReview, true)]
    [InlineData(ConsularCaseStatus.InReview, ConsularCaseStatus.AwaitingDocuments, true)]
    [InlineData(ConsularCaseStatus.AwaitingDocuments, ConsularCaseStatus.InReview, true)]
    [InlineData(ConsularCaseStatus.InReview, ConsularCaseStatus.Approved, true)]
    [InlineData(ConsularCaseStatus.InReview, ConsularCaseStatus.Rejected, true)]
    [InlineData(ConsularCaseStatus.Approved, ConsularCaseStatus.Closed, true)]
    [InlineData(ConsularCaseStatus.Rejected, ConsularCaseStatus.Closed, true)]
    [InlineData(ConsularCaseStatus.Closed, ConsularCaseStatus.InReview, false)]
    [InlineData(ConsularCaseStatus.Open, ConsularCaseStatus.Approved, false)]
    [InlineData(ConsularCaseStatus.Rejected, ConsularCaseStatus.Approved, false)]
    public void Workflow_rules_reject_invalid_transitions(ConsularCaseStatus from, ConsularCaseStatus to, bool expected) =>
        Assert.Equal(expected, CaseWorkflowRules.IsAllowedTransition(from, to));

    [Fact]
    public async Task Consular_case_endpoints_require_authentication()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.GetAsync("/api/v1/consular-cases")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.PostAsJsonAsync("/api/v1/consular-cases", new
            {
                serviceRequestId = Guid.NewGuid(), caseType = "Passport"
            })).StatusCode);
    }

    [Fact]
    public async Task Case_creation_is_not_available_to_read_only_role()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", "ReadOnly");
        var response = await client.PostAsJsonAsync("/api/v1/consular-cases", new
        {
            serviceRequestId = Guid.NewGuid(), caseType = "Passport"
        });
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private static WebApplicationFactory<Program> CreateFactory()
    {
        var name = $"consular-cases-{Guid.NewGuid()}";
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.RemoveAll<AppDbContext>();
                services.AddAuthentication(options => options.DefaultAuthenticateScheme = "ConsularTest")
                    .AddScheme<AuthenticationSchemeOptions, ConsularTestAuthHandler>("ConsularTest", _ => { });
                services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(name));
            });
        });
    }

    private sealed class ConsularTestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.ContainsKey("X-Test-Role"))
                return Task.FromResult(AuthenticateResult.NoResult());
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
                new Claim(ClaimTypes.Role, Request.Headers["X-Test-Role"].ToString())
            };
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(
                new ClaimsPrincipal(new ClaimsIdentity(claims, "ConsularTest")), "ConsularTest")));
        }
    }
}
