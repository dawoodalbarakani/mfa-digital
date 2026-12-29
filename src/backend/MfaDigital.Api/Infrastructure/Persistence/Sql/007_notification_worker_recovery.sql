-- Recover notification rows left in Processing after an interrupted worker.
ALTER TABLE operations_notification_outbox
    ADD COLUMN IF NOT EXISTS "ProcessingAtUtc" timestamptz NULL;

CREATE INDEX IF NOT EXISTS ix_operations_notification_outbox_processing_lease
    ON operations_notification_outbox ("ProcessingAtUtc")
    WHERE "Status" = 'Processing';
