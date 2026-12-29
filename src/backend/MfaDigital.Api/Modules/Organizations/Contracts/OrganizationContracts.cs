namespace MfaDigital.Api.Modules.Organizations.Contracts;

public sealed record CreateOrganizationUnitRequest(
    string Code, string NameAr, string NameEn, string Type, Guid? ParentId);

public sealed record UpdateOrganizationUnitRequest(
    string Code, string NameAr, string NameEn, string Type, Guid? ParentId);

public sealed record OrganizationUnitResponse(
    Guid Id, Guid? ParentId, string Code, string NameAr, string NameEn,
    string Type, string Status, DateTime CreatedAtUtc, DateTime UpdatedAtUtc);

public sealed record PagedResponse<T>(
    IReadOnlyCollection<T> Items, int Page, int PageSize, int TotalCount);