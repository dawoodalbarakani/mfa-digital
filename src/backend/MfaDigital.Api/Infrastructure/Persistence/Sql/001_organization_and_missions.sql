BEGIN;

CREATE TABLE IF NOT EXISTS organization_units (
    "Id" uuid PRIMARY KEY,
    "ParentId" uuid NULL,
    "Code" varchar(32) NOT NULL,
    "NameAr" varchar(200) NOT NULL,
    "NameEn" varchar(200) NOT NULL,
    "Type" varchar(32) NOT NULL,
    "Status" varchar(16) NOT NULL,
    "CreatedAtUtc" timestamp with time zone NOT NULL,
    "UpdatedAtUtc" timestamp with time zone NOT NULL,
    CONSTRAINT fk_organization_units_parent
        FOREIGN KEY ("ParentId") REFERENCES organization_units ("Id") ON DELETE RESTRICT
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_organization_units_code
    ON organization_units ("Code");

CREATE TABLE IF NOT EXISTS missions (
    "Id" uuid PRIMARY KEY,
    "OrganizationUnitId" uuid NOT NULL,
    "Code" varchar(32) NOT NULL,
    "NameAr" varchar(200) NOT NULL,
    "NameEn" varchar(200) NOT NULL,
    "CountryCode" char(2) NOT NULL,
    "City" varchar(120) NOT NULL,
    "Status" varchar(16) NOT NULL,
    "CreatedAtUtc" timestamp with time zone NOT NULL,
    "UpdatedAtUtc" timestamp with time zone NOT NULL,
    CONSTRAINT fk_missions_organization_unit
        FOREIGN KEY ("OrganizationUnitId") REFERENCES organization_units ("Id") ON DELETE RESTRICT
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_missions_code ON missions ("Code");
CREATE INDEX IF NOT EXISTS ix_missions_country_code ON missions ("CountryCode");

COMMIT;
