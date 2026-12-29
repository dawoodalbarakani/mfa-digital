using Microsoft.EntityFrameworkCore;
using MfaDigital.Api.Infrastructure.Persistence;
using MfaDigital.Api.Modules.Operations.Domain;

namespace MfaDigital.Api.Modules.Operations;

public sealed record FakeDeliveryResult(bool Accepted, string? FailureReason = null);
public interface INotificationFakeProvider
{
    Task<FakeDeliveryResult> DeliverAsync(NotificationOutboxMessage message, CancellationToken cancellationToken);
}
public sealed class FakeNotificationProvider : INotificationFakeProvider
{
    public Task<FakeDeliveryResult> DeliverAsync(NotificationOutboxMessage message, CancellationToken cancellationToken) =>
        Task.FromResult(new FakeDeliveryResult(true));
}

public sealed class NotificationOutboxDispatcher(AppDbContext db, INotificationFakeProvider provider)
{
    public Task<NotificationOutboxMessage?> DispatchAsync(Guid id, DateTime nowUtc, CancellationToken ct) =>
        DispatchCoreAsync(id, nowUtc, false, ct);

    public Task<NotificationOutboxMessage?> DispatchClaimedAsync(Guid id, DateTime nowUtc, CancellationToken ct) =>
        DispatchCoreAsync(id, nowUtc, true, ct);

    private async Task<NotificationOutboxMessage?> DispatchCoreAsync(Guid id, DateTime nowUtc, bool claimed, CancellationToken ct)
    {
        var message = await db.NotificationOutboxMessages.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (message is null) return null;

        if (claimed)
        {
            if (message.Status != NotificationOutboxStatus.Processing) return message;
        }
        else
        {
            if (message.Status is not (NotificationOutboxStatus.Pending or NotificationOutboxStatus.RetryScheduled))
                return message;
            if (message.NextAttemptAtUtc.HasValue && message.NextAttemptAtUtc.Value > nowUtc)
                return message;
            message.Status = NotificationOutboxStatus.Processing;
            message.ProcessingStartedAtUtc = nowUtc;
            message.Version = Guid.NewGuid();
            try { await db.SaveChangesAsync(ct); }
            catch (DbUpdateConcurrencyException)
            {
                return await db.NotificationOutboxMessages.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
            }
        }

        var result = await provider.DeliverAsync(message, ct);
        message.AttemptCount++;
        db.NotificationDeliveryAttempts.Add(new NotificationDeliveryAttempt
        {
            NotificationOutboxMessageId = message.Id,
            AttemptNumber = message.AttemptCount,
            ProviderName = "fake",
            Outcome = result.Accepted ? "Accepted" : "Failed",
            FailureReason = result.Accepted ? null : SafeFailure(result.FailureReason),
            OccurredAtUtc = nowUtc
        });
        message.ProcessingStartedAtUtc = null;

        if (result.Accepted)
        {
            message.Status = NotificationOutboxStatus.Sent;
            message.SentAtUtc = nowUtc;
            message.NextAttemptAtUtc = null;
            message.LastError = null;
        }
        else
        {
            message.LastError = SafeFailure(result.FailureReason);
            if (message.AttemptCount >= message.MaxAttempts)
            {
                message.Status = NotificationOutboxStatus.DeadLetter;
                message.NextAttemptAtUtc = null;
            }
            else
            {
                message.Status = NotificationOutboxStatus.RetryScheduled;
                var delayMinutes = Math.Min(60, Math.Pow(2, message.AttemptCount - 1));
                message.NextAttemptAtUtc = nowUtc.AddMinutes(delayMinutes);
            }
        }
        message.Version = Guid.NewGuid();
        await db.SaveChangesAsync(ct);
        return message;
    }

    private static string SafeFailure(string? reason) =>
        string.IsNullOrWhiteSpace(reason) ? "Fake provider rejected delivery." :
        reason.Trim().Length > 500 ? reason.Trim()[..500] : reason.Trim();
}
