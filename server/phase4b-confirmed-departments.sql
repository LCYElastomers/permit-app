-- Confirmed LCY departments for Company Type = LCY.
-- Idempotent companion to EF migration Phase4BConfirmedDepartments.
-- Do not apply automatically from the desktop app. Apply with DBA/ops process.

BEGIN;

-- Upsert the four confirmed departments (stable codes).
INSERT INTO department_definitions ("Id", "Code", "Name", "Description", "Enabled", "DisplayOrder", "IsPlaceholder", "CreatedAt")
VALUES
  ('d1000001-0001-4000-8000-000000000001', 'MECH', 'Mechanical', 'Confirmed LCY department', TRUE, 10, FALSE, TIMESTAMPTZ '2026-12-14 00:00:00+00'),
  ('d1000001-0001-4000-8000-000000000002', 'CIVIL', 'Civil', 'Confirmed LCY department', TRUE, 20, FALSE, TIMESTAMPTZ '2026-12-14 00:00:00+00'),
  ('d1000001-0001-4000-8000-000000000003', 'IE', 'I&E', 'Confirmed LCY department', TRUE, 30, FALSE, TIMESTAMPTZ '2026-12-14 00:00:00+00'),
  ('d1000001-0001-4000-8000-000000000004', 'ENG', 'Engineering', 'Confirmed LCY department', TRUE, 40, FALSE, TIMESTAMPTZ '2026-12-14 00:00:00+00')
ON CONFLICT ("Code") DO UPDATE SET
  "Name" = EXCLUDED."Name",
  "Description" = EXCLUDED."Description",
  "Enabled" = TRUE,
  "DisplayOrder" = EXCLUDED."DisplayOrder",
  "IsPlaceholder" = FALSE,
  "UpdatedAt" = TIMESTAMPTZ '2026-12-14 00:00:00+00';

-- Deactivate obsolete development/sample department rows (do not delete).
UPDATE department_definitions
SET
  "Enabled" = FALSE,
  "UpdatedAt" = TIMESTAMPTZ '2026-12-14 00:00:00+00'
WHERE "Code" IN ('OPS', 'MAINT', 'OTHER')
   OR ("Code" NOT IN ('MECH', 'CIVIL', 'IE', 'ENG') AND "Enabled" = TRUE);

DO $$
BEGIN
    IF EXISTS (
        SELECT 1
        FROM information_schema.tables
        WHERE table_schema = 'public'
          AND table_name = '__EFMigrationsHistory'
    ) THEN
        INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
        VALUES ('20261214142918_Phase4BConfirmedDepartments', '9.0.0')
        ON CONFLICT ("MigrationId") DO NOTHING;
    END IF;
END $$;

COMMIT;
