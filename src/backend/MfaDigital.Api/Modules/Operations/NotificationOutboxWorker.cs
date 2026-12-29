using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using MfaDigital.Api.Infrastructure.Persistence;

namespace MfaDigital.Api.Modules.Operations;

/// <summary>Claims due messages with PostgreSQL row locks and SKIP LOCKED.</summary>
public sealed class NotificationOutboxWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<NotificationOutboxWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!configuration.GetValue<bool>("Notifications:WorkerEnabled"))
        {
            logger.LogInformation("Notification outbox worker is disabled by configuration.");
            return;
        }

        var seconds = Math.Clamp(configuration.GetValue("Notifications:PollIntervalSeconds", 5), 1, 60);
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(seconds));
        logger.LogInformation("Notification outbox worker started; fake provider is active.");

        do
        {
            try
            {
                for (var batch = 0; batch < 20 && !stoppingToken.IsCancellationRequested; batch++)
                {
                    var id = await ClaimNextAsync(stoppingToken);
                    if (id is null) break;
                    await using var scope = scopeFactory.CreateAsyncScope();
                    var dispatcher = scope.ServiceProvider.GetRequiredService<NotificationOutboxDispatcher>();
                    await dispatcher.DispatchClaimedAsync(id.Value, DateTime.UtcNow, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception exception)
            {
                logger.LogError(exception, "Notification worker iteration failed; retrying on the next poll.");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task<Guid?> ClaimNextAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var connection = db.Database.GetDbConnection();
        var openedHere = connection.State != ConnectionState.Open;
        if (openedHere) await connection.OpenAsync(cancellationToken);

        try
        {
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                WITH candidate AS (
                    SELECT "Id"
                    FROM operations_notification_outbox
                    WHERE (
                        ("Status" IN ('Pending', 'RetryScheduled')
                         AND ("NextAttemptAtUtc" IS NULL OR "NextAttemptAtUtc" <= @now))
                        OR ("Status" = 'Processing' AND "ProcessingStartedAtUtc" <= @stale_before)
                    )
                    ORDER BY "CreatedAtUtc", "Id"
                    FOR UPDATE SKIP LOCKED
                    LIMIT 1
                )
                UPDATE operations_notification_outbox AS message
                SET "Status" = 'Processing',
                    "ProcessingStartedAtUtc" = @now,
                    "Version" = @version
                FROM candidate
                WHERE message."Id" = candidate."Id"
                RETURNING message."Id";
                """;
            AddParameter(command, "@now", DateTime.UtcNow);
            AddParameter(command, "@stale_before", DateTime.UtcNow.AddMinutes(-5));
            AddParameter(command, "@version", Guid.NewGuid());
            var value = await command.ExecuteScalarAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return value is Guid id ? id : null;
        }
        finally
        {
            if (openedHere) await connection.CloseAsync();
        }
    }

    private static void AddParameter(DbCommand command, string name, object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }
}
