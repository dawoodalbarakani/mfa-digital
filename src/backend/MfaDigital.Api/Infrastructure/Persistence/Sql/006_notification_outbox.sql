BEGIN;

CREATE TABLE IF NOT EXISTS operations_notification_outbox (
    "Id" uuid PRIMARY KEY,
    "MissionId" uuid NOT NULL REFERENCES missions ("Id") ON DELETE RESTRICT,
    "EventType" varchar(80) NOT NULL,
    "Channel" varchar(16) NOT NULL,
    "IdempotencyKey" varchar(128) NOT NULL,
    "PayloadJson" varchar(4096) NOT NULL,
    "Status" varchar(24) NOT NULL,
    "AttemptCount" integer NOT NULL DEFAULT 0,
    "MaxAttempts" integer NOT NULL DEFAULT 5,
    "CreatedAtUtc" timestamp with time zone NOT NULL,
    "NextAttemptAtUtc" timestamp with time zone NULL,
    "SentAtUtc" timestamp with time zone NULL,
    "LastError" varchar(500) NULL,
    "CreatedByUserId" uuid NOT NULL,
    "Version" uuid NOT NULL,
    CONSTRAINT ck_operations_notification_attempts CHECK ("AttemptCount" >= 0 AND "MaxAttempts" BETWEEN 1 AND 10),
    CONSTRAINT ck_operations_notification_status CHECK ("Status" IN ('Pending','Processing','Sent','RetryScheduled','DeadLetter')),
    CONSTRAINT ck_operations_notification_channel CHECK ("Channel" IN ('Email','Sms','Push'))
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_operations_notification_idempotency
    ON operations_notification_outbox ("IdempotencyKey");
CREATE INDEX IF NOT EXISTS ix_operations_notification_mission_status_created
    ON operations_notification_outbox ("MissionId", "Status", "CreatedAtUtc");

CREATE TABLE IF NOT EXISTS operations_notification_delivery_attempts (
    "Id" uuid PRIMARY KEY,
    "NotificationOutboxMessageId" uuid NOT NULL REFERENCES operations_notification_outbox ("Id") ON DELETE CASCADE,
    "AttemptNumber" integer NOT NULL,
    "ProviderName" varchar(40) NOT NULL,
    "Outcome" varchar(24) NOT NULL,
    "FailureReason" varchar(500) NULL,
    "OccurredAtUtc" timestamp with time zone NOT NULL,
    CONSTRAINT ck_operations_notification_attempt_number CHECK ("AttemptNumber" > 0)
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_operations_notification_attempt_number
    ON operations_notification_delivery_attempts ("NotificationOutboxMessageId", "AttemptNumber");

COMMIT;
