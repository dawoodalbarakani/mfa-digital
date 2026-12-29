using Microsoft.EntityFrameworkCore;
using MfaDigital.Api.Infrastructure.Persistence;
using MfaDigital.Api.Modules.Organizations.Contracts;
using MfaDigital.Api.Modules.Organizations.Domain;
using MfaDigital.Api.Modules.Missions.Domain;

namespace MfaDigital.Api.Modules.Organizations;

public static class OrganizationEndpoints
{
    public static IEndpointRouteBuilder MapOrganizationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/organization-units").WithTags("Organization units")
            .RequireAuthorization(policy => policy.RequireRole("Administrator", "OrganizationManager"));
        group.MapGet("/", ListAsync);
        group.MapGet("/{id:guid}", GetAsync);
        group.MapPost("/", CreateAsync);
        group.MapPut("/{id:guid}", UpdateAsync);
        group.MapDelete("/{id:guid}", ArchiveAsync);
        return app;
    }

    private static async Task<IResult> ListAsync(
        AppDbContext db, int page = 1, int pageSize = 20, string? search = null,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 100)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["pagination"] = ["Page must be positive and pageSize must be between 1 and 100."]
            });

        var query = db.OrganizationUnits.AsNoTracking().Where(x => x.Status == RecordStatus.Active);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.Code.Contains(term) || x.NameAr.Contains(term) || x.NameEn.Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderBy(x => x.Code).Skip((page - 1) * pageSize)
            .Take(pageSize).Select(x => new OrganizationUnitResponse(
                x.Id, x.ParentId, x.Code, x.NameAr, x.NameEn, x.Type.ToString(),
                x.Status.ToString(), x.CreatedAtUtc, x.UpdatedAtUtc))
            .ToListAsync(cancellationToken);
        return Results.Ok(new PagedResponse<OrganizationUnitResponse>(items, page, pageSize, total));
    }

    private static async Task<IResult> GetAsync(Guid id, AppDbContext db, CancellationToken cancellationToken)
    {
        var item = await db.OrganizationUnits.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && x.Status == RecordStatus.Active, cancellationToken);
        return item is null ? Results.NotFound() : Results.Ok(ToResponse(item));
    }

    private static async Task<IResult> CreateAsync(
        CreateOrganizationUnitRequest request, AppDbContext db, CancellationToken cancellationToken)
    {
        var errors = Validate(request.Code, request.NameAr, request.NameEn, request.Type);
        if (errors.Count > 0) return Results.ValidationProblem(errors);

        if (await db.OrganizationUnits.AnyAsync(x => x.Code == request.Code.Trim().ToUpperInvariant(), cancellationToken))
            return Results.Conflict(new { code = "duplicate_code", message = "Organization unit code already exists." });

        if (request.ParentId is Guid parentId &&
            !await db.OrganizationUnits.AnyAsync(x => x.Id == parentId && x.Status == RecordStatus.Active, cancellationToken))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["parentId"] = ["Parent organization unit was not found or is archived."] });

        var item = new OrganizationUnit
        {
            Code = request.Code.Trim().ToUpperInvariant(),
            NameAr = request.NameAr.Trim(),
            NameEn = request.NameEn.Trim(),
            Type = Enum.Parse<OrganizationUnitType>(request.Type, true),
            ParentId = request.ParentId
        };
        db.OrganizationUnits.Add(item);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/v1/organization-units/{item.Id}", ToResponse(item));
    }

    private static async Task<IResult> UpdateAsync(
        Guid id, UpdateOrganizationUnitRequest request, AppDbContext db, CancellationToken cancellationToken)
    {
        var errors = Validate(request.Code, request.NameAr, request.NameEn, request.Type);
        if (errors.Count > 0) return Results.ValidationProblem(errors);

        var item = await db.OrganizationUnits.FirstOrDefaultAsync(x => x.Id == id && x.Status == RecordStatus.Active, cancellationToken);
        if (item is null) return Results.NotFound();
        if (request.ParentId == id)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["parentId"] = ["An organization unit cannot be its own parent."] });

        if (request.ParentId is Guid parentId)
        {
            var parentExists = await db.OrganizationUnits.AnyAsync(x => x.Id == parentId && x.Status == RecordStatus.Active, cancellationToken);
            if (!parentExists)
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["parentId"] = ["Parent organization unit was not found or is archived."] });

            var descendantIds = await GetDescendantIdsAsync(db, id, cancellationToken);
            if (descendantIds.Contains(parentId))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["parentId"] = ["Moving this unit would create a hierarchy cycle."] });
        }

        var normalizedCode = request.Code.Trim().ToUpperInvariant();
        if (await db.OrganizationUnits.AnyAsync(x => x.Id != id && x.Code == normalizedCode, cancellationToken))
            return Results.Conflict(new { code = "duplicate_code", message = "Organization unit code already exists." });

        item.Code = normalizedCode;
        item.NameAr = request.NameAr.Trim();
        item.NameEn = request.NameEn.Trim();
        item.Type = Enum.Parse<OrganizationUnitType>(request.Type, true);
        item.ParentId = request.ParentId;
        item.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(ToResponse(item));
    }

    private static async Task<IResult> ArchiveAsync(Guid id, AppDbContext db, CancellationToken cancellationToken)
    {
        var item = await db.OrganizationUnits.FirstOrDefaultAsync(x => x.Id == id && x.Status == RecordStatus.Active, cancellationToken);
        if (item is null) return Results.NotFound();

        var hasChildren = await db.OrganizationUnits.AnyAsync(x => x.ParentId == id && x.Status == RecordStatus.Active, cancellationToken);
        var hasMissions = await db.Missions.AnyAsync(x => x.OrganizationUnitId == id && x.Status == RecordStatus.Active, cancellationToken);
        if (hasChildren || hasMissions)
            return Results.Conflict(new { code = "unit_in_use", message = "Archive active child units and missions before archiving this unit." });

        item.Status = RecordStatus.Archived;
        item.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }

    private static Dictionary<string, string[]> Validate(string code, string nameAr, string nameEn, string type)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(code) || code.Trim().Length > 32)
            errors["code"] = ["Code is required and must not exceed 32 characters."];
        if (string.IsNullOrWhiteSpace(nameAr) || nameAr.Trim().Length > 200)
            errors["nameAr"] = ["Arabic name is required and must not exceed 200 characters."];
        if (string.IsNullOrWhiteSpace(nameEn) || nameEn.Trim().Length > 200)
            errors["nameEn"] = ["English name is required and must not exceed 200 characters."];
        if (!Enum.TryParse<OrganizationUnitType>(type, true, out _))
            errors["type"] = ["Type must be Ministry, Department, Directorate, Embassy, Consulate, PermanentMission, or Other."];
        return errors;
    }

    private static async Task<HashSet<Guid>> GetDescendantIdsAsync(AppDbContext db, Guid rootId, CancellationToken cancellationToken)
    {
        var all = await db.OrganizationUnits.AsNoTracking().Select(x => new { x.Id, x.ParentId }).ToListAsync(cancellationToken);
        var descendants = new HashSet<Guid>();
        var frontier = new Queue<Guid>();
        frontier.Enqueue(rootId);
        while (frontier.Count > 0)
        {
            var parent = frontier.Dequeue();
            foreach (var child in all.Where(x => x.ParentId == parent))
                if (descendants.Add(child.Id)) frontier.Enqueue(child.Id);
        }
        return descendants;
    }

    private static OrganizationUnitResponse ToResponse(OrganizationUnit x) =>
        new(x.Id, x.ParentId, x.Code, x.NameAr, x.NameEn, x.Type.ToString(),
            x.Status.ToString(), x.CreatedAtUtc, x.UpdatedAtUtc);
}