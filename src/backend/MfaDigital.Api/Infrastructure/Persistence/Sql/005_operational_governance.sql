BEGIN;

CREATE TABLE IF NOT EXISTS operations_sla_policies (
    "Id" uuid PRIMARY KEY,
    "MissionId" uuid NULL REFERENCES missions ("Id") ON DELETE RESTRICT,
    "ScopeKey" varchar(64) NOT NULL,
    "TargetHours" integer NOT NULL,
    "WarningThresholdPercent" integer NOT NULL,
    "Enabled" boolean NOT NULL,
    "UpdatedByUserId" uuid NOT NULL,
    "UpdatedAtUtc" timestamp with time zone NOT NULL,
    CONSTRAINT ck_operations_sla_target_hours CHECK ("TargetHours" BETWEEN 1 AND 8760),
    CONSTRAINT ck_operations_sla_warning_percent CHECK ("WarningThresholdPercent" BETWEEN 1 AND 99)
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_operations_sla_policies_scope
    ON operations_sla_policies ("ScopeKey");

CREATE TABLE IF NOT EXISTS operations_audit_events (
    "Id" uuid PRIMARY KEY,
    "ActorUserId" uuid NOT NULL,
    "Action" varchar(80) NOT NULL,
    "EntityType" varchar(80) NOT NULL,
    "EntityId" uuid NULL,
    "MissionId" uuid NULL,
    "Reason" varchar(500) NOT NULL,
    "CorrelationId" varchar(100) NULL,
    "OccurredAtUtc" timestamp with time zone NOT NULL
);
CREATE INDEX IF NOT EXISTS ix_operations_audit_mission_occurred
    ON operations_audit_events ("MissionId", "OccurredAtUtc");
CREATE INDEX IF NOT EXISTS ix_operations_audit_entity_occurred
    ON operations_audit_events ("EntityType", "EntityId", "OccurredAtUtc");
CREATE INDEX IF NOT EXISTS ix_operations_audit_actor_occurred
    ON operations_audit_events ("ActorUserId", "OccurredAtUtc");

COMMIT;
