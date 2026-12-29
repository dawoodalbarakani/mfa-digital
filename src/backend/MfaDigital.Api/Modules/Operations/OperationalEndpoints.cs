using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using MfaDigital.Api.Infrastructure.Persistence;
using MfaDigital.Api.Modules.Operations.Domain;

namespace MfaDigital.Api.Modules.Operations;

public static class OperationalEndpoints
{
    public static IEndpointRouteBuilder MapOperationalEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/operations").WithTags("Operational administration").RequireAuthorization();
        group.MapGet("/dashboard", DashboardAsync);
        group.MapGet("/exports/consular-cases", ExportCasesAsync)
            .RequireAuthorization(policy => policy.RequireRole("Administrator", "OrganizationManager"));
        return app;
    }

    private static async Task<IResult> DashboardAsync(AppDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        var requests = db.ServiceRequests.AsNoTracking();
        var cases = db.ConsularCases.AsNoTracking();
        if (!CanAccessAllMissions(user))
        {
            var missionIds = user.FindAll("mission_id")
                .Select(claim => Guid.TryParse(claim.Value, out var id) ? id : Guid.Empty)
                .Where(id => id != Guid.Empty).Distinct().ToArray();
            requests = requests.Where(item => missionIds.Contains(item.MissionId));
            cases = cases.Where(item => missionIds.Contains(item.MissionId));
        }

        var requestGroups = await requests.GroupBy(item => item.Status)
            .Select(grouping => new { Status = grouping.Key, Count = grouping.Count() }).ToListAsync(ct);
        var caseGroups = await cases.GroupBy(item => item.Status)
            .Select(grouping => new { Status = grouping.Key, Count = grouping.Count() }).ToListAsync(ct);
        var requestCounts = requestGroups.Select(item => new StatusCount(item.Status.ToString(), item.Count)).ToArray();
        var caseCounts = caseGroups.Select(item => new StatusCount(item.Status.ToString(), item.Count)).ToArray();

        return Results.Ok(new OperationalDashboardResponse(
            new EntityStatusSummary(requestCounts.Sum(item => item.Count), requestCounts),
            new EntityStatusSummary(caseCounts.Sum(item => item.Count), caseCounts),
            DateTime.UtcNow));
    }

    private static async Task<IResult> ExportCasesAsync(AppDbContext db, ClaimsPrincipal user, HttpContext http, CancellationToken ct)
    {
        const int maximumRows = 500;
        var cases = await db.ConsularCases.AsNoTracking()
            .OrderByDescending(item => item.CreatedAtUtc)
            .Take(maximumRows + 1)
            .Select(item => new { item.CaseNumber, item.MissionId, item.CaseType, item.Status, item.CreatedAtUtc, item.UpdatedAtUtc })
            .ToListAsync(ct);
        if (cases.Count > maximumRows)
            return Results.Problem("Export exceeds the 500-row safety limit. Apply a narrower filter before retrying.", statusCode: 413);

        static string Csv(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";
        var output = new StringBuilder();
        output.AppendLine("case_number,mission_id,case_type,status,created_at_utc,updated_at_utc");
        foreach (var item in cases)
        {
            output.Append(Csv(item.CaseNumber)).Append(',')
                .Append(Csv(item.MissionId.ToString())).Append(',')
                .Append(Csv(item.CaseType)).Append(',')
                .Append(Csv(item.Status.ToString())).Append(',')
                .Append(Csv(item.CreatedAtUtc.ToString("O"))).Append(',')
                .Append(Csv(item.UpdatedAtUtc.ToString("O"))).AppendLine();
        }
        if (!Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var actor))
            return Results.Unauthorized();
        db.AuditEvents.Add(new AuditEvent
        {
            ActorUserId = actor,
            Action = "ConsularCasesExported",
            EntityType = "ConsularCase",
            Reason = $"CSV export generated with {cases.Count} rows (maximum 500).",
            CorrelationId = http.TraceIdentifier
        });
        await db.SaveChangesAsync(ct);
        return Results.File(Encoding.UTF8.GetBytes(output.ToString()), "text/csv; charset=utf-8", "consular-cases.csv");
    }

    private static bool CanAccessAllMissions(ClaimsPrincipal user) =>
        user.IsInRole("Administrator") || user.IsInRole("OrganizationManager");

    private sealed record StatusCount(string Status, int Count);
    private sealed record EntityStatusSummary(int Total, IReadOnlyList<StatusCount> ByStatus);
    private sealed record OperationalDashboardResponse(
        EntityStatusSummary ServiceRequests,
        EntityStatusSummary ConsularCases,
        DateTime GeneratedAtUtc);
}
