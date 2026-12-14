-- Phase 4A personnel sign-offs.
-- Idempotent PostgreSQL script. Do not apply automatically.
-- Adds signature storage outside permit event JSON.
-- Does not delete permits, approvals, events, or historical signatures.
-- Does not rewrite existing approval decisions.
--
-- The matching EF migration is 20261214180453_Phase4APersonnelSignOffs.
-- Recording it here lets a later `dotnet ef database update` skip this change
-- when this script has already been applied.

ALTER TABLE permit_approvals
    ADD COLUMN IF NOT EXISTS "InvalidatedAt" timestamptz NULL;

CREATE TABLE IF NOT EXISTS permit_signature_artifacts (
    "Id" uuid NOT NULL,
    "MediaType" character varying(80) NOT NULL,
    "StrokeData" text NOT NULL,
    "CapturedAt" timestamptz NOT NULL,
    CONSTRAINT "PK_permit_signature_artifacts" PRIMARY KEY ("Id")
);

CREATE TABLE IF NOT EXISTS permit_signatures (
    "Id" uuid NOT NULL,
    "PermitId" uuid NOT NULL,
    "PermitRevision" integer NOT NULL,
    "Role" character varying(80) NOT NULL,
    "PrintedName" character varying(160) NOT NULL,
    "SignerUserId" uuid NULL,
    "FacilitatingUserId" uuid NOT NULL,
    "SignedAt" timestamptz NOT NULL,
    "ConfirmationMethod" character varying(40) NOT NULL,
    "ArtifactId" uuid NULL,
    "InvalidatedAt" timestamptz NULL,
    CONSTRAINT "PK_permit_signatures" PRIMARY KEY ("Id")
);

CREATE INDEX IF NOT EXISTS "IX_permit_signatures_ArtifactId"
    ON permit_signatures ("ArtifactId");

CREATE INDEX IF NOT EXISTS "IX_permit_signatures_FacilitatingUserId"
    ON permit_signatures ("FacilitatingUserId");

CREATE INDEX IF NOT EXISTS "IX_permit_signatures_PermitId_PermitRevision_Role"
    ON permit_signatures ("PermitId", "PermitRevision", "Role");

CREATE INDEX IF NOT EXISTS "IX_permit_signatures_SignerUserId"
    ON permit_signatures ("SignerUserId");

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_permit_signatures_permit_signature_artifacts_ArtifactId') THEN
        ALTER TABLE permit_signatures
            ADD CONSTRAINT "FK_permit_signatures_permit_signature_artifacts_ArtifactId"
            FOREIGN KEY ("ArtifactId") REFERENCES permit_signature_artifacts ("Id") ON DELETE RESTRICT;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_permit_signatures_permits_PermitId') THEN
        ALTER TABLE permit_signatures
            ADD CONSTRAINT "FK_permit_signatures_permits_PermitId"
            FOREIGN KEY ("PermitId") REFERENCES permits ("Id") ON DELETE RESTRICT;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_permit_signatures_users_FacilitatingUserId') THEN
        ALTER TABLE permit_signatures
            ADD CONSTRAINT "FK_permit_signatures_users_FacilitatingUserId"
            FOREIGN KEY ("FacilitatingUserId") REFERENCES users ("Id") ON DELETE RESTRICT;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_permit_signatures_users_SignerUserId') THEN
        ALTER TABLE permit_signatures
            ADD CONSTRAINT "FK_permit_signatures_users_SignerUserId"
            FOREIGN KEY ("SignerUserId") REFERENCES users ("Id") ON DELETE RESTRICT;
    END IF;
END $$;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
SELECT '20261214180453_Phase4APersonnelSignOffs', '9.0.16'
WHERE NOT EXISTS (
    SELECT 1 FROM "__EFMigrationsHistory"
    WHERE "MigrationId" = '20261214180453_Phase4APersonnelSignOffs'
);
