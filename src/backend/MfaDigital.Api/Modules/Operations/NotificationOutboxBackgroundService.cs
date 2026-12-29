using Microsoft.EntityFrameworkCore;
using MfaDigital.Api.Infrastructure.Persistence;
using MfaDigital.Api.Modules.Operations.Domain;

namespace MfaDigital.Api.Modules.Operations;

/// <summary>
/// Polls the durable PostgreSQL outbox. Dispatch claims use the entity concurrency token,
/// so competing workers cannot both transition the same pending row to Processing.
/// </summary>
public sealed class NotificationOutboxBackgroundService(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<NotificationOutboxBackgroundService> logger) : BackgroundService
{
    private readonly TimeSpan _pollInterval = TimeSpan.FromSeconds(
        Math.Clamp(configuration.GetValue("NotificationOutbox:PollIntervalSeconds", 5), 1, 60));
    private readonly int _batchSize = Math.Clamp(
        configuration.GetValue("NotificationOutbox:BatchSize", 10), 1, 50);
    private static readonly TimeSpan ProcessingLease = TimeSpan.FromMinutes(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var processed = await ProcessBatchAsync(stoppingToken);
                if (processed == 0)
                    await Task.Delay(_pollInterval, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Notification outbox polling failed; the worker will retry.");
                await Task.Delay(_pollInterval, stoppingToken);
            }
        }
    }

    private async Task<int> ProcessBatchAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var dispatcher = scope.ServiceProvider.GetRequiredService<NotificationOutboxDispatcher>();
        var now = DateTime.UtcNow;
        var staleBefore = now.Subtract(ProcessingLease);

        // Recover rows left in Processing by a terminated worker. The conditional UPDATE
        // is atomic in PostgreSQL and deliberately does not increment delivery attempts:
        // no provider attempt is recorded until the dispatcher completes one.
        await db.NotificationOutboxMessages
            .Where(x => x.Status == NotificationOutboxStatus.Processing &&
                        x.ProcessingAtUtc != null && x.ProcessingAtUtc < staleBefore)
            .ExecuteUpdateAsync(update => update
                .SetProperty(x => x.Status, x => x.AttemptCount >= x.MaxAttempts
                    ? NotificationOutboxStatus.DeadLetter : NotificationOutboxStatus.RetryScheduled)
                .SetProperty(x => x.ProcessingAtUtc, (DateTime?)null)
                .SetProperty(x => x.NextAttemptAtUtc, x => x.AttemptCount >= x.MaxAttempts
                    ? null : now)
                .SetProperty(x => x.LastError, "Recovered after an interrupted processing lease."), ct);

        var ids = await db.NotificationOutboxMessages.AsNoTracking()
            .Where(x => (x.Status == NotificationOutboxStatus.Pending ||
                         x.Status == NotificationOutboxStatus.RetryScheduled) &&
                        (x.NextAttemptAtUtc == null || x.NextAttemptAtUtc <= now))
            .OrderBy(x => x.CreatedAtUtc)
            .Select(x => x.Id)
            .Take(_batchSize)
            .ToListAsync(ct);

        foreach (var id in ids)
        {
            try
            {
                await dispatcher.DispatchAsync(id, DateTime.UtcNow, ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                // Another worker won the optimistic claim. This is an expected race.
                logger.LogDebug("Notification {NotificationId} was claimed by another worker.", id);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Notification {NotificationId} dispatch failed.", id);
            }
        }
        return ids.Count;
    }
}
