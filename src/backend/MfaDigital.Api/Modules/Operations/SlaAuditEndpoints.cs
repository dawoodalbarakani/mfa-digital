using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using MfaDigital.Api.Infrastructure.Persistence;
using MfaDigital.Api.Modules.ConsularCases.Domain;
using MfaDigital.Api.Modules.Operations.Domain;

namespace MfaDigital.Api.Modules.Operations;

public static class SlaAuditEndpoints
{
    public static IEndpointRouteBuilder MapSlaAuditEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/operations").WithTags("Operational governance").RequireAuthorization();
        group.MapGet("/sla/policies", ListPoliciesAsync)
            .RequireAuthorization(policy => policy.RequireRole("Administrator", "OrganizationManager"));
        group.MapPost("/sla/policies", SavePolicyAsync)
            .RequireAuthorization(policy => policy.RequireRole("Administrator", "OrganizationManager"));
        group.MapGet("/sla/overview", SlaOverviewAsync);
        group.MapGet("/audit/events", ListAuditEventsAsync)
            .RequireAuthorization(policy => policy.RequireRole("Administrator", "OrganizationManager"));
        return app;
    }

    private static async Task<IResult> ListPoliciesAsync(AppDbContext db, CancellationToken ct)
    {
        var policies = await db.SlaPolicies.AsNoTracking()
            .OrderBy(x => x.MissionId).Select(x => new SlaPolicyResponse(
                x.Id, x.MissionId, x.TargetHours, x.WarningThresholdPercent, x.Enabled, x.UpdatedAtUtc))
            .ToListAsync(ct);
        return Results.Ok(policies);
    }

    private static async Task<IResult> SavePolicyAsync(SaveSlaPolicyRequest request, AppDbContext db,
        ClaimsPrincipal user, HttpContext http, CancellationToken ct)
    {
        if (!Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var actor))
            return Results.Unauthorized();
        if (request.TargetHours is < 1 or > 8760 ||
            request.WarningThresholdPercent is < 1 or > 99 ||
            string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 500 ||
            request.MissionId == Guid.Empty)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["policy"] = ["TargetHours must be 1-8760, warning threshold 1-99, and an audit reason (1-500 chars) is required."]
            });
        if (request.MissionId.HasValue &&
            !await db.Missions.AnyAsync(x => x.Id == request.MissionId.Value, ct))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["missionId"] = ["Mission does not exist."] });

        var scopeKey = request.MissionId is null ? "GLOBAL" : $"MISSION:{request.MissionId.Value:D}";
        var policy = await db.SlaPolicies.FirstOrDefaultAsync(x => x.ScopeKey == scopeKey, ct);
        var action = policy is null ? "SlaPolicyCreated" : "SlaPolicyUpdated";
        if (policy is null)
        {
            policy = new SlaPolicy { ScopeKey = scopeKey, MissionId = request.MissionId };
            db.SlaPolicies.Add(policy);
        }
        policy.TargetHours = request.TargetHours;
        policy.WarningThresholdPercent = request.WarningThresholdPercent;
        policy.Enabled = request.Enabled;
        policy.UpdatedByUserId = actor;
        policy.UpdatedAtUtc = DateTime.UtcNow;

        db.AuditEvents.Add(new AuditEvent
        {
            ActorUserId = actor, Action = action, EntityType = "SlaPolicy", EntityId = policy.Id,
            MissionId = request.MissionId, Reason = request.Reason.Trim(),
            CorrelationId = http.TraceIdentifier
        });
        await db.SaveChangesAsync(ct);
        return Results.Ok(new SlaPolicyResponse(policy.Id, policy.MissionId, policy.TargetHours,
            policy.WarningThresholdPercent, policy.Enabled, policy.UpdatedAtUtc));
    }

    private static async Task<IResult> SlaOverviewAsync(AppDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var query = db.ConsularCases.AsNoTracking().Where(x => x.Status != ConsularCaseStatus.Closed);
        if (!CanAccessAllMissions(user))
        {
            var missions = MissionIds(user);
            if (missions.Length == 0)
                return Results.Ok(new SlaOverviewResponse(0, 0, 0, 0, now, []));
            query = query.Where(x => missions.Contains(x.MissionId));
        }

        var policies = await db.SlaPolicies.AsNoTracking().Where(x => x.Enabled).ToListAsync(ct);
        var globalPolicy = policies.FirstOrDefault(x => x.MissionId == null);
        var missionPolicies = policies.Where(x => x.MissionId.HasValue)
            .ToDictionary(x => x.MissionId!.Value);
        var cases = await query.OrderBy(x => x.CreatedAtUtc)
            .Select(x => new { x.Id, x.CaseNumber, x.MissionId, x.Status, x.CreatedAtUtc })
            .ToListAsync(ct);

        var items = new List<SlaCaseItem>();
        var unconfigured = 0;
        foreach (var item in cases)
        {
            var policy = missionPolicies.GetValueOrDefault(item.MissionId) ?? globalPolicy;
            if (policy is null)
            {
                unconfigured++;
                continue;
            }
            var dueAt = item.CreatedAtUtc.AddHours(policy.TargetHours);
            var warningAt = item.CreatedAtUtc.AddHours(policy.TargetHours * policy.WarningThresholdPercent / 100d);
            var state = now >= dueAt ? "Overdue" : now >= warningAt ? "AtRisk" : "OnTrack";
            items.Add(new SlaCaseItem(item.Id, item.CaseNumber, item.MissionId, item.Status.ToString(),
                item.CreatedAtUtc, dueAt, state));
        }

        var ordered = items.OrderBy(x => x.DueAtUtc).Take(100).ToArray();
        return Results.Ok(new SlaOverviewResponse(items.Count(x => x.State == "Overdue"),
            items.Count(x => x.State == "AtRisk"), items.Count, unconfigured, now, ordered));
    }

    private static async Task<IResult> ListAuditEventsAsync(AppDbContext db, Guid? missionId = null,
        string? action = null, int page = 1, int pageSize = 50, CancellationToken ct = default)
    {
        if (page < 1 || pageSize is < 1 or > 100)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["pagination"] = ["Page must be positive and pageSize must be between 1 and 100."] });
        var query = db.AuditEvents.AsNoTracking().AsQueryable();
        if (missionId.HasValue) query = query.Where(x => x.MissionId == missionId.Value);
        if (!string.IsNullOrWhiteSpace(action)) query = query.Where(x => x.Action == action.Trim());
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.OccurredAtUtc).Skip((page - 1) * pageSize)
            .Take(pageSize).Select(x => new AuditEventResponse(x.Id, x.ActorUserId, x.Action,
                x.EntityType, x.EntityId, x.MissionId, x.Reason, x.CorrelationId, x.OccurredAtUtc))
            .ToListAsync(ct);
        return Results.Ok(new { items, page, pageSize, total });
    }

    private static bool CanAccessAllMissions(ClaimsPrincipal user) =>
        user.IsInRole("Administrator") || user.IsInRole("OrganizationManager");

    private static Guid[] MissionIds(ClaimsPrincipal user) =>
        user.FindAll("mission_id").Select(x => Guid.TryParse(x.Value, out var id) ? id : Guid.Empty)
            .Where(x => x != Guid.Empty).Distinct().ToArray();

    private sealed record SlaPolicyResponse(Guid Id, Guid? MissionId, int TargetHours,
        int WarningThresholdPercent, bool Enabled, DateTime UpdatedAtUtc);
    private sealed record SlaCaseItem(Guid CaseId, string CaseNumber, Guid MissionId, string Status,
        DateTime CreatedAtUtc, DateTime DueAtUtc, string State);
    private sealed record SlaOverviewResponse(int OverdueCount, int AtRiskCount, int TrackedCount,
        int UnconfiguredCount, DateTime GeneratedAtUtc, IReadOnlyList<SlaCaseItem> Items);
    private sealed record AuditEventResponse(Guid Id, Guid ActorUserId, string Action, string EntityType,
        Guid? EntityId, Guid? MissionId, string Reason, string? CorrelationId, DateTime OccurredAtUtc);
    private sealed record SaveSlaPolicyRequest(Guid? MissionId, int TargetHours,
        int WarningThresholdPercent, bool Enabled, string Reason);
}
