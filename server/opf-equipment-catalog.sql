START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211174902_OpfEquipmentCatalog') THEN
    CREATE TABLE opf_equipment (
        "Id" uuid NOT NULL,
        "EquipmentNumber" character varying(80) NOT NULL,
        "Description" character varying(500),
        "FunctLocation" character varying(160),
        "Active" boolean NOT NULL,
        "SyncedAt" timestamptz NOT NULL,
        CONSTRAINT "PK_opf_equipment" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211174902_OpfEquipmentCatalog') THEN
    CREATE TABLE opf_equipment_commands (
        "Id" uuid NOT NULL,
        "Kind" character varying(40) NOT NULL,
        "Status" character varying(40) NOT NULL,
        "RequestedBy" uuid,
        "RequestedAt" timestamptz NOT NULL,
        "StartedAt" timestamptz,
        "CompletedAt" timestamptz,
        "ResultCode" character varying(80),
        "ResultSummary" character varying(200),
        CONSTRAINT "PK_opf_equipment_commands" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211174902_OpfEquipmentCatalog') THEN
    CREATE TABLE opf_equipment_integration_status (
        "Id" integer NOT NULL,
        "SqlServerConnectionState" character varying(40) NOT NULL,
        "CatalogState" character varying(40) NOT NULL,
        "LastSuccessfulRefreshAt" timestamptz,
        "EquipmentCount" integer NOT NULL,
        "LastErrorCode" character varying(80),
        "LastErrorSummary" character varying(200),
        "LastCheckAt" timestamptz,
        "LastAttemptAt" timestamptz,
        "UpdatedAt" timestamptz NOT NULL,
        CONSTRAINT "PK_opf_equipment_integration_status" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211174902_OpfEquipmentCatalog') THEN
    CREATE TABLE opf_equipment_sync_runs (
        "Id" uuid NOT NULL,
        "Kind" character varying(40) NOT NULL,
        "Outcome" character varying(40) NOT NULL,
        "RowsRead" integer NOT NULL,
        "RowsUpserted" integer NOT NULL,
        "ErrorCode" character varying(80),
        "ErrorSummary" character varying(200),
        "StartedAt" timestamptz NOT NULL,
        "CompletedAt" timestamptz,
        CONSTRAINT "PK_opf_equipment_sync_runs" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211174902_OpfEquipmentCatalog') THEN
    INSERT INTO opf_equipment_integration_status ("Id", "CatalogState", "EquipmentCount", "LastAttemptAt", "LastCheckAt", "LastErrorCode", "LastErrorSummary", "LastSuccessfulRefreshAt", "SqlServerConnectionState", "UpdatedAt")
    VALUES (1, 'NEVER_SYNCED', 0, NULL, NULL, NULL, NULL, NULL, 'UNKNOWN', TIMESTAMPTZ '2026-12-11T00:00:00+00:00');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211174902_OpfEquipmentCatalog') THEN
    CREATE INDEX "IX_opf_equipment_Active" ON opf_equipment ("Active");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211174902_OpfEquipmentCatalog') THEN
    CREATE INDEX "IX_opf_equipment_Description" ON opf_equipment ("Description");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211174902_OpfEquipmentCatalog') THEN
    CREATE UNIQUE INDEX "IX_opf_equipment_EquipmentNumber" ON opf_equipment ("EquipmentNumber");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211174902_OpfEquipmentCatalog') THEN
    CREATE INDEX "IX_opf_equipment_commands_Status_RequestedAt" ON opf_equipment_commands ("Status", "RequestedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211174902_OpfEquipmentCatalog') THEN
    CREATE INDEX "IX_opf_equipment_sync_runs_StartedAt" ON opf_equipment_sync_runs ("StartedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211174902_OpfEquipmentCatalog') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261211174902_OpfEquipmentCatalog', '9.0.16');
    END IF;
END $EF$;
COMMIT;

