using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using MfaDigital.Api.Infrastructure.Persistence;
using MfaDigital.Api.Modules.CitizenServices.Contracts;
using MfaDigital.Api.Modules.CitizenServices.Domain;
using MfaDigital.Api.Modules.Organizations.Domain;

namespace MfaDigital.Api.Modules.CitizenServices;

public static class CitizenServiceEndpoints
{
    public static IEndpointRouteBuilder MapCitizenServiceEndpoints(this IEndpointRouteBuilder app)
    {
        var services = app.MapGroup("/api/v1/services").WithTags("Service catalogue");
        services.MapGet("/", ListServicesAsync).AllowAnonymous();
        services.MapPost("/", CreateServiceAsync)
            .RequireAuthorization(policy => policy.RequireRole("Administrator", "OrganizationManager"));

        var beneficiaries = app.MapGroup("/api/v1/beneficiaries").WithTags("Beneficiaries").RequireAuthorization();
        beneficiaries.MapPost("/", CreateBeneficiaryAsync)
            .RequireAuthorization(policy => policy.RequireRole("Administrator", "OrganizationManager", "MissionOfficer"));
        beneficiaries.MapGet("/{id:guid}", GetBeneficiaryAsync);

        var requests = app.MapGroup("/api/v1/service-requests").WithTags("Service requests").RequireAuthorization();
        requests.MapPost("/", CreateRequestAsync)
            .RequireAuthorization(policy => policy.RequireRole("Administrator", "OrganizationManager", "MissionOfficer"));
        requests.MapGet("/", ListRequestsAsync);
        requests.MapGet("/{id:guid}", GetRequestAsync);
        requests.MapPost("/{id:guid}/transitions", TransitionRequestAsync)
            .RequireAuthorization(policy => policy.RequireRole("Administrator", "OrganizationManager", "MissionOfficer"));
        return app;
    }

    private static async Task<IResult> ListServicesAsync(AppDbContext db, CancellationToken ct)
    {
        var items = await db.ServiceDefinitions.AsNoTracking().Where(x => x.IsActive)
            .OrderBy(x => x.Code).Select(x => ToServiceResponse(x)).ToListAsync(ct);
        return Results.Ok(items);
    }

    private static async Task<IResult> CreateServiceAsync(
        CreateServiceDefinitionRequest request, AppDbContext db, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();
        CheckText(errors, "code", request.Code, 32);
        CheckText(errors, "nameAr", request.NameAr, 200);
        CheckText(errors, "nameEn", request.NameEn, 200);
        CheckText(errors, "descriptionAr", request.DescriptionAr, 2000);
        CheckText(errors, "descriptionEn", request.DescriptionEn, 2000);
        if (errors.Count > 0) return Results.ValidationProblem(errors);
        var code = request.Code.Trim().ToUpperInvariant();
        if (await db.ServiceDefinitions.AnyAsync(x => x.Code == code, ct))
            return Results.Conflict(new { code = "duplicate_service_code", message = "Service code already exists." });
        var item = new ServiceDefinition
        {
            Code = code, NameAr = request.NameAr.Trim(), NameEn = request.NameEn.Trim(),
            DescriptionAr = request.DescriptionAr.Trim(), DescriptionEn = request.DescriptionEn.Trim()
        };
        db.ServiceDefinitions.Add(item);
        await db.SaveChangesAsync(ct);
        return Results.Created($"/api/v1/services/{item.Id}", ToServiceResponse(item));
    }

    private static async Task<IResult> CreateBeneficiaryAsync(
        CreateBeneficiaryRequest request, AppDbContext db, ClaimsPrincipal principal, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();
        CheckText(errors, "referenceCode", request.ReferenceCode, 48);
        CheckText(errors, "fullNameAr", request.FullNameAr, 200);
        CheckText(errors, "fullNameEn", request.FullNameEn, 200);
        if (request.MissionId == Guid.Empty ||
            !await db.Missions.AnyAsync(x => x.Id == request.MissionId && x.Status == RecordStatus.Active, ct))
            errors["missionId"] = ["An active mission is required."];
        if (request.ContactEmail is { Length: > 256 }) errors["contactEmail"] = ["Email must not exceed 256 characters."];
        if (request.ContactPhone is { Length: > 40 }) errors["contactPhone"] = ["Phone must not exceed 40 characters."];
        if (errors.Count > 0) return Results.ValidationProblem(errors);
        if (!CanAccessMission(principal, request.MissionId))
            return Results.Forbid();
        var reference = request.ReferenceCode.Trim().ToUpperInvariant();
        if (await db.BeneficiaryProfiles.AnyAsync(x => x.MissionId == request.MissionId && x.ReferenceCode == reference, ct))
            return Results.Conflict(new { code = "duplicate_beneficiary_reference", message = "Reference code already exists in this mission." });
        var item = new BeneficiaryProfile
        {
            MissionId = request.MissionId, ReferenceCode = reference,
            FullNameAr = request.FullNameAr.Trim(), FullNameEn = request.FullNameEn.Trim(),
            ContactEmail = request.ContactEmail?.Trim(), ContactPhone = request.ContactPhone?.Trim()
        };
        db.BeneficiaryProfiles.Add(item);
        await db.SaveChangesAsync(ct);
        return Results.Created($"/api/v1/beneficiaries/{item.Id}", ToBeneficiaryResponse(item));
    }

    private static async Task<IResult> GetBeneficiaryAsync(
        Guid id, AppDbContext db, ClaimsPrincipal principal, CancellationToken ct)
    {
        var item = await db.BeneficiaryProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (item is null || !CanAccessMission(principal, item.MissionId)) return Results.NotFound();
        return Results.Ok(ToBeneficiaryResponse(item));
    }

    private static async Task<IResult> CreateRequestAsync(
        CreateServiceRequest request, AppDbContext db, ClaimsPrincipal principal, CancellationToken ct)
    {
        if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId))
            return Results.Unauthorized();
        if (request.ServiceId == Guid.Empty || request.BeneficiaryId == Guid.Empty || request.MissionId == Guid.Empty)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["references"] = ["Service, beneficiary and mission are required."] });
        if (request.ApplicantNotes is { Length: > 2000 })
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["applicantNotes"] = ["Notes must not exceed 2000 characters."] });
        if (!CanAccessMission(principal, request.MissionId)) return Results.Forbid();
        var serviceExists = await db.ServiceDefinitions.AnyAsync(x => x.Id == request.ServiceId && x.IsActive, ct);
        if (!serviceExists) return Results.ValidationProblem(new Dictionary<string, string[]> { ["serviceId"] = ["Active service was not found."] });
        var beneficiary = await db.BeneficiaryProfiles.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.BeneficiaryId, ct);
        if (beneficiary is null || beneficiary.MissionId != request.MissionId)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["beneficiaryId"] = ["Beneficiary does not belong to the selected mission."] });
        if (!await db.Missions.AnyAsync(x => x.Id == request.MissionId && x.Status == RecordStatus.Active, ct))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["missionId"] = ["Active mission was not found."] });

        var item = new ServiceRequest
        {
            TrackingNumber = $"MFA-{DateTime.UtcNow:yyyy}-{Guid.NewGuid():N}"[..21].ToUpperInvariant(),
            ServiceDefinitionId = request.ServiceId, BeneficiaryId = request.BeneficiaryId,
            MissionId = request.MissionId, ApplicantNotes = request.ApplicantNotes?.Trim(),
            CreatedByUserId = actorId, Status = ServiceRequestStatus.Submitted
        };
        item.Events.Add(new ServiceRequestEvent
        {
            FromStatus = null, ToStatus = ServiceRequestStatus.Submitted,
            Note = "Request submitted.", ActorUserId = actorId
        });
        db.ServiceRequests.Add(item);
        await db.SaveChangesAsync(ct);
        return Results.Created($"/api/v1/service-requests/{item.Id}", await LoadRequestResponseAsync(db, item.Id, ct));
    }

    private static async Task<IResult> ListRequestsAsync(
        AppDbContext db, ClaimsPrincipal principal, int page = 1, int pageSize = 20,
        string? status = null, CancellationToken ct = default)
    {
        if (page < 1 || pageSize is < 1 or > 100)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["pagination"] = ["Page must be positive and pageSize must be between 1 and 100."] });
        var query = db.ServiceRequests.AsNoTracking().AsQueryable();
        if (!CanAccessAllMissions(principal))
        {
            var missionIds = MissionIds(principal);
            query = query.Where(x => missionIds.Contains(x.MissionId));
        }
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<ServiceRequestStatus>(status, true, out var parsed))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["status"] = ["Unknown request status."] });
            query = query.Where(x => x.Status == parsed);
        }
        var total = await query.CountAsync(ct);
        var rows = await query.OrderByDescending(x => x.CreatedAtUtc).Skip((page - 1) * pageSize)
            .Take(pageSize).Select(x => new ServiceRequestResponse(
                x.Id, x.TrackingNumber, x.ServiceDefinitionId, x.ServiceDefinition.Code,
                x.ServiceDefinition.NameAr, x.BeneficiaryId, x.Beneficiary.ReferenceCode,
                x.MissionId, x.Status.ToString(), x.ApplicantNotes, x.CreatedAtUtc, x.UpdatedAtUtc))
            .ToListAsync(ct);
        return Results.Ok(new { items = rows, page, pageSize, total });
    }

    private static async Task<IResult> GetRequestAsync(
        Guid id, AppDbContext db, ClaimsPrincipal principal, CancellationToken ct)
    {
        var item = await db.ServiceRequests.AsNoTracking().Where(x => x.Id == id &&
                (CanAccessAllMissions(principal) || MissionIds(principal).Contains(x.MissionId)))
            .Select(x => new ServiceRequestDetailsResponse(
                new ServiceRequestResponse(x.Id, x.TrackingNumber, x.ServiceDefinitionId,
                    x.ServiceDefinition.Code, x.ServiceDefinition.NameAr, x.BeneficiaryId,
                    x.Beneficiary.ReferenceCode, x.MissionId, x.Status.ToString(),
                    x.ApplicantNotes, x.CreatedAtUtc, x.UpdatedAtUtc),
                x.Events.OrderBy(e => e.CreatedAtUtc).Select(e => new ServiceRequestEventResponse(
                    e.Id, e.FromStatus == null ? null : e.FromStatus.ToString(),
                    e.ToStatus.ToString(), e.Note, e.ActorUserId, e.CreatedAtUtc)).ToArray()))
            .FirstOrDefaultAsync(ct);
        return item is null ? Results.NotFound() : Results.Ok(item);
    }

    private static async Task<IResult> TransitionRequestAsync(
        Guid id, TransitionServiceRequest request, AppDbContext db,
        ClaimsPrincipal principal, CancellationToken ct)
    {
        if (!Enum.TryParse<ServiceRequestStatus>(request.Status, true, out var next))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["status"] = ["Unknown request status."] });
        if (request.Note is { Length: > 2000 })
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["note"] = ["Note must not exceed 2000 characters."] });
        var item = await db.ServiceRequests.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (item is null || !CanAccessMission(principal, item.MissionId)) return Results.NotFound();
        if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId))
            return Results.Unauthorized();
        if (!IsAllowedTransition(item.Status, next))
            return Results.Conflict(new { code = "invalid_status_transition", from = item.Status.ToString(), to = next.ToString() });
        var previous = item.Status;
        item.Status = next;
        item.UpdatedAtUtc = DateTime.UtcNow;
        item.Events.Add(new ServiceRequestEvent
        {
            FromStatus = previous, ToStatus = next, Note = request.Note?.Trim(),
            ActorUserId = actorId
        });
        await db.SaveChangesAsync(ct);
        return Results.Ok(await LoadRequestResponseAsync(db, id, ct));
    }

    private static bool IsAllowedTransition(ServiceRequestStatus current, ServiceRequestStatus next) =>
        (current, next) switch
        {
            (ServiceRequestStatus.Submitted, ServiceRequestStatus.UnderReview or ServiceRequestStatus.Cancelled) => true,
            (ServiceRequestStatus.UnderReview, ServiceRequestStatus.AwaitingDocuments or ServiceRequestStatus.Approved or ServiceRequestStatus.Rejected or ServiceRequestStatus.Cancelled) => true,
            (ServiceRequestStatus.AwaitingDocuments, ServiceRequestStatus.UnderReview or ServiceRequestStatus.Cancelled) => true,
            (ServiceRequestStatus.Approved, ServiceRequestStatus.Completed) => true,
            _ => false
        };

    private static bool CanAccessAllMissions(ClaimsPrincipal user) =>
        user.IsInRole("Administrator") || user.IsInRole("OrganizationManager");

    private static bool CanAccessMission(ClaimsPrincipal user, Guid missionId) =>
        CanAccessAllMissions(user) || MissionIds(user).Contains(missionId);

    private static Guid[] MissionIds(ClaimsPrincipal user) =>
        user.FindAll("mission_id").Select(x => Guid.TryParse(x.Value, out var id) ? id : Guid.Empty)
            .Where(x => x != Guid.Empty).ToArray();

    private static void CheckText(IDictionary<string, string[]> errors, string field, string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > max)
            errors[field] = [$"{field} is required and must not exceed {max} characters."];
    }

    private static ServiceDefinitionResponse ToServiceResponse(ServiceDefinition x) =>
        new(x.Id, x.Code, x.NameAr, x.NameEn, x.DescriptionAr, x.DescriptionEn,
            x.IsActive, x.CreatedAtUtc, x.UpdatedAtUtc);

    private static BeneficiaryResponse ToBeneficiaryResponse(BeneficiaryProfile x) =>
        new(x.Id, x.MissionId, x.ReferenceCode, x.FullNameAr, x.FullNameEn,
            x.ContactEmail, x.ContactPhone, x.CreatedAtUtc);

    private static Task<ServiceRequestResponse?> LoadRequestResponseAsync(AppDbContext db, Guid id, CancellationToken ct) =>
        db.ServiceRequests.AsNoTracking().Where(x => x.Id == id).Select(x => new ServiceRequestResponse(
            x.Id, x.TrackingNumber, x.ServiceDefinitionId, x.ServiceDefinition.Code,
            x.ServiceDefinition.NameAr, x.BeneficiaryId, x.Beneficiary.ReferenceCode,
            x.MissionId, x.Status.ToString(), x.ApplicantNotes, x.CreatedAtUtc, x.UpdatedAtUtc))
            .FirstOrDefaultAsync(ct);
}
