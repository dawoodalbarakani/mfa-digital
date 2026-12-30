BEGIN;

ALTER TABLE identity_refresh_tokens
    ADD COLUMN IF NOT EXISTS "FamilyId" uuid;

UPDATE identity_refresh_tokens
SET "FamilyId" = gen_random_uuid()
WHERE "FamilyId" IS NULL;

ALTER TABLE identity_refresh_tokens
    ALTER COLUMN "FamilyId" SET NOT NULL;

CREATE INDEX IF NOT EXISTS ix_identity_refresh_tokens_user_family
    ON identity_refresh_tokens ("UserId", "FamilyId");

CREATE TABLE IF NOT EXISTS identity_mfa_login_challenges (
    "Id" uuid PRIMARY KEY,
    "UserId" uuid NOT NULL REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE,
    "TokenHash" varchar(64) NOT NULL UNIQUE,
    "ExpiresAtUtc" timestamp with time zone NOT NULL,
    "UsedAtUtc" timestamp with time zone NULL,
    "CreatedAtUtc" timestamp with time zone NOT NULL
);

CREATE INDEX IF NOT EXISTS ix_identity_mfa_login_challenges_user_expiry
    ON identity_mfa_login_challenges ("UserId", "ExpiresAtUtc");

COMMIT;
