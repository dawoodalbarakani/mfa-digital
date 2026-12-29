using MfaDigital.Api.Modules.ConsularCases.Domain;

namespace MfaDigital.Api.Modules.ConsularCases.Contracts;

public sealed record CreateConsularCaseRequest(Guid ServiceRequestId, string CaseType);
public sealed record AssignCaseRequest(Guid UserId);
public sealed record AddCaseReviewRequest(string Outcome, string Notes);
public sealed record CaseDecisionRequest(string Decision, string Notes);
public sealed record AddCaseDocumentMetadataRequest(string DocumentTypeCode, string FileName, string ContentType, long SizeBytes);
public sealed record ReviewCaseDocumentRequest(string Status, string? Note);
public sealed record ConsularCaseResponse(Guid Id, string CaseNumber, Guid ServiceRequestId, Guid MissionId,
    string CaseType, string Status, Guid? AssignedUserId, DateTime CreatedAtUtc, DateTime UpdatedAtUtc);
public sealed record CaseReviewResponse(Guid Id, Guid ReviewerUserId, string Outcome, string Notes, DateTime CreatedAtUtc);
public sealed record CaseDocumentResponse(Guid Id, string DocumentTypeCode, string FileName, string ContentType,
    long SizeBytes, string Status, string? ReviewNote, Guid SubmittedByUserId, DateTime SubmittedAtUtc);
public sealed record CaseActivityResponse(Guid Id, string ActivityType, string Description, Guid ActorUserId, DateTime CreatedAtUtc);
public sealed record ConsularCaseDetailsResponse(ConsularCaseResponse Case,
    IReadOnlyList<CaseReviewResponse> Reviews, IReadOnlyList<CaseDocumentResponse> Documents,
    IReadOnlyList<CaseActivityResponse> Activities);
