using MfaDigital.Api.Modules.CitizenServices.Domain;
using MfaDigital.Api.Modules.Identity.Domain;

namespace MfaDigital.Api.Modules.ConsularCases.Domain;

public enum ConsularCaseStatus { Open = 1, Assigned = 2, InReview = 3, AwaitingDocuments = 4, Approved = 5, Rejected = 6, Closed = 7 }
public enum CaseReviewOutcome { ContinueReview = 1, RequestDocuments = 2, RecommendApproval = 3, RecommendRejection = 4 }
public enum CaseDocumentStatus { SubmittedMetadata = 1, Accepted = 2, Rejected = 3 }

public sealed class ConsularCase
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string CaseNumber { get; set; } = string.Empty;
    public Guid ServiceRequestId { get; set; }
    public ServiceRequest ServiceRequest { get; set; } = null!;
    public Guid MissionId { get; set; }
    public string CaseType { get; set; } = string.Empty;
    public ConsularCaseStatus Status { get; set; } = ConsularCaseStatus.Open;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<CaseAssignment> Assignments { get; set; } = new List<CaseAssignment>();
    public ICollection<CaseReview> Reviews { get; set; } = new List<CaseReview>();
    public ICollection<CaseDocumentMetadata> Documents { get; set; } = new List<CaseDocumentMetadata>();
    public ICollection<CaseActivity> Activities { get; set; } = new List<CaseActivity>();
}

public sealed class CaseAssignment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ConsularCaseId { get; set; }
    public ConsularCase ConsularCase { get; set; } = null!;
    public Guid AssignedUserId { get; set; }
    public Guid AssignedByUserId { get; set; }
    public DateTime AssignedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UnassignedAtUtc { get; set; }
}

public sealed class CaseReview
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ConsularCaseId { get; set; }
    public ConsularCase ConsularCase { get; set; } = null!;
    public Guid ReviewerUserId { get; set; }
    public CaseReviewOutcome Outcome { get; set; }
    public string Notes { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class CaseDocumentMetadata
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ConsularCaseId { get; set; }
    public ConsularCase ConsularCase { get; set; } = null!;
    public string DocumentTypeCode { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public CaseDocumentStatus Status { get; set; } = CaseDocumentStatus.SubmittedMetadata;
    public string? ReviewNote { get; set; }
    public Guid SubmittedByUserId { get; set; }
    public DateTime SubmittedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid? ReviewedByUserId { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
}

public sealed class CaseActivity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ConsularCaseId { get; set; }
    public ConsularCase ConsularCase { get; set; } = null!;
    public string ActivityType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid ActorUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public static class CaseWorkflowRules
{
    public static bool IsAllowedTransition(ConsularCaseStatus from, ConsularCaseStatus to) =>
        (from, to) switch
        {
            (ConsularCaseStatus.Open, ConsularCaseStatus.Assigned) => true,
            (ConsularCaseStatus.Assigned, ConsularCaseStatus.InReview) => true,
            (ConsularCaseStatus.InReview, ConsularCaseStatus.AwaitingDocuments or ConsularCaseStatus.Approved or ConsularCaseStatus.Rejected) => true,
            (ConsularCaseStatus.AwaitingDocuments, ConsularCaseStatus.InReview) => true,
            (ConsularCaseStatus.Approved or ConsularCaseStatus.Rejected, ConsularCaseStatus.Closed) => true,
            _ => false
        };

    public static bool CanAssign(ConsularCaseStatus status) =>
        status is ConsularCaseStatus.Open or ConsularCaseStatus.Assigned;

    public static bool IsDecisionConsistent(CaseReviewOutcome? recommendation, ConsularCaseStatus decision) =>
        (recommendation, decision) switch
        {
            (CaseReviewOutcome.RecommendApproval, ConsularCaseStatus.Approved) => true,
            (CaseReviewOutcome.RecommendRejection, ConsularCaseStatus.Rejected) => true,
            _ => false
        };
}
