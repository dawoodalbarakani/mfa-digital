BEGIN;

CREATE TABLE IF NOT EXISTS consular_cases (
    "Id" uuid PRIMARY KEY,
    "CaseNumber" varchar(32) NOT NULL,
    "ServiceRequestId" uuid NOT NULL REFERENCES service_requests ("Id") ON DELETE RESTRICT,
    "MissionId" uuid NOT NULL REFERENCES missions ("Id") ON DELETE RESTRICT,
    "CaseType" varchar(80) NOT NULL,
    "Status" varchar(32) NOT NULL,
    "CreatedAtUtc" timestamp with time zone NOT NULL,
    "UpdatedAtUtc" timestamp with time zone NOT NULL
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_consular_cases_number ON consular_cases ("CaseNumber");
CREATE UNIQUE INDEX IF NOT EXISTS ux_consular_cases_service_request ON consular_cases ("ServiceRequestId");
CREATE INDEX IF NOT EXISTS ix_consular_cases_mission_status_created ON consular_cases ("MissionId", "Status", "CreatedAtUtc");

CREATE TABLE IF NOT EXISTS consular_case_assignments (
    "Id" uuid PRIMARY KEY,
    "ConsularCaseId" uuid NOT NULL REFERENCES consular_cases ("Id") ON DELETE CASCADE,
    "AssignedUserId" uuid NOT NULL REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT,
    "AssignedByUserId" uuid NOT NULL REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT,
    "AssignedAtUtc" timestamp with time zone NOT NULL,
    "UnassignedAtUtc" timestamp with time zone NULL
);
CREATE INDEX IF NOT EXISTS ix_consular_case_assignments_case_active ON consular_case_assignments ("ConsularCaseId", "UnassignedAtUtc");

CREATE TABLE IF NOT EXISTS consular_case_reviews (
    "Id" uuid PRIMARY KEY,
    "ConsularCaseId" uuid NOT NULL REFERENCES consular_cases ("Id") ON DELETE CASCADE,
    "ReviewerUserId" uuid NOT NULL REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT,
    "Outcome" varchar(32) NOT NULL,
    "Notes" varchar(4000) NOT NULL,
    "CreatedAtUtc" timestamp with time zone NOT NULL
);
CREATE INDEX IF NOT EXISTS ix_consular_case_reviews_case_created ON consular_case_reviews ("ConsularCaseId", "CreatedAtUtc");

CREATE TABLE IF NOT EXISTS consular_case_document_metadata (
    "Id" uuid PRIMARY KEY,
    "ConsularCaseId" uuid NOT NULL REFERENCES consular_cases ("Id") ON DELETE CASCADE,
    "DocumentTypeCode" varchar(48) NOT NULL,
    "FileName" varchar(255) NOT NULL,
    "ContentType" varchar(100) NOT NULL,
    "SizeBytes" bigint NOT NULL,
    "Status" varchar(32) NOT NULL,
    "ReviewNote" varchar(2000) NULL,
    "SubmittedByUserId" uuid NOT NULL REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT,
    "SubmittedAtUtc" timestamp with time zone NOT NULL,
    "ReviewedByUserId" uuid NULL REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT,
    "ReviewedAtUtc" timestamp with time zone NULL
);
CREATE INDEX IF NOT EXISTS ix_consular_case_documents_case_type ON consular_case_document_metadata ("ConsularCaseId", "DocumentTypeCode");

CREATE TABLE IF NOT EXISTS consular_case_activities (
    "Id" uuid PRIMARY KEY,
    "ConsularCaseId" uuid NOT NULL REFERENCES consular_cases ("Id") ON DELETE CASCADE,
    "ActivityType" varchar(48) NOT NULL,
    "Description" varchar(2000) NOT NULL,
    "ActorUserId" uuid NOT NULL REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT,
    "CreatedAtUtc" timestamp with time zone NOT NULL
);
CREATE INDEX IF NOT EXISTS ix_consular_case_activities_case_created ON consular_case_activities ("ConsularCaseId", "CreatedAtUtc");

COMMIT;
