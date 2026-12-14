-- Phase 4A Accountable Sign-offs
-- Idempotent companion to EF migration:
--   20261211215654_Phase4AAccountableSignOffs
-- Do not apply automatically from the desktop app. Apply with DBA/ops process.

BEGIN;

ALTER TABLE permit_approvals
    ADD COLUMN IF NOT EXISTS "ConfirmationMethod" character varying(40) NULL,
    ADD COLUMN IF NOT EXISTS "SessionId" uuid NULL;

ALTER TABLE permit_events
    ADD COLUMN IF NOT EXISTS "ConfirmationMethod" character varying(40) NULL,
    ADD COLUMN IF NOT EXISTS "SessionId" uuid NULL;

-- Cutover: PIN-free lifecycle confirmation when Phase 4A sign-off UX is deployed.
INSERT INTO permit_policies ("Key", "Enabled")
VALUES ('RequirePinForLifecycleSignOff', FALSE)
ON CONFLICT ("Key") DO UPDATE SET "Enabled" = FALSE;

DO $$
BEGIN
    IF EXISTS (
        SELECT 1
        FROM information_schema.tables
        WHERE table_schema = 'public'
          AND table_name = '__EFMigrationsHistory'
    ) THEN
        INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
        VALUES ('20261211215654_Phase4AAccountableSignOffs', '9.0.0')
        ON CONFLICT ("MigrationId") DO NOTHING;
    END IF;
END $$;

COMMIT;
