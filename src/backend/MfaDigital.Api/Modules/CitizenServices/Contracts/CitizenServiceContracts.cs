using MfaDigital.Api.Modules.CitizenServices.Domain;

namespace MfaDigital.Api.Modules.CitizenServices.Contracts;

public sealed record CreateServiceDefinitionRequest(
    string Code, string NameAr, string NameEn, string DescriptionAr, string DescriptionEn);
public sealed record ServiceDefinitionResponse(
    Guid Id, string Code, string NameAr, string NameEn, string DescriptionAr,
    string DescriptionEn, bool IsActive, DateTime CreatedAtUtc, DateTime UpdatedAtUtc);
public sealed record CreateBeneficiaryRequest(
    Guid MissionId, string ReferenceCode, string FullNameAr, string FullNameEn,
    string? ContactEmail, string? ContactPhone);
public sealed record BeneficiaryResponse(
    Guid Id, Guid MissionId, string ReferenceCode, string FullNameAr, string FullNameEn,
    string? ContactEmail, string? ContactPhone, DateTime CreatedAtUtc);
public sealed record CreateServiceRequest(
    Guid ServiceId, Guid BeneficiaryId, Guid MissionId, string? ApplicantNotes);
public sealed record ServiceRequestResponse(
    Guid Id, string TrackingNumber, Guid ServiceId, string ServiceCode, string ServiceNameAr,
    Guid BeneficiaryId, string BeneficiaryReference, Guid MissionId, string Status,
    string? ApplicantNotes, DateTime CreatedAtUtc, DateTime UpdatedAtUtc);
public sealed record TransitionServiceRequest(string Status, string? Note);
public sealed record ServiceRequestEventResponse(
    Guid Id, string? FromStatus, string ToStatus, string? Note, Guid ActorUserId, DateTime CreatedAtUtc);
public sealed record ServiceRequestDetailsResponse(
    ServiceRequestResponse Request, IReadOnlyList<ServiceRequestEventResponse> Events);
