BEGIN;

CREATE TABLE IF NOT EXISTS service_definitions (
    "Id" uuid PRIMARY KEY,
    "Code" varchar(32) NOT NULL,
    "NameAr" varchar(200) NOT NULL,
    "NameEn" varchar(200) NOT NULL,
    "DescriptionAr" varchar(2000) NOT NULL,
    "DescriptionEn" varchar(2000) NOT NULL,
    "IsActive" boolean NOT NULL DEFAULT true,
    "CreatedAtUtc" timestamp with time zone NOT NULL,
    "UpdatedAtUtc" timestamp with time zone NOT NULL
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_service_definitions_code ON service_definitions ("Code");

CREATE TABLE IF NOT EXISTS beneficiary_profiles (
    "Id" uuid PRIMARY KEY,
    "MissionId" uuid NOT NULL REFERENCES missions ("Id") ON DELETE RESTRICT,
    "ReferenceCode" varchar(48) NOT NULL,
    "FullNameAr" varchar(200) NOT NULL,
    "FullNameEn" varchar(200) NOT NULL,
    "ContactEmail" varchar(256) NULL,
    "ContactPhone" varchar(40) NULL,
    "CreatedAtUtc" timestamp with time zone NOT NULL,
    "UpdatedAtUtc" timestamp with time zone NOT NULL
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_beneficiary_profiles_mission_reference
    ON beneficiary_profiles ("MissionId", "ReferenceCode");

CREATE TABLE IF NOT EXISTS service_requests (
    "Id" uuid PRIMARY KEY,
    "TrackingNumber" varchar(32) NOT NULL,
    "ServiceDefinitionId" uuid NOT NULL REFERENCES service_definitions ("Id") ON DELETE RESTRICT,
    "BeneficiaryId" uuid NOT NULL REFERENCES beneficiary_profiles ("Id") ON DELETE RESTRICT,
    "MissionId" uuid NOT NULL REFERENCES missions ("Id") ON DELETE RESTRICT,
    "Status" varchar(32) NOT NULL,
    "ApplicantNotes" varchar(2000) NULL,
    "CreatedByUserId" uuid NOT NULL REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT,
    "CreatedAtUtc" timestamp with time zone NOT NULL,
    "UpdatedAtUtc" timestamp with time zone NOT NULL
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_service_requests_tracking_number ON service_requests ("TrackingNumber");
CREATE INDEX IF NOT EXISTS ix_service_requests_mission_status_created
    ON service_requests ("MissionId", "Status", "CreatedAtUtc");

CREATE TABLE IF NOT EXISTS service_request_events (
    "Id" uuid PRIMARY KEY,
    "ServiceRequestId" uuid NOT NULL REFERENCES service_requests ("Id") ON DELETE CASCADE,
    "FromStatus" varchar(32) NULL,
    "ToStatus" varchar(32) NOT NULL,
    "Note" varchar(2000) NULL,
    "ActorUserId" uuid NOT NULL REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT,
    "CreatedAtUtc" timestamp with time zone NOT NULL
);
CREATE INDEX IF NOT EXISTS ix_service_request_events_request_created
    ON service_request_events ("ServiceRequestId", "CreatedAtUtc");

COMMIT;
