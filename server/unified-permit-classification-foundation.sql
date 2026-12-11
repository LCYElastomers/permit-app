-- Unified Permit Classification Foundation
-- Idempotent companion to EF migration:
--   20261211173301_UnifiedPermitClassificationFoundation
-- Do not apply automatically from the desktop app. Apply with DBA/ops process.
-- Safe to re-run: creates missing objects only; seeds use ON CONFLICT DO NOTHING.

BEGIN;

CREATE TABLE IF NOT EXISTS classification_definitions (
    "Id" uuid NOT NULL,
    "Code" character varying(40) NOT NULL,
    "Name" character varying(160) NOT NULL,
    "TitleFragment" character varying(80) NOT NULL,
    "DisplayOrder" integer NOT NULL,
    "Enabled" boolean NOT NULL,
    "IsSpecialty" boolean NOT NULL,
    "CreatedAt" timestamptz NOT NULL,
    "UpdatedAt" timestamptz NULL,
    CONSTRAINT "PK_classification_definitions" PRIMARY KEY ("Id")
);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_classification_definitions_Code"
    ON classification_definitions ("Code");

CREATE INDEX IF NOT EXISTS "IX_classification_definitions_DisplayOrder"
    ON classification_definitions ("DisplayOrder");

CREATE TABLE IF NOT EXISTS permit_classifications (
    "Id" uuid NOT NULL,
    "PermitId" uuid NOT NULL,
    "PermitRevision" integer NOT NULL,
    "ClassificationCode" character varying(40) NOT NULL,
    "DisplayOrder" integer NOT NULL,
    "Source" character varying(40) NOT NULL,
    "CreatedAt" timestamptz NOT NULL,
    CONSTRAINT "PK_permit_classifications" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_permit_classifications_permits_PermitId"
        FOREIGN KEY ("PermitId") REFERENCES permits ("Id") ON DELETE RESTRICT
);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_permit_classifications_PermitId_PermitRevision_Classificati~"
    ON permit_classifications ("PermitId", "PermitRevision", "ClassificationCode");

CREATE INDEX IF NOT EXISTS "IX_permit_classifications_ClassificationCode"
    ON permit_classifications ("ClassificationCode");

CREATE INDEX IF NOT EXISTS "IX_permit_classifications_PermitId_PermitRevision_DisplayOrder"
    ON permit_classifications ("PermitId", "PermitRevision", "DisplayOrder");

INSERT INTO classification_definitions
    ("Id", "Code", "Name", "TitleFragment", "DisplayOrder", "Enabled", "IsSpecialty", "CreatedAt", "UpdatedAt")
VALUES
    ('c1000001-0000-4000-8000-000000000001', 'EXCAVATION', 'Excavation', 'EXCAVATION', 10, TRUE, TRUE, TIMESTAMPTZ '2026-12-11 00:00:00+00', NULL),
    ('c1000002-0000-4000-8000-000000000002', 'HOT_WORK', 'Hot Work', 'HOT WORK', 20, TRUE, TRUE, TIMESTAMPTZ '2026-12-11 00:00:00+00', NULL),
    ('c1000003-0000-4000-8000-000000000003', 'CONFINED_SPACE', 'Confined Space', 'CONFINED SPACE', 30, TRUE, TRUE, TIMESTAMPTZ '2026-12-11 00:00:00+00', NULL),
    ('c1000004-0000-4000-8000-000000000004', 'OPENING_BLINDING', 'Opening / Blinding', 'OPENING / BLINDING', 40, TRUE, TRUE, TIMESTAMPTZ '2026-12-11 00:00:00+00', NULL),
    ('c1000005-0000-4000-8000-000000000005', 'LIVE_ELECTRICAL', 'Live Electrical', 'LIVE ELECTRICAL', 50, TRUE, TRUE, TIMESTAMPTZ '2026-12-11 00:00:00+00', NULL),
    ('c1000006-0000-4000-8000-000000000006', 'GENERAL_WORK', 'General Work', 'GENERAL WORK', 100, TRUE, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00', NULL)
ON CONFLICT ("Id") DO NOTHING;

INSERT INTO permit_policies ("Key", "Enabled")
VALUES ('RequirePinForLifecycleSignOff', TRUE)
ON CONFLICT ("Key") DO NOTHING;

-- Record EF history only when the migrations table exists (EF-managed databases).
DO $$
BEGIN
    IF EXISTS (
        SELECT 1
        FROM information_schema.tables
        WHERE table_schema = 'public'
          AND table_name = '__EFMigrationsHistory'
    ) THEN
        INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
        VALUES ('20261211173301_UnifiedPermitClassificationFoundation', '9.0.0')
        ON CONFLICT ("MigrationId") DO NOTHING;
    END IF;
END $$;

COMMIT;
