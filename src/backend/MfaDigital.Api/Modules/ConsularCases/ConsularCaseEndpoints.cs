using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using MfaDigital.Api.Infrastructure.Persistence;
using MfaDigital.Api.Modules.ConsularCases.Contracts;
using MfaDigital.Api.Modules.ConsularCases.Domain;
using MfaDigital.Api.Modules.CitizenServices.Domain;

namespace MfaDigital.Api.Modules.ConsularCases;

public static class ConsularCaseEndpoints
{
    public static IEndpointRouteBuilder MapConsularCaseEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/consular-cases").WithTags("Consular case management").RequireAuthorization();
        group.MapPost("/", CreateAsync).RequireAuthorization(p => p.RequireRole("Administrator", "OrganizationManager", "MissionOfficer"));
        group.MapGet("/", ListAsync);
        group.MapGet("/{id:guid}", GetAsync);
        group.MapPost("/{id:guid}/assignments", AssignAsync).RequireAuthorization(p => p.RequireRole("Administrator", "OrganizationManager"));
        group.MapPost("/{id:guid}/reviews", ReviewAsync).RequireAuthorization(p => p.RequireRole("Administrator", "OrganizationManager", "MissionOfficer"));
        group.MapPost("/{id:guid}/decisions", DecideAsync).RequireAuthorization(p => p.RequireRole("Administrator", "OrganizationManager"));
        group.MapPost("/{id:guid}/documents", AddDocumentMetadataAsync).RequireAuthorization(p => p.RequireRole("Administrator", "OrganizationManager", "MissionOfficer"));
        group.MapPost("/{id:guid}/documents/{documentId:guid}/review", ReviewDocumentAsync).RequireAuthorization(p => p.RequireRole("Administrator", "OrganizationManager", "MissionOfficer"));
        group.MapPost("/{id:guid}/close", CloseAsync).RequireAuthorization(p => p.RequireRole("Administrator", "OrganizationManager"));
        return app;
    }

    private static async Task<IResult> CreateAsync(CreateConsularCaseRequest request, AppDbContext db,
        ClaimsPrincipal user, CancellationToken ct)
    {
        if (!Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var actor)) return Results.Unauthorized();
        if (request.ServiceRequestId == Guid.Empty || string.IsNullOrWhiteSpace(request.CaseType) || request.CaseType.Trim().Length > 80)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["request"] = ["A service request and case type (1-80 chars) are required."] });
        var serviceRequest = await db.ServiceRequests.AsNoTracking().FirstOrDefaultAsync(x => x.Id == request.ServiceRequestId, ct);
        if (serviceRequest is null || !CanAccessMission(user, serviceRequest.MissionId)) return Results.NotFound();
        if (await db.ConsularCases.AnyAsync(x => x.ServiceRequestId == request.ServiceRequestId, ct))
            return Results.Conflict(new { code = "case_already_exists" });
        var item = new ConsularCase
        {
            CaseNumber = $"CC-{DateTime.UtcNow:yyyy}-{Guid.NewGuid():N}"[..19].ToUpperInvariant(),
            ServiceRequestId = serviceRequest.Id, MissionId = serviceRequest.MissionId,
            CaseType = request.CaseType.Trim()
        };
        item.Activities.Add(new CaseActivity { ActivityType = "CaseCreated", Description = "Consular case opened.", ActorUserId = actor });
        db.ConsularCases.Add(item);
        await db.SaveChangesAsync(ct);
        return Results.Created($"/api/v1/consular-cases/{item.Id}", await ProjectCaseAsync(db, item.Id, ct));
    }

    private static async Task<IResult> ListAsync(AppDbContext db, ClaimsPrincipal user,
        int page = 1, int pageSize = 20, string? status = null, string? search = null, CancellationToken ct = default)
    {
        if (page < 1 || pageSize is < 1 or > 100)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["pagination"] = ["Page must be positive and pageSize must be between 1 and 100."] });
        var query = db.ConsularCases.AsNoTracking().AsQueryable();
        if (!CanAccessAllMissions(user))
        {
            var missions = MissionIds(user);
            query = query.Where(x => missions.Contains(x.MissionId));
        }
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<ConsularCaseStatus>(status, true, out var parsed))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["status"] = ["Unknown case status."] });
            query = query.Where(x => x.Status == parsed);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.CaseNumber.Contains(term) || x.CaseType.Contains(term));
        }
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAtUtc).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new ConsularCaseResponse(x.Id, x.CaseNumber, x.ServiceRequestId, x.MissionId,
                x.CaseType, x.Status.ToString(),
                x.Assignments.Where(a => a.UnassignedAtUtc == null).Select(a => (Guid?)a.AssignedUserId).FirstOrDefault(),
                x.CreatedAtUtc, x.UpdatedAtUtc)).ToListAsync(ct);
        return Results.Ok(new { items, page, pageSize, total });
    }

    private static async Task<IResult> GetAsync(Guid id, AppDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!CanAccessAllMissions(user))
        {
            var missions = MissionIds(user);
            if (!await db.ConsularCases.AnyAsync(x => x.Id == id && missions.Contains(x.MissionId), ct))
                return Results.NotFound();
        }
        var result = await ProjectCaseAsync(db, id, ct);
        return result is null ? Results.NotFound() : Results.Ok(result);
    }

    private static async Task<IResult> AssignAsync(Guid id, AssignCaseRequest request, AppDbContext db,
        ClaimsPrincipal user, CancellationToken ct)
    {
        if (!Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var actor)) return Results.Unauthorized();
        var item = await db.ConsularCases.Include(x => x.Assignments).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (item is null) return Results.NotFound();
        if (!CaseWorkflowRules.CanAssign(item.Status))
            return Results.Conflict(new { code = "case_not_assignable" });
        if (!await db.Users.AnyAsync(x => x.Id == request.UserId && x.IsEnabled, ct) ||
            !await db.UserMissionAssignments.AnyAsync(x => x.UserId == request.UserId && x.MissionId == item.MissionId, ct))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["userId"] = ["Assignee must be an enabled user assigned to this mission."] });
        foreach (var previous in item.Assignments.Where(x => x.UnassignedAtUtc == null))
            previous.UnassignedAtUtc = DateTime.UtcNow;
        item.Assignments.Add(new CaseAssignment { AssignedUserId = request.UserId, AssignedByUserId = actor });
        if (CaseWorkflowRules.IsAllowedTransition(item.Status, ConsularCaseStatus.Assigned))
            item.Status = ConsularCaseStatus.Assigned;
        item.UpdatedAtUtc = DateTime.UtcNow;
        item.Activities.Add(new CaseActivity { ActivityType = "CaseAssigned", Description = $"Assigned to user {request.UserId}.", ActorUserId = actor });
        await db.SaveChangesAsync(ct);
        return Results.Ok(await ProjectCaseAsync(db, id, ct));
    }

    private static async Task<IResult> ReviewAsync(Guid id, AddCaseReviewRequest request, AppDbContext db,
        ClaimsPrincipal user, CancellationToken ct)
    {
        if (!Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var actor)) return Results.Unauthorized();
        if (!Enum.TryParse<CaseReviewOutcome>(request.Outcome, true, out var outcome) ||
            string.IsNullOrWhiteSpace(request.Notes) || request.Notes.Trim().Length > 4000)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["review"] = ["Valid outcome and notes (1-4000 chars) are required."] });
        var item = await db.ConsularCases.Include(x => x.Assignments).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (item is null || !CanAccessMission(user, item.MissionId)) return Results.NotFound();
        if (!CanAccessAllMissions(user) && !item.Assignments.Any(x => x.AssignedUserId == actor && x.UnassignedAtUtc == null))
            return Results.Forbid();
        if (item.Status is not (ConsularCaseStatus.Assigned or ConsularCaseStatus.InReview or ConsularCaseStatus.AwaitingDocuments))
            return Results.Conflict(new { code = "case_not_reviewable" });
        item.Status = outcome == CaseReviewOutcome.RequestDocuments ? ConsularCaseStatus.AwaitingDocuments : ConsularCaseStatus.InReview;
        item.UpdatedAtUtc = DateTime.UtcNow;
        item.Reviews.Add(new CaseReview { ReviewerUserId = actor, Outcome = outcome, Notes = request.Notes.Trim() });
        item.Activities.Add(new CaseActivity { ActivityType = "ReviewRecorded", Description = outcome.ToString(), ActorUserId = actor });
        await db.SaveChangesAsync(ct);
        return Results.Ok(await ProjectCaseAsync(db, id, ct));
    }

    private static async Task<IResult> DecideAsync(Guid id, CaseDecisionRequest request, AppDbContext db,
        ClaimsPrincipal user, CancellationToken ct)
    {
        if (!Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var actor)) return Results.Unauthorized();
        if (string.IsNullOrWhiteSpace(request.Notes) || request.Notes.Trim().Length > 4000 ||
            !Enum.TryParse<ConsularCaseStatus>(request.Decision, true, out var decision) ||
            decision is not (ConsularCaseStatus.Approved or ConsularCaseStatus.Rejected))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["decision"] = ["Decision must be Approved or Rejected with notes (1-4000 chars)."] });
        var item = await db.ConsularCases.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (item is null) return Results.NotFound();
        if (item.Status != ConsularCaseStatus.InReview)
            return Results.Conflict(new { code = "case_not_in_review" });

        var latestRecommendation = await db.CaseReviews.AsNoTracking()
            .Where(x => x.ConsularCaseId == id)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => (CaseReviewOutcome?)x.Outcome)
            .FirstOrDefaultAsync(ct);
        if (!CaseWorkflowRules.IsDecisionConsistent(latestRecommendation, decision))
            return Results.Conflict(new { code = "decision_must_match_latest_recommendation" });

        item.Status = decision;
        item.UpdatedAtUtc = DateTime.UtcNow;
        item.Activities.Add(new CaseActivity { ActivityType = "DecisionRecorded", Description = $"{decision}: {request.Notes.Trim()}", ActorUserId = actor });
        await db.SaveChangesAsync(ct);
        return Results.Ok(await ProjectCaseAsync(db, id, ct));
    }

    private static async Task<IResult> AddDocumentMetadataAsync(Guid id, AddCaseDocumentMetadataRequest request,
        AppDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var actor)) return Results.Unauthorized();
        var item = await db.ConsularCases.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (item is null || !CanAccessMission(user, item.MissionId)) return Results.NotFound();
        var allowedTypes = new[] { "application/pdf", "image/jpeg", "image/png" };
        if (string.IsNullOrWhiteSpace(request.DocumentTypeCode) || request.DocumentTypeCode.Length > 48 ||
            string.IsNullOrWhiteSpace(request.FileName) || request.FileName.Length > 255 ||
            !allowedTypes.Contains(request.ContentType, StringComparer.OrdinalIgnoreCase) ||
            request.SizeBytes is < 1 or > 20_000_000)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["document"] = ["Document type, file name, PDF/JPEG/PNG content type and size up to 20 MB are required. This endpoint records metadata only; no file is uploaded."] });
        var document = new CaseDocumentMetadata
        {
            ConsularCaseId = id, DocumentTypeCode = request.DocumentTypeCode.Trim().ToUpperInvariant(),
            FileName = Path.GetFileName(request.FileName), ContentType = request.ContentType,
            SizeBytes = request.SizeBytes, SubmittedByUserId = actor
        };
        db.CaseDocumentMetadata.Add(document);
        item.Activities.Add(new CaseActivity { ActivityType = "DocumentMetadataSubmitted", Description = document.DocumentTypeCode, ActorUserId = actor });
        await db.SaveChangesAsync(ct);
        return Results.Created($"/api/v1/consular-cases/{id}/documents/{document.Id}", document);
    }

    private static async Task<IResult> ReviewDocumentAsync(Guid id, Guid documentId, ReviewCaseDocumentRequest request,
        AppDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var actor)) return Results.Unauthorized();
        if (!Enum.TryParse<CaseDocumentStatus>(request.Status, true, out var status) ||
            status == CaseDocumentStatus.SubmittedMetadata || request.Note is { Length: > 2000 })
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["status"] = ["Document status must be Accepted or Rejected."] });
        var document = await db.CaseDocumentMetadata.Include(x => x.ConsularCase)
            .FirstOrDefaultAsync(x => x.Id == documentId && x.ConsularCaseId == id, ct);
        if (document is null || !CanAccessMission(user, document.ConsularCase.MissionId)) return Results.NotFound();
        if (document.Status != CaseDocumentStatus.SubmittedMetadata)
            return Results.Conflict(new { code = "document_already_reviewed" });
        document.Status = status;
        document.ReviewNote = request.Note?.Trim();
        document.ReviewedByUserId = actor;
        document.ReviewedAtUtc = DateTime.UtcNow;
        document.ConsularCase.Activities.Add(new CaseActivity { ActivityType = "DocumentReviewed", Description = $"{document.DocumentTypeCode}: {status}", ActorUserId = actor });
        await db.SaveChangesAsync(ct);
        return Results.Ok(new { document.Id, status = document.Status.ToString(), document.ReviewNote, document.ReviewedAtUtc });
    }

    private static async Task<IResult> CloseAsync(Guid id, AppDbContext db, ClaimsPrincipal user, CancellationToken ct)
    {
        if (!Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var actor)) return Results.Unauthorized();
        var item = await db.ConsularCases.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (item is null) return Results.NotFound();
        if (!CaseWorkflowRules.IsAllowedTransition(item.Status, ConsularCaseStatus.Closed))
            return Results.Conflict(new { code = "case_cannot_be_closed" });
        item.Status = ConsularCaseStatus.Closed;
        item.UpdatedAtUtc = DateTime.UtcNow;
        item.Activities.Add(new CaseActivity { ActivityType = "CaseClosed", Description = "Case closed.", ActorUserId = actor });
        await db.SaveChangesAsync(ct);
        return Results.Ok(await ProjectCaseAsync(db, id, ct));
    }

    private static bool CanAccessAllMissions(ClaimsPrincipal user) =>
        user.IsInRole("Administrator") || user.IsInRole("OrganizationManager");
    private static bool CanAccessMission(ClaimsPrincipal user, Guid missionId) =>
        CanAccessAllMissions(user) || MissionIds(user).Contains(missionId);
    private static Guid[] MissionIds(ClaimsPrincipal user) =>
        user.FindAll("mission_id").Select(x => Guid.TryParse(x.Value, out var id) ? id : Guid.Empty).Where(x => x != Guid.Empty).ToArray();

    private static async Task<ConsularCaseDetailsResponse?> ProjectCaseAsync(AppDbContext db, Guid id, CancellationToken ct)
    {
        var item = await db.ConsularCases.AsNoTracking().Where(x => x.Id == id)
            .Select(x => new ConsularCaseDetailsResponse(
                new ConsularCaseResponse(x.Id, x.CaseNumber, x.ServiceRequestId, x.MissionId, x.CaseType,
                    x.Status.ToString(), x.Assignments.Where(a => a.UnassignedAtUtc == null)
                        .Select(a => (Guid?)a.AssignedUserId).FirstOrDefault(), x.CreatedAtUtc, x.UpdatedAtUtc),
                x.Reviews.OrderBy(r => r.CreatedAtUtc).Select(r => new CaseReviewResponse(
                    r.Id, r.ReviewerUserId, r.Outcome.ToString(), r.Notes, r.CreatedAtUtc)).ToArray(),
                x.Documents.OrderBy(d => d.SubmittedAtUtc).Select(d => new CaseDocumentResponse(
                    d.Id, d.DocumentTypeCode, d.FileName, d.ContentType, d.SizeBytes,
                    d.Status.ToString(), d.ReviewNote, d.SubmittedByUserId, d.SubmittedAtUtc)).ToArray(),
                x.Activities.OrderBy(a => a.CreatedAtUtc).Select(a => new CaseActivityResponse(
                    a.Id, a.ActivityType, a.Description, a.ActorUserId, a.CreatedAtUtc)).ToArray()))
            .FirstOrDefaultAsync(ct);
        return item;
    }
}
