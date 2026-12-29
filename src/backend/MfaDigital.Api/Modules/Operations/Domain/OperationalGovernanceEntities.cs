namespace MfaDigital.Api.Modules.Operations.Domain;

public sealed class SlaPolicy
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? MissionId { get; set; }
    public string ScopeKey { get; set; } = "GLOBAL";
    public int TargetHours { get; set; }
    public int WarningThresholdPercent { get; set; } = 80;
    public bool Enabled { get; set; } = true;
    public Guid UpdatedByUserId { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class AuditEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ActorUserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public Guid? EntityId { get; set; }
    public Guid? MissionId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? CorrelationId { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}
