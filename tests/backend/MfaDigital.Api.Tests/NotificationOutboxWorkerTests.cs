using Microsoft.EntityFrameworkCore;
using MfaDigital.Api.Infrastructure.Persistence;
using MfaDigital.Api.Modules.Operations;
using MfaDigital.Api.Modules.Operations.Domain;
using Xunit;

namespace MfaDigital.Api.Tests;

public sealed class NotificationOutboxWorkerTests
{
    [Fact]
    public async Task DispatchClaimed_processes_only_a_message_already_claimed_by_worker()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"claimed-{Guid.NewGuid()}").Options;
        await using var db = new AppDbContext(options);
        var message = new NotificationOutboxMessage
        {
            MissionId = Guid.NewGuid(),
            EventType = "ServiceRequestCreated",
            Channel = "Email",
            IdempotencyKey = "claimed-message-key",
            PayloadJson = "{\"template\":\"synthetic\"}",
            Status = NotificationOutboxStatus.Processing,
            ProcessingStartedAtUtc = DateTime.UtcNow,
            CreatedByUserId = Guid.NewGuid()
        };
        db.NotificationOutboxMessages.Add(message);
        await db.SaveChangesAsync();

        var dispatcher = new NotificationOutboxDispatcher(db, new FakeNotificationProvider());
        var result = await dispatcher.DispatchClaimedAsync(message.Id, DateTime.UtcNow, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(NotificationOutboxStatus.Sent, result.Status);
        Assert.Null(result.ProcessingStartedAtUtc);
        Assert.Single(await db.NotificationDeliveryAttempts.ToListAsync());
    }

    [Fact]
    public async Task DispatchClaimed_does_not_send_a_message_that_is_not_in_processing_state()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"unclaimed-{Guid.NewGuid()}").Options;
        await using var db = new AppDbContext(options);
        var message = new NotificationOutboxMessage
        {
            MissionId = Guid.NewGuid(),
            EventType = "ServiceRequestCreated",
            Channel = "Email",
            IdempotencyKey = "unclaimed-message-key",
            PayloadJson = "{}",
            Status = NotificationOutboxStatus.Pending,
            CreatedByUserId = Guid.NewGuid()
        };
        db.NotificationOutboxMessages.Add(message);
        await db.SaveChangesAsync();

        var dispatcher = new NotificationOutboxDispatcher(db, new FakeNotificationProvider());
        var result = await dispatcher.DispatchClaimedAsync(message.Id, DateTime.UtcNow, CancellationToken.None);

        Assert.Equal(NotificationOutboxStatus.Pending, result!.Status);
        Assert.Empty(await db.NotificationDeliveryAttempts.ToListAsync());
    }
}
