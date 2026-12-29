using MfaDigital.Api.Modules.Organizations.Domain;

namespace MfaDigital.Api.Modules.Missions.Domain;

public sealed class Mission
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationUnitId { get; set; }
    public OrganizationUnit OrganizationUnit { get; set; } = null!;
    public string Code { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string CountryCode { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public RecordStatus Status { get; set; } = RecordStatus.Active;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}