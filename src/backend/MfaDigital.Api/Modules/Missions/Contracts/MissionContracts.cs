namespace MfaDigital.Api.Modules.Missions.Contracts;

public sealed record CreateMissionRequest(
    Guid OrganizationUnitId, string Code, string NameAr, string NameEn,
    string CountryCode, string City);

public sealed record UpdateMissionRequest(
    Guid OrganizationUnitId, string Code, string NameAr, string NameEn,
    string CountryCode, string City);

public sealed record MissionResponse(
    Guid Id, Guid OrganizationUnitId, string OrganizationUnitCode,
    string Code, string NameAr, string NameEn, string CountryCode,
    string City, string Status, DateTime CreatedAtUtc, DateTime UpdatedAtUtc);