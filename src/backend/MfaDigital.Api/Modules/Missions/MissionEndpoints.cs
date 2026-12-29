using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using MfaDigital.Api.Infrastructure.Persistence;
using MfaDigital.Api.Modules.Missions.Contracts;
using MfaDigital.Api.Modules.Missions.Domain;
using MfaDigital.Api.Modules.Organizations.Contracts;
using MfaDigital.Api.Modules.Organizations.Domain;

namespace MfaDigital.Api.Modules.Missions;

public static class MissionEndpoints
{
    public static IEndpointRouteBuilder MapMissionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/missions").WithTags("Missions").RequireAuthorization();
        group.MapGet("/", ListAsync);
        group.MapGet("/{id:guid}", GetAsync);
        group.MapPost("/", CreateAsync).RequireAuthorization(policy => policy.RequireRole("Administrator", "OrganizationManager"));
        group.MapPut("/{id:guid}", UpdateAsync).RequireAuthorization(policy => policy.RequireRole("Administrator", "OrganizationManager"));
        group.MapDelete("/{id:guid}", ArchiveAsync).RequireAuthorization(policy => policy.RequireRole("Administrator", "OrganizationManager"));
        return app;
    }

    private static async Task<IResult> ListAsync(
        AppDbContext db, ClaimsPrincipal user, int page = 1, int pageSize = 20, string? countryCode = null,
        string? search = null, CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 100)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["pagination"] = ["Page must be positive and pageSize must be between 1 and 100."]
            });

        var query = db.Missions.AsNoTracking().Where(x => x.Status == RecordStatus.Active);
        if (!user.IsInRole("Administrator") && !user.IsInRole("OrganizationManager"))
        {
            var allowedMissionIds = user.FindAll("mission_id")
                .Select(claim => Guid.TryParse(claim.Value, out var id) ? id : Guid.Empty)
                .Where(id => id != Guid.Empty).ToArray();
            query = query.Where(x => allowedMissionIds.Contains(x.Id));
        }
        if (!string.IsNullOrWhiteSpace(countryCode))
        {
            var country = countryCode.Trim().ToUpperInvariant();
            query = query.Where(x => x.CountryCode == country);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.Code.Contains(term) || x.NameAr.Contains(term) || x.NameEn.Contains(term) || x.City.Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderBy(x => x.CountryCode).ThenBy(x => x.Code)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new MissionResponse(x.Id, x.OrganizationUnitId, x.OrganizationUnit.Code,
                x.Code, x.NameAr, x.NameEn, x.CountryCode, x.City, x.Status.ToString(),
                x.CreatedAtUtc, x.UpdatedAtUtc)).ToListAsync(cancellationToken);
        return Results.Ok(new PagedResponse<MissionResponse>(items, page, pageSize, total));
    }

    private static async Task<IResult> GetAsync(Guid id, AppDbContext db, ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var canReadAll = user.IsInRole("Administrator") || user.IsInRole("OrganizationManager");
        var assignedIds = user.FindAll("mission_id")
            .Select(claim => Guid.TryParse(claim.Value, out var missionId) ? missionId : Guid.Empty)
            .Where(missionId => missionId != Guid.Empty).ToArray();
        var item = await db.Missions.AsNoTracking().Where(x => x.Id == id && x.Status == RecordStatus.Active &&
                (canReadAll || assignedIds.Contains(x.Id)))
            .Select(x => new MissionResponse(x.Id, x.OrganizationUnitId, x.OrganizationUnit.Code,
                x.Code, x.NameAr, x.NameEn, x.CountryCode, x.City, x.Status.ToString(),
                x.CreatedAtUtc, x.UpdatedAtUtc)).FirstOrDefaultAsync(cancellationToken);
        return item is null ? Results.NotFound() : Results.Ok(item);
    }

    private static async Task<IResult> CreateAsync(
        CreateMissionRequest request, AppDbContext db, CancellationToken cancellationToken)
    {
        var errors = Validate(request.Code, request.NameAr, request.NameEn, request.CountryCode, request.City);
        if (errors.Count > 0) return Results.ValidationProblem(errors);
        if (!await db.OrganizationUnits.AnyAsync(x => x.Id == request.OrganizationUnitId && x.Status == RecordStatus.Active, cancellationToken))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["organizationUnitId"] = ["Active organization unit was not found."] });

        var code = request.Code.Trim().ToUpperInvariant();
        if (await db.Missions.AnyAsync(x => x.Code == code, cancellationToken))
            return Results.Conflict(new { code = "duplicate_code", message = "Mission code already exists." });

        var item = new Mission
        {
            OrganizationUnitId = request.OrganizationUnitId,
            Code = code,
            NameAr = request.NameAr.Trim(),
            NameEn = request.NameEn.Trim(),
            CountryCode = request.CountryCode.Trim().ToUpperInvariant(),
            City = request.City.Trim()
        };
        db.Missions.Add(item);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/v1/missions/{item.Id}", await ToResponseAsync(db, item.Id, cancellationToken));
    }

    private static async Task<IResult> UpdateAsync(
        Guid id, UpdateMissionRequest request, AppDbContext db, CancellationToken cancellationToken)
    {
        var errors = Validate(request.Code, request.NameAr, request.NameEn, request.CountryCode, request.City);
        if (errors.Count > 0) return Results.ValidationProblem(errors);
        var item = await db.Missions.FirstOrDefaultAsync(x => x.Id == id && x.Status == RecordStatus.Active, cancellationToken);
        if (item is null) return Results.NotFound();
        if (!await db.OrganizationUnits.AnyAsync(x => x.Id == request.OrganizationUnitId && x.Status == RecordStatus.Active, cancellationToken))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["organizationUnitId"] = ["Active organization unit was not found."] });

        var code = request.Code.Trim().ToUpperInvariant();
        if (await db.Missions.AnyAsync(x => x.Id != id && x.Code == code, cancellationToken))
            return Results.Conflict(new { code = "duplicate_code", message = "Mission code already exists." });

        item.OrganizationUnitId = request.OrganizationUnitId;
        item.Code = code;
        item.NameAr = request.NameAr.Trim();
        item.NameEn = request.NameEn.Trim();
        item.CountryCode = request.CountryCode.Trim().ToUpperInvariant();
        item.City = request.City.Trim();
        item.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(await ToResponseAsync(db, id, cancellationToken));
    }

    private static async Task<IResult> ArchiveAsync(Guid id, AppDbContext db, CancellationToken cancellationToken)
    {
        var item = await db.Missions.FirstOrDefaultAsync(x => x.Id == id && x.Status == RecordStatus.Active, cancellationToken);
        if (item is null) return Results.NotFound();
        item.Status = RecordStatus.Archived;
        item.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }

    private static Dictionary<string, string[]> Validate(string code, string nameAr, string nameEn, string countryCode, string city)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(code) || code.Trim().Length > 32)
            errors["code"] = ["Code is required and must not exceed 32 characters."];
        if (string.IsNullOrWhiteSpace(nameAr) || nameAr.Trim().Length > 200)
            errors["nameAr"] = ["Arabic name is required and must not exceed 200 characters."];
        if (string.IsNullOrWhiteSpace(nameEn) || nameEn.Trim().Length > 200)
            errors["nameEn"] = ["English name is required and must not exceed 200 characters."];
        if (countryCode is null || countryCode.Trim().Length != 2 || !countryCode.Trim().All(char.IsAsciiLetter))
            errors["countryCode"] = ["Country code must be a two-letter ISO-style code."];
        if (string.IsNullOrWhiteSpace(city) || city.Trim().Length > 120)
            errors["city"] = ["City is required and must not exceed 120 characters."];
        return errors;
    }

    private static Task<MissionResponse?> ToResponseAsync(AppDbContext db, Guid id, CancellationToken cancellationToken) =>
        db.Missions.AsNoTracking().Where(x => x.Id == id)
            .Select(x => new MissionResponse(x.Id, x.OrganizationUnitId, x.OrganizationUnit.Code,
                x.Code, x.NameAr, x.NameEn, x.CountryCode, x.City, x.Status.ToString(),
                x.CreatedAtUtc, x.UpdatedAtUtc)).FirstOrDefaultAsync(cancellationToken);
}