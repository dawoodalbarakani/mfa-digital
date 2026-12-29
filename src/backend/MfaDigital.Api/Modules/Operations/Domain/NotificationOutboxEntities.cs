namespace MfaDigital.Api.Modules.Operations.Domain;

public enum NotificationOutboxStatus
{
    Pending,
    Processing,
    Sent,
    RetryScheduled,
    DeadLetter
}

public sealed class NotificationOutboxMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MissionId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Channel { get; set; } = string.Empty;
    public string IdempotencyKey { get; set; } = string.Empty;
    public string PayloadJson { get; set; } = "{}";
    public NotificationOutboxStatus Status { get; set; } = NotificationOutboxStatus.Pending;
    public int AttemptCount { get; set; }
    public int MaxAttempts { get; set; } = 5;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessingAtUtc { get; set; }
    public DateTime? NextAttemptAtUtc { get; set; }
    public DateTime? SentAtUtc { get; set; }
    public string? LastError { get; set; }
    public Guid CreatedByUserId { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
}

public sealed class NotificationDeliveryAttempt
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid NotificationOutboxMessageId { get; set; }
    public int AttemptNumber { get; set; }
    public string ProviderName { get; set; } = "fake";
    public string Outcome { get; set; } = string.Empty;
    public string? FailureReason { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}
