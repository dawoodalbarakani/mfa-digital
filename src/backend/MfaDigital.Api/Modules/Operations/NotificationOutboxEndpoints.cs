using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MfaDigital.Api.Infrastructure.Persistence;
using MfaDigital.Api.Modules.Operations.Domain;

namespace MfaDigital.Api.Modules.Operations;

public static class NotificationOutboxEndpoints
{
    private static readonly string[] AllowedEvents =
        ["ServiceRequestCreated", "ConsularCaseAssigned", "ConsularCaseStatusChanged", "SlaAtRisk", "SlaOverdue"];

    public static IEndpointRouteBuilder MapNotificationOutboxEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/operations/notifications/outbox")
            .WithTags("Notification outbox").RequireAuthorization();
        group.MapPost("", EnqueueAsync)
            .RequireAuthorization(policy => policy.RequireRole("Administrator", "OrganizationManager"));
        group.MapGet("", ListAsync);
        group.MapPost("/{id:guid}/dispatch", DispatchAsync)
            .RequireAuthorization(policy => policy.RequireRole("Administrator", "OrganizationManager"));
        return app;
    }

    private static async Task<IResult> EnqueueAsync(EnqueueNotificationRequest request, AppDbContext db,
        ClaimsPrincipal user, HttpContext http, CancellationToken ct)
    {
        if (!Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var actor))
            return Results.Unauthorized();
        if (request.MissionId == Guid.Empty ||
            string.IsNullOrWhiteSpace(request.IdempotencyKey) || request.IdempotencyKey.Trim().Length is < 8 or > 128 ||
            !AllowedEvents.Contains(request.EventType, StringComparer.Ordinal) ||
            request.Channel is not ("Email" or "Sms" or "Push") ||
            string.IsNullOrWhiteSpace(request.PayloadJson) || request.PayloadJson.Length > 4096 ||
            !IsJson(request.PayloadJson))
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["notification"] = ["A valid mission, supported event and channel, 8-128 character idempotency key, and JSON payload up to 4096 characters are required."]
            });
        if (!await db.Missions.AnyAsync(x => x.Id == request.MissionId, ct))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["missionId"] = ["Mission does not exist."] });

        var key = request.IdempotencyKey.Trim();
        var existing = await db.NotificationOutboxMessages.FirstOrDefaultAsync(x => x.IdempotencyKey == key, ct);
        if (existing is not null)
            return existing.PayloadJson == request.PayloadJson && existing.MissionId == request.MissionId &&
                   existing.EventType == request.EventType && existing.Channel == request.Channel
                ? Results.Ok(ToResponse(existing))
                : Results.Conflict(new { error = "The idempotency key is already associated with a different notification." });

        var message = new NotificationOutboxMessage
        {
            MissionId = request.MissionId,
            EventType = request.EventType,
            Channel = request.Channel,
            IdempotencyKey = key,
            PayloadJson = request.PayloadJson,
            Status = NotificationOutboxStatus.Pending,
            MaxAttempts = 5,
            CreatedByUserId = actor,
            CreatedAtUtc = DateTime.UtcNow
        };
        db.NotificationOutboxMessages.Add(message);
        db.AuditEvents.Add(new AuditEvent
        {
            ActorUserId = actor,
            Action = "NotificationEnqueued",
            EntityType = "NotificationOutboxMessage",
            EntityId = message.Id,
            MissionId = message.MissionId,
            Reason = $"Synthetic {message.EventType} notification queued on {message.Channel}; payload omitted.",
            CorrelationId = http.TraceIdentifier
        });
        await db.SaveChangesAsync(ct);
        return Results.Created($"/api/v1/operations/notifications/outbox/{message.Id}", ToResponse(message));
    }

    private static async Task<IResult> ListAsync(AppDbContext db, ClaimsPrincipal user,
        int page = 1, int pageSize = 50, CancellationToken ct = default)
    {
        if (page < 1 || pageSize is < 1 or > 100)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["pagination"] = ["Page must be positive and pageSize must be between 1 and 100."] });

        var query = db.NotificationOutboxMessages.AsNoTracking();
        if (!CanAccessAllMissions(user))
        {
            var missionIds = user.FindAll("mission_id")
                .Select(x => Guid.TryParse(x.Value, out var id) ? id : Guid.Empty)
                .Where(x => x != Guid.Empty).Distinct().ToArray();
            query = query.Where(x => missionIds.Contains(x.MissionId));
        }
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new OutboxMessageResponse(x.Id, x.MissionId, x.EventType, x.Channel,
                x.Status.ToString(), x.AttemptCount, x.CreatedAtUtc, x.NextAttemptAtUtc, x.LastError))
            .ToListAsync(ct);
        return Results.Ok(new { items, page, pageSize, total });
    }

    private static async Task<IResult> DispatchAsync(Guid id, AppDbContext db,
        NotificationOutboxDispatcher dispatcher, ClaimsPrincipal user, HttpContext http, CancellationToken ct)
    {
        var message = await dispatcher.DispatchAsync(id, DateTime.UtcNow, ct);
        if (message is null) return Results.NotFound();
        db.AuditEvents.Add(new AuditEvent
        {
            ActorUserId = Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!),
            Action = message.Status == NotificationOutboxStatus.DeadLetter ? "NotificationDeadLettered" : "NotificationDispatchAttempted",
            EntityType = "NotificationOutboxMessage",
            EntityId = message.Id,
            MissionId = message.MissionId,
            Reason = $"Fake provider dispatch resulted in {message.Status}; payload omitted.",
            CorrelationId = http.TraceIdentifier
        });
        await db.SaveChangesAsync(ct);
        return Results.Ok(ToResponse(message));
    }

    private static bool CanAccessAllMissions(ClaimsPrincipal user) =>
        user.IsInRole("Administrator") || user.IsInRole("OrganizationManager");

    private static bool IsJson(string value)
    {
        try { using var _ = JsonDocument.Parse(value); return true; }
        catch (JsonException) { return false; }
    }

    private static OutboxMessageResponse ToResponse(NotificationOutboxMessage message) =>
        new(message.Id, message.MissionId, message.EventType, message.Channel, message.Status.ToString(),
            message.AttemptCount, message.CreatedAtUtc, message.NextAttemptAtUtc, message.LastError);

    private sealed record EnqueueNotificationRequest(Guid MissionId, string EventType, string Channel,
        string IdempotencyKey, string PayloadJson);
    private sealed record OutboxMessageResponse(Guid Id, Guid MissionId, string EventType, string Channel,
        string Status, int AttemptCount, DateTime CreatedAtUtc, DateTime? NextAttemptAtUtc, string? LastError);
}
