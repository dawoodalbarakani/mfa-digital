using MfaDigital.Api.Modules.Organizations.Domain;

namespace MfaDigital.Api.Modules.CitizenServices.Domain;

public enum ServiceRequestStatus
{
    Submitted = 1,
    UnderReview = 2,
    AwaitingDocuments = 3,
    Approved = 4,
    Rejected = 5,
    Completed = 6,
    Cancelled = 7
}

public sealed class ServiceDefinition
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string DescriptionAr { get; set; } = string.Empty;
    public string DescriptionEn { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class BeneficiaryProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MissionId { get; set; }
    public string ReferenceCode { get; set; } = string.Empty;
    public string FullNameAr { get; set; } = string.Empty;
    public string FullNameEn { get; set; } = string.Empty;
    public string? ContactEmail { get; set; }
    public string? ContactPhone { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class ServiceRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string TrackingNumber { get; set; } = string.Empty;
    public Guid ServiceDefinitionId { get; set; }
    public ServiceDefinition ServiceDefinition { get; set; } = null!;
    public Guid BeneficiaryId { get; set; }
    public BeneficiaryProfile Beneficiary { get; set; } = null!;
    public Guid MissionId { get; set; }
    public ServiceRequestStatus Status { get; set; } = ServiceRequestStatus.Submitted;
    public string? ApplicantNotes { get; set; }
    public Guid CreatedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<ServiceRequestEvent> Events { get; set; } = new List<ServiceRequestEvent>();
}

public sealed class ServiceRequestEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ServiceRequestId { get; set; }
    public ServiceRequest ServiceRequest { get; set; } = null!;
    public ServiceRequestStatus? FromStatus { get; set; }
    public ServiceRequestStatus ToStatus { get; set; }
    public string? Note { get; set; }
    public Guid ActorUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
