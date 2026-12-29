namespace MfaDigital.Api.Modules.Organizations.Domain;

public enum OrganizationUnitType
{
    Ministry = 1,
    Department = 2,
    Directorate = 3,
    Embassy = 4,
    Consulate = 5,
    PermanentMission = 6,
    Other = 99
}

public enum RecordStatus
{
    Active = 1,
    Archived = 2
}

public sealed class OrganizationUnit
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? ParentId { get; set; }
    public OrganizationUnit? Parent { get; set; }
    public ICollection<OrganizationUnit> Children { get; set; } = new List<OrganizationUnit>();
    public string Code { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public OrganizationUnitType Type { get; set; }
    public RecordStatus Status { get; set; } = RecordStatus.Active;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}