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
using MfaDigital.Api.Modules.Operations;
using MfaDigital.Api.Modules.Operations.Domain;
using Xunit;

namespace MfaDigital.Api.Tests;

public sealed class NotificationOutboxTests
{
    private static readonly Guid ActorId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

    [Fact]
    public async Task Enqueue_persists_pending_message_before_any_delivery_attempt()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory, "Administrator");
        var missionId = Guid.NewGuid();

        var response = await client.PostAsJsonAsync("/api/v1/operations/notifications/outbox", Request(missionId, "request-created-001"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<OutboxMessageDto>();
        Assert.NotNull(result);
        Assert.Equal("Pending", result.Status);
        Assert.Equal(0, result.AttemptCount);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(1, await db.NotificationOutboxMessages.CountAsync());
        Assert.Empty(await db.NotificationDeliveryAttempts.ToListAsync());
    }

    [Fact]
    public async Task Duplicate_idempotency_key_returns_existing_message_without_duplicate()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory, "Administrator");
        var request = Request(Guid.NewGuid(), "same-idempotency-key");

        var first = await client.PostAsJsonAsync("/api/v1/operations/notifications/outbox", request);
        var firstBody = await first.Content.ReadFromJsonAsync<OutboxMessageDto>();
        var second = await client.PostAsJsonAsync("/api/v1/operations/notifications/outbox", request);
        var secondBody = await second.Content.ReadFromJsonAsync<OutboxMessageDto>();

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(firstBody!.Id, secondBody!.Id);
        using var scope = factory.Services.CreateScope();
        Assert.Equal(1, await scope.ServiceProvider.GetRequiredService<AppDbContext>().NotificationOutboxMessages.CountAsync());
    }

    [Fact]
    public async Task Reusing_idempotency_key_with_different_content_is_rejected()
    {
        using var factory = CreateFactory();
        using var client = CreateClient(factory, "Administrator");
        var key = "conflicting-idempotency-key";
        await client.PostAsJsonAsync("/api/v1/operations/notifications/outbox", Request(Guid.NewGuid(), key, "{\"template\":\"one\"}"));

        var response = await client.PostAsJsonAsync("/api/v1/operations/notifications/outbox", Request(Guid.NewGuid(), key, "{\"template\":\"two\"}"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Fake_dispatch_marks_message_sent_and_records_delivery_attempt()
    {
        using var factory = CreateFactory();
        var missionId = Guid.NewGuid();
        var message = NewMessage(missionId, "dispatch-test-key");
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.NotificationOutboxMessages.Add(message);
            await db.SaveChangesAsync();
        }

        using var client = CreateClient(factory, "Administrator");
        var response = await client.PostAsync($"/api/v1/operations/notifications/outbox/{message.Id}/dispatch", null);
        var body = await response.Content.ReadFromJsonAsync<OutboxMessageDto>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal("Sent", body.Status);
        Assert.Equal(1, body.AttemptCount);
        using var verify = factory.Services.CreateScope();
        var dbVerify = verify.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal("Accepted", (await dbVerify.NotificationDeliveryAttempts.SingleAsync()).Outcome);
        Assert.Null((await dbVerify.NotificationOutboxMessages.SingleAsync()).ProcessingAtUtc);
    }

    [Fact]
    public async Task Dispatcher_sets_processing_lease_before_provider_call_and_clears_it_after_acceptance()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"lease-{Guid.NewGuid()}").Options;
        await using var db = new AppDbContext(options);
        var message = NewMessage(Guid.NewGuid(), "processing-lease-key");
        db.NotificationOutboxMessages.Add(message);
        await db.SaveChangesAsync();
        var provider = new LeaseObservingFakeProvider();
        var dispatcher = new NotificationOutboxDispatcher(db, provider);
        var startedAt = new DateTime(2026, 12, 30, 0, 0, 0, DateTimeKind.Utc);

        var result = await dispatcher.DispatchAsync(message.Id, startedAt, CancellationToken.None);

        Assert.Equal(startedAt, provider.ObservedProcessingAtUtc);
        Assert.Equal(NotificationOutboxStatus.Sent, result!.Status);
        Assert.Null(result.ProcessingAtUtc);
    }

    [Fact]
    public async Task Dispatcher_retries_with_backoff_and_moves_to_dead_letter_at_attempt_limit()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"retry-{Guid.NewGuid()}").Options;
        await using var db = new AppDbContext(options);
        var message = NewMessage(Guid.NewGuid(), "retry-dead-letter-key");
        message.MaxAttempts = 2;
        db.NotificationOutboxMessages.Add(message);
        await db.SaveChangesAsync();
        var dispatcher = new NotificationOutboxDispatcher(db, new AlwaysFailingFakeProvider());
        var start = DateTime.UtcNow;

        var first = await dispatcher.DispatchAsync(message.Id, start, CancellationToken.None);
        Assert.Equal(NotificationOutboxStatus.RetryScheduled, first!.Status);
        Assert.Equal(start.AddMinutes(1), first.NextAttemptAtUtc);

        var tooEarly = await dispatcher.DispatchAsync(message.Id, start.AddSeconds(30), CancellationToken.None);
        Assert.Equal(1, tooEarly!.AttemptCount);

        var second = await dispatcher.DispatchAsync(message.Id, start.AddMinutes(1), CancellationToken.None);
        Assert.Equal(NotificationOutboxStatus.DeadLetter, second!.Status);
        Assert.Equal(2, second.AttemptCount);
        Assert.Equal(2, await db.NotificationDeliveryAttempts.CountAsync());
    }

    [Fact]
    public async Task Mission_officer_can_only_list_messages_for_assigned_missions()
    {
        using var factory = CreateFactory();
        var allowedMission = Guid.NewGuid();
        var otherMission = Guid.NewGuid();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.NotificationOutboxMessages.AddRange(
                NewMessage(allowedMission, "allowed-key"),
                NewMessage(otherMission, "other-key"));
            await db.SaveChangesAsync();
        }

        using var client = CreateClient(factory, "MissionOfficer", allowedMission);
        var response = await client.GetFromJsonAsync<OutboxListDto>("/api/v1/operations/notifications/outbox");

        Assert.NotNull(response);
        Assert.Single(response.Items);
        Assert.Equal(allowedMission, response.Items[0].MissionId);
    }

    private static object Request(Guid missionId, string key, string payload = "{\"template\":\"service-update\"}") => new
    {
        missionId,
        eventType = "ServiceRequestCreated",
        channel = "Email",
        idempotencyKey = key,
        payloadJson = payload
    };

    private static NotificationOutboxMessage NewMessage(Guid missionId, string key) => new()
    {
        MissionId = missionId,
        EventType = "ServiceRequestCreated",
        Channel = "Email",
        IdempotencyKey = key,
        PayloadJson = "{\"template\":\"sample\"}",
        Status = NotificationOutboxStatus.Pending,
        MaxAttempts = 5,
        CreatedAtUtc = DateTime.UtcNow,
        CreatedByUserId = ActorId
    };

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory, string role, Guid? missionId = null)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Role", role);
        if (missionId.HasValue) client.DefaultRequestHeaders.Add("X-Test-Mission", missionId.Value.ToString());
        return client;
    }

    private static WebApplicationFactory<Program> CreateFactory()
    {
        var name = $"notification-outbox-{Guid.NewGuid()}";
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.RemoveAll<AppDbContext>();
                services.AddAuthentication(options => options.DefaultAuthenticateScheme = "NotificationOutboxTest")
                    .AddScheme<AuthenticationSchemeOptions, NotificationOutboxTestAuthHandler>("NotificationOutboxTest", _ => { });
                services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(name));
            });
        });
    }

    private sealed class AlwaysFailingFakeProvider : INotificationFakeProvider
    {
        public Task<FakeDeliveryResult> DeliverAsync(NotificationOutboxMessage message, CancellationToken cancellationToken) =>
            Task.FromResult(new FakeDeliveryResult(false, "Synthetic provider failure"));
    }

    private sealed class LeaseObservingFakeProvider : INotificationFakeProvider
    {
        public DateTime? ObservedProcessingAtUtc { get; private set; }

        public Task<FakeDeliveryResult> DeliverAsync(NotificationOutboxMessage message, CancellationToken cancellationToken)
        {
            ObservedProcessingAtUtc = message.ProcessingAtUtc;
            return Task.FromResult(new FakeDeliveryResult(true));
        }
    }

    private sealed record OutboxMessageDto(Guid Id, Guid MissionId, string EventType, string Channel,
        string Status, int AttemptCount, DateTime CreatedAtUtc);
    private sealed record OutboxListDto(IReadOnlyList<OutboxMessageDto> Items, int Page, int PageSize, int Total);

    private sealed class NotificationOutboxTestAuthHandler(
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
                new ClaimsPrincipal(new ClaimsIdentity(claims, "NotificationOutboxTest")), "NotificationOutboxTest")));
        }
    }
}
