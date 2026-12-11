START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261028170510_PlantPermittingWorkflow') THEN
    ALTER TABLE ppe_definitions ADD "Classification" character varying(40) NOT NULL DEFAULT 'ADDITIONAL';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261028170510_PlantPermittingWorkflow') THEN
    ALTER TABLE permits ADD "AdminReviewState" character varying(40) NOT NULL DEFAULT 'NONE';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261028170510_PlantPermittingWorkflow') THEN
    ALTER TABLE permits ADD "EquipmentTag" character varying(80);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261028170510_PlantPermittingWorkflow') THEN
    ALTER TABLE permits ADD "ReviewedAt" timestamptz;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261028170510_PlantPermittingWorkflow') THEN
    ALTER TABLE permits ADD "ReviewedBy" uuid;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261028170510_PlantPermittingWorkflow') THEN
    CREATE TABLE permit_closeout_items (
        "Id" uuid NOT NULL,
        "PermitId" uuid NOT NULL,
        "Code" character varying(40) NOT NULL,
        "Completed" boolean NOT NULL,
        "NotApplicable" boolean NOT NULL,
        CONSTRAINT "PK_permit_closeout_items" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_permit_closeout_items_permits_PermitId" FOREIGN KEY ("PermitId") REFERENCES permits ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261028170510_PlantPermittingWorkflow') THEN
    UPDATE permit_policies SET "Enabled" = TRUE
    WHERE "Key" = 'AllowSelfAuthorization';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261028170510_PlantPermittingWorkflow') THEN
    INSERT INTO roles ("Id", "Name")
    VALUES ('a0000009-0000-4000-8000-000000000009', 'CLOSED_PERMIT_REVIEWER');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261028170510_PlantPermittingWorkflow') THEN
    CREATE UNIQUE INDEX "IX_permit_closeout_items_PermitId_Code" ON permit_closeout_items ("PermitId", "Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261028170510_PlantPermittingWorkflow') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261028170510_PlantPermittingWorkflow', '9.0.16');
    END IF;
END $EF$;
COMMIT;

