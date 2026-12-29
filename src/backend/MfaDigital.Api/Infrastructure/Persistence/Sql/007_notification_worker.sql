BEGIN;
ALTER TABLE operations_notification_outbox
    ADD COLUMN IF NOT EXISTS "ProcessingStartedAtUtc" timestamp with time zone NULL;
CREATE INDEX IF NOT EXISTS ix_operations_notification_due
    ON operations_notification_outbox ("Status", "NextAttemptAtUtc", "CreatedAtUtc")
    WHERE "Status" IN ('Pending', 'RetryScheduled');
CREATE INDEX IF NOT EXISTS ix_operations_notification_stale_processing
    ON operations_notification_outbox ("ProcessingStartedAtUtc")
    WHERE "Status" = 'Processing';
COMMIT;
