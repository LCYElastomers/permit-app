CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE TABLE areas (
        "Id" uuid NOT NULL,
        "Name" character varying(120) NOT NULL,
        CONSTRAINT "PK_areas" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE TABLE contractors (
        "Id" uuid NOT NULL,
        "Name" character varying(160) NOT NULL,
        CONSTRAINT "PK_contractors" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE TABLE devices (
        "Id" uuid NOT NULL,
        "Name" character varying(120) NOT NULL,
        "LastSeenAt" timestamptz,
        CONSTRAINT "PK_devices" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE TABLE roles (
        "Id" uuid NOT NULL,
        "Name" character varying(80) NOT NULL,
        CONSTRAINT "PK_roles" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE TABLE sync_events (
        "Id" uuid NOT NULL,
        "DeviceId" uuid,
        "PermitId" uuid,
        "EventType" character varying(40) NOT NULL,
        "ReceivedAt" timestamptz NOT NULL,
        CONSTRAINT "PK_sync_events" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE TABLE users (
        "Id" uuid NOT NULL,
        "Username" character varying(80) NOT NULL,
        "DisplayName" character varying(160) NOT NULL,
        "Email" character varying(200) NOT NULL,
        "AuthProvider" character varying(16) NOT NULL,
        "ExternalSubjectId" character varying(200),
        "Enabled" boolean NOT NULL,
        "CreatedAt" timestamptz NOT NULL,
        CONSTRAINT "PK_users" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE TABLE equipment (
        "Id" uuid NOT NULL,
        "AreaId" uuid NOT NULL,
        "Tag" character varying(80) NOT NULL,
        "Name" character varying(160) NOT NULL,
        CONSTRAINT "PK_equipment" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_equipment_areas_AreaId" FOREIGN KEY ("AreaId") REFERENCES areas ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE TABLE user_roles (
        "UserId" uuid NOT NULL,
        "RoleId" uuid NOT NULL,
        CONSTRAINT "PK_user_roles" PRIMARY KEY ("UserId", "RoleId"),
        CONSTRAINT "FK_user_roles_roles_RoleId" FOREIGN KEY ("RoleId") REFERENCES roles ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_user_roles_users_UserId" FOREIGN KEY ("UserId") REFERENCES users ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE TABLE permits (
        "Id" uuid NOT NULL,
        "PermitNumber" character varying(32) NOT NULL,
        "PermitType" character varying(40) NOT NULL,
        "Status" character varying(40) NOT NULL,
        "AreaId" uuid NOT NULL,
        "EquipmentId" uuid,
        "WorkOrder" character varying(40) NOT NULL,
        "JobDescription" character varying(2000) NOT NULL,
        "CompanyType" character varying(40) NOT NULL,
        "ContractorId" uuid,
        "CreatedBy" uuid NOT NULL,
        "CreatedAt" timestamptz NOT NULL,
        "UpdatedAt" timestamptz NOT NULL,
        "PlannedStart" timestamptz NOT NULL,
        "ExpiresAt" timestamptz NOT NULL,
        "ActivatedAt" timestamptz,
        "ClosedAt" timestamptz,
        "CurrentRevision" integer NOT NULL,
        CONSTRAINT "PK_permits" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_permits_areas_AreaId" FOREIGN KEY ("AreaId") REFERENCES areas ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_permits_contractors_ContractorId" FOREIGN KEY ("ContractorId") REFERENCES contractors ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_permits_equipment_EquipmentId" FOREIGN KEY ("EquipmentId") REFERENCES equipment ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_permits_users_CreatedBy" FOREIGN KEY ("CreatedBy") REFERENCES users ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE TABLE atmospheric_tests (
        "Id" uuid NOT NULL,
        "PermitId" uuid NOT NULL,
        "ModuleId" uuid,
        "TestedAt" timestamptz NOT NULL,
        "OxygenPercent" numeric(5,2),
        "LelPercent" numeric(5,2),
        "CarbonMonoxidePpm" numeric(8,2),
        "TesterUserId" uuid,
        "Result" character varying(40) NOT NULL,
        "Notes" character varying(500),
        CONSTRAINT "PK_atmospheric_tests" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_atmospheric_tests_permits_PermitId" FOREIGN KEY ("PermitId") REFERENCES permits ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE TABLE attachments (
        "Id" uuid NOT NULL,
        "PermitId" uuid NOT NULL,
        "PermitRevisionId" uuid,
        "OriginalFilename" character varying(260) NOT NULL,
        "StoredFilename" character varying(80) NOT NULL,
        "StorageProvider" character varying(40) NOT NULL,
        "StorageKey" character varying(300) NOT NULL,
        "MimeType" character varying(120) NOT NULL,
        "FileSize" bigint NOT NULL,
        "Sha256" character varying(64) NOT NULL,
        "CreatedBy" uuid NOT NULL,
        "CreatedAt" timestamptz NOT NULL,
        "SupersededBy" uuid,
        CONSTRAINT "PK_attachments" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_attachments_permits_PermitId" FOREIGN KEY ("PermitId") REFERENCES permits ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE TABLE isolations (
        "Id" uuid NOT NULL,
        "PermitId" uuid NOT NULL,
        "ModuleId" uuid,
        "Plan" character varying(80) NOT NULL,
        "LockBox" character varying(80),
        "ZeroEnergyVerifiedAt" timestamptz,
        "VerifiedBy" uuid,
        CONSTRAINT "PK_isolations" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_isolations_permits_PermitId" FOREIGN KEY ("PermitId") REFERENCES permits ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE TABLE permit_approvals (
        "Id" uuid NOT NULL,
        "PermitId" uuid NOT NULL,
        "RoleName" character varying(80) NOT NULL,
        "UserId" uuid,
        "Decision" character varying(40) NOT NULL,
        "DecidedAt" timestamptz,
        CONSTRAINT "PK_permit_approvals" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_permit_approvals_permits_PermitId" FOREIGN KEY ("PermitId") REFERENCES permits ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE TABLE permit_closures (
        "Id" uuid NOT NULL,
        "PermitId" uuid NOT NULL,
        "ClosedAt" timestamptz NOT NULL,
        "ClosedBy" uuid NOT NULL,
        "Notes" character varying(500),
        CONSTRAINT "PK_permit_closures" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_permit_closures_permits_PermitId" FOREIGN KEY ("PermitId") REFERENCES permits ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE TABLE permit_controls (
        "Id" uuid NOT NULL,
        "PermitId" uuid NOT NULL,
        "ModuleId" uuid,
        "Label" character varying(160) NOT NULL,
        CONSTRAINT "PK_permit_controls" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_permit_controls_permits_PermitId" FOREIGN KEY ("PermitId") REFERENCES permits ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE TABLE permit_events (
        "Id" uuid NOT NULL,
        "PermitId" uuid NOT NULL,
        "PermitRevision" integer NOT NULL,
        "EventType" character varying(40) NOT NULL,
        "OccurredAt" timestamptz NOT NULL,
        "RecordedAt" timestamptz NOT NULL,
        "UserId" uuid,
        "DeviceId" uuid,
        "Payload" jsonb,
        "SyncSource" character varying(40) NOT NULL,
        CONSTRAINT "PK_permit_events" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_permit_events_permits_PermitId" FOREIGN KEY ("PermitId") REFERENCES permits ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE TABLE permit_extensions (
        "Id" uuid NOT NULL,
        "PermitId" uuid NOT NULL,
        "PreviousExpiresAt" timestamptz NOT NULL,
        "NewExpiresAt" timestamptz NOT NULL,
        "ExtendedAt" timestamptz NOT NULL,
        "ExtendedBy" uuid NOT NULL,
        CONSTRAINT "PK_permit_extensions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_permit_extensions_permits_PermitId" FOREIGN KEY ("PermitId") REFERENCES permits ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE TABLE permit_hazards (
        "Id" uuid NOT NULL,
        "PermitId" uuid NOT NULL,
        "ModuleId" uuid,
        "Label" character varying(160) NOT NULL,
        CONSTRAINT "PK_permit_hazards" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_permit_hazards_permits_PermitId" FOREIGN KEY ("PermitId") REFERENCES permits ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE TABLE permit_modules (
        "Id" uuid NOT NULL,
        "PermitId" uuid NOT NULL,
        "Kind" character varying(40) NOT NULL,
        "Required" boolean NOT NULL,
        CONSTRAINT "PK_permit_modules" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_permit_modules_permits_PermitId" FOREIGN KEY ("PermitId") REFERENCES permits ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE TABLE permit_participants (
        "Id" uuid NOT NULL,
        "PermitId" uuid NOT NULL,
        "RoleName" character varying(80) NOT NULL,
        "UserId" uuid,
        "DisplayName" character varying(160) NOT NULL,
        CONSTRAINT "PK_permit_participants" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_permit_participants_permits_PermitId" FOREIGN KEY ("PermitId") REFERENCES permits ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE TABLE permit_ppe (
        "Id" uuid NOT NULL,
        "PermitId" uuid NOT NULL,
        "Label" character varying(160) NOT NULL,
        CONSTRAINT "PK_permit_ppe" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_permit_ppe_permits_PermitId" FOREIGN KEY ("PermitId") REFERENCES permits ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE TABLE permit_reauthorizations (
        "Id" uuid NOT NULL,
        "PermitId" uuid NOT NULL,
        "ReauthorizedAt" timestamptz NOT NULL,
        "ReauthorizedBy" uuid NOT NULL,
        CONSTRAINT "PK_permit_reauthorizations" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_permit_reauthorizations_permits_PermitId" FOREIGN KEY ("PermitId") REFERENCES permits ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE TABLE permit_revisions (
        "Id" uuid NOT NULL,
        "PermitId" uuid NOT NULL,
        "Number" integer NOT NULL,
        "CreatedBy" uuid NOT NULL,
        "CreatedAt" timestamptz NOT NULL,
        CONSTRAINT "PK_permit_revisions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_permit_revisions_permits_PermitId" FOREIGN KEY ("PermitId") REFERENCES permits ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE TABLE permit_suspensions (
        "Id" uuid NOT NULL,
        "PermitId" uuid NOT NULL,
        "EventId" uuid,
        "Reason" character varying(500) NOT NULL,
        "SuspendedAt" timestamptz NOT NULL,
        "SuspendedBy" uuid NOT NULL,
        CONSTRAINT "PK_permit_suspensions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_permit_suspensions_permits_PermitId" FOREIGN KEY ("PermitId") REFERENCES permits ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_areas_Name" ON areas ("Name");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE INDEX "IX_atmospheric_tests_PermitId_TestedAt" ON atmospheric_tests ("PermitId", "TestedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE INDEX "IX_attachments_PermitId" ON attachments ("PermitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE INDEX "IX_equipment_AreaId" ON equipment ("AreaId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE INDEX "IX_equipment_Tag" ON equipment ("Tag");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE INDEX "IX_isolations_PermitId" ON isolations ("PermitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE INDEX "IX_permit_approvals_PermitId" ON permit_approvals ("PermitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_permit_closures_PermitId" ON permit_closures ("PermitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE INDEX "IX_permit_controls_PermitId" ON permit_controls ("PermitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE INDEX "IX_permit_events_PermitId_OccurredAt" ON permit_events ("PermitId", "OccurredAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE INDEX "IX_permit_extensions_PermitId" ON permit_extensions ("PermitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE INDEX "IX_permit_hazards_PermitId" ON permit_hazards ("PermitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE INDEX "IX_permit_modules_PermitId_Kind" ON permit_modules ("PermitId", "Kind");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE INDEX "IX_permit_participants_PermitId" ON permit_participants ("PermitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE INDEX "IX_permit_ppe_PermitId" ON permit_ppe ("PermitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE INDEX "IX_permit_reauthorizations_PermitId" ON permit_reauthorizations ("PermitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_permit_revisions_PermitId_Number" ON permit_revisions ("PermitId", "Number");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE INDEX "IX_permit_suspensions_PermitId" ON permit_suspensions ("PermitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE INDEX "IX_permits_AreaId" ON permits ("AreaId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE INDEX "IX_permits_ClosedAt" ON permits ("ClosedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE INDEX "IX_permits_ContractorId" ON permits ("ContractorId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE INDEX "IX_permits_CreatedAt" ON permits ("CreatedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE INDEX "IX_permits_CreatedBy" ON permits ("CreatedBy");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE INDEX "IX_permits_EquipmentId" ON permits ("EquipmentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_permits_PermitNumber" ON permits ("PermitNumber");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE INDEX "IX_permits_PermitType" ON permits ("PermitType");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE INDEX "IX_permits_Status" ON permits ("Status");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE INDEX "IX_permits_WorkOrder" ON permits ("WorkOrder");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_roles_Name" ON roles ("Name");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE INDEX "IX_sync_events_ReceivedAt" ON sync_events ("ReceivedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE INDEX "IX_user_roles_RoleId" ON user_roles ("RoleId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    CREATE UNIQUE INDEX "IX_users_Username" ON users ("Username");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022141738_InitialFoundation') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261022141738_InitialFoundation', '9.0.16');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022194128_GeneralWorkPermitSync') THEN
    ALTER TABLE permits ALTER COLUMN "PlannedStart" DROP NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022194128_GeneralWorkPermitSync') THEN
    ALTER TABLE permits ALTER COLUMN "ExpiresAt" DROP NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022194128_GeneralWorkPermitSync') THEN
    ALTER TABLE permits ALTER COLUMN "CreatedBy" DROP NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022194128_GeneralWorkPermitSync') THEN
    ALTER TABLE permits ALTER COLUMN "AreaId" DROP NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022194128_GeneralWorkPermitSync') THEN
    ALTER TABLE permit_revisions ALTER COLUMN "CreatedBy" DROP NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022194128_GeneralWorkPermitSync') THEN
    CREATE TABLE permit_number_counters (
        "Year" integer NOT NULL,
        "LastValue" integer NOT NULL,
        CONSTRAINT "PK_permit_number_counters" PRIMARY KEY ("Year")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022194128_GeneralWorkPermitSync') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261022194128_GeneralWorkPermitSync', '9.0.16');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022210547_PermitPdfExport') THEN
    CREATE TABLE permit_exports (
        "Id" uuid NOT NULL,
        "PermitId" uuid NOT NULL,
        "PermitRevision" integer NOT NULL,
        "ExportType" character varying(40) NOT NULL,
        "StorageKey" character varying(300) NOT NULL,
        "MimeType" character varying(120) NOT NULL,
        "FileSize" bigint NOT NULL,
        "Sha256" character varying(64) NOT NULL,
        "GeneratedAt" timestamptz NOT NULL,
        "GeneratedBy" uuid,
        "DocumentClassification" character varying(40) NOT NULL,
        CONSTRAINT "PK_permit_exports" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_permit_exports_permits_PermitId" FOREIGN KEY ("PermitId") REFERENCES permits ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022210547_PermitPdfExport') THEN
    CREATE INDEX "IX_permit_exports_PermitId" ON permit_exports ("PermitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261022210547_PermitPdfExport') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261022210547_PermitPdfExport', '9.0.16');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023135833_PermitModuleFacts') THEN
    CREATE TABLE permit_module_facts (
        "Id" uuid NOT NULL,
        "PermitId" uuid NOT NULL,
        "ModuleKind" character varying(40) NOT NULL,
        "Name" character varying(80) NOT NULL,
        "Value" character varying(500) NOT NULL,
        CONSTRAINT "PK_permit_module_facts" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_permit_module_facts_permits_PermitId" FOREIGN KEY ("PermitId") REFERENCES permits ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023135833_PermitModuleFacts') THEN
    CREATE UNIQUE INDEX "IX_permit_module_facts_PermitId_ModuleKind_Name" ON permit_module_facts ("PermitId", "ModuleKind", "Name");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023135833_PermitModuleFacts') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261023135833_PermitModuleFacts', '9.0.16');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    ALTER TABLE user_roles DROP CONSTRAINT "FK_user_roles_roles_RoleId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    ALTER TABLE user_roles DROP CONSTRAINT "FK_user_roles_users_UserId";
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    ALTER TABLE users ADD "Department" character varying(120);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    ALTER TABLE users ADD "JobTitle" character varying(120) NOT NULL DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    ALTER TABLE users ADD "PermitUserCode" character varying(16) NOT NULL DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    ALTER TABLE users ADD "PersonnelCode" character varying(40) NOT NULL DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    ALTER TABLE users ADD "PersonnelReference" character varying(40) NOT NULL DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    ALTER TABLE users ADD "UpdatedAt" timestamptz;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    ALTER TABLE users ADD "WindowsDomain" character varying(80) NOT NULL DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    ALTER TABLE users ADD "WindowsUsername" character varying(80) NOT NULL DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    ALTER TABLE permit_events ADD "ActingRole" character varying(40);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    ALTER TABLE permit_events ADD "DisplayNameSnapshot" character varying(160);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    ALTER TABLE permit_events ADD "JobTitleSnapshot" character varying(120);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    ALTER TABLE permit_events ADD "PermitUserCodeSnapshot" character varying(16);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    ALTER TABLE permit_events ADD "WindowsUsernameSnapshot" character varying(80);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    ALTER TABLE permit_approvals ADD "ActingRole" character varying(40);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    ALTER TABLE permit_approvals ADD "DisplayNameSnapshot" character varying(160);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    ALTER TABLE permit_approvals ADD "JobTitleSnapshot" character varying(120);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    ALTER TABLE permit_approvals ADD "PermitRevision" integer NOT NULL DEFAULT 0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    ALTER TABLE permit_approvals ADD "PermitUserCodeSnapshot" character varying(16);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    ALTER TABLE permit_approvals ADD "WindowsUsernameSnapshot" character varying(80);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    CREATE TABLE credential_audits (
        "Id" uuid NOT NULL,
        "EventType" character varying(40) NOT NULL,
        "TargetUserId" uuid NOT NULL,
        "PerformedByUserId" uuid NOT NULL,
        "OccurredAt" timestamptz NOT NULL,
        "DeviceId" uuid,
        "ReasonCode" character varying(80),
        CONSTRAINT "PK_credential_audits" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_credential_audits_users_PerformedByUserId" FOREIGN KEY ("PerformedByUserId") REFERENCES users ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_credential_audits_users_TargetUserId" FOREIGN KEY ("TargetUserId") REFERENCES users ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    CREATE TABLE permit_policies (
        "Key" character varying(80) NOT NULL,
        "Enabled" boolean NOT NULL,
        CONSTRAINT "PK_permit_policies" PRIMARY KEY ("Key")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    CREATE TABLE user_code_counters (
        "Id" integer GENERATED BY DEFAULT AS IDENTITY,
        "LastValue" integer NOT NULL,
        CONSTRAINT "PK_user_code_counters" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    CREATE TABLE user_credentials (
        "Id" uuid NOT NULL,
        "UserId" uuid NOT NULL,
        "State" character varying(32) NOT NULL,
        "ResumeState" character varying(32),
        "PinHash" character varying(400),
        "FailedAttempts" integer NOT NULL,
        "LockedUntil" timestamptz,
        "PinChangedAt" timestamptz,
        "CreatedAt" timestamptz NOT NULL,
        "UpdatedAt" timestamptz,
        CONSTRAINT "PK_user_credentials" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_user_credentials_users_UserId" FOREIGN KEY ("UserId") REFERENCES users ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    CREATE TABLE user_pin_history (
        "Id" uuid NOT NULL,
        "UserId" uuid NOT NULL,
        "PinHash" character varying(400) NOT NULL,
        "CreatedAt" timestamptz NOT NULL,
        CONSTRAINT "PK_user_pin_history" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_user_pin_history_users_UserId" FOREIGN KEY ("UserId") REFERENCES users ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    CREATE TABLE user_qualifications (
        "Id" uuid NOT NULL,
        "UserId" uuid NOT NULL,
        "QualificationType" character varying(40) NOT NULL,
        "EffectiveDate" timestamptz,
        "ExpirationDate" timestamptz,
        "Enabled" boolean NOT NULL,
        "VerifiedByUserId" uuid,
        "Notes" character varying(400),
        "CreatedAt" timestamptz NOT NULL,
        "UpdatedAt" timestamptz,
        CONSTRAINT "PK_user_qualifications" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_user_qualifications_users_UserId" FOREIGN KEY ("UserId") REFERENCES users ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    CREATE TABLE user_sessions (
        "Id" uuid NOT NULL,
        "UserId" uuid NOT NULL,
        "TokenHash" character varying(64) NOT NULL,
        "CreatedAt" timestamptz NOT NULL,
        "ExpiresAt" timestamptz NOT NULL,
        "RevokedAt" timestamptz,
        CONSTRAINT "PK_user_sessions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_user_sessions_users_UserId" FOREIGN KEY ("UserId") REFERENCES users ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    INSERT INTO permit_policies ("Key", "Enabled")
    VALUES ('AllowSelfAuthorization', FALSE);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    INSERT INTO roles ("Id", "Name")
    VALUES ('a0000001-0000-4000-8000-000000000001', 'SUPER_ADMIN');
    INSERT INTO roles ("Id", "Name")
    VALUES ('a0000002-0000-4000-8000-000000000002', 'ADMIN');
    INSERT INTO roles ("Id", "Name")
    VALUES ('a0000003-0000-4000-8000-000000000003', 'REQUESTER');
    INSERT INTO roles ("Id", "Name")
    VALUES ('a0000004-0000-4000-8000-000000000004', 'PERMIT_AUTHORIZER');
    INSERT INTO roles ("Id", "Name")
    VALUES ('a0000005-0000-4000-8000-000000000005', 'SHIFT_SUPERVISOR');
    INSERT INTO roles ("Id", "Name")
    VALUES ('a0000006-0000-4000-8000-000000000006', 'CRAFT_RECEIVER');
    INSERT INTO roles ("Id", "Name")
    VALUES ('a0000007-0000-4000-8000-000000000007', 'SAFETY');
    INSERT INTO roles ("Id", "Name")
    VALUES ('a0000008-0000-4000-8000-000000000008', 'VIEWER');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    INSERT INTO user_code_counters ("Id", "LastValue")
    VALUES (1, 8);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    INSERT INTO users ("Id", "AuthProvider", "CreatedAt", "Department", "DisplayName", "Email", "Enabled", "ExternalSubjectId", "JobTitle", "PermitUserCode", "PersonnelCode", "PersonnelReference", "UpdatedAt", "Username", "WindowsDomain", "WindowsUsername")
    VALUES ('b0000001-0000-4000-8000-000000000001', 'LOCAL', TIMESTAMPTZ '2026-10-23T00:00:00+00:00', NULL, 'Bobby Fitzgerald', 'pcu-0001@permit-control.local', TRUE, NULL, 'IT Manager', 'PCU-0001', 'IT', '3100', NULL, 'bobby.fitzgerald', '', 'bobby.fitzgerald');
    INSERT INTO users ("Id", "AuthProvider", "CreatedAt", "Department", "DisplayName", "Email", "Enabled", "ExternalSubjectId", "JobTitle", "PermitUserCode", "PersonnelCode", "PersonnelReference", "UpdatedAt", "Username", "WindowsDomain", "WindowsUsername")
    VALUES ('b0000002-0000-4000-8000-000000000002', 'LOCAL', TIMESTAMPTZ '2026-10-23T00:00:00+00:00', NULL, 'Patrick Grigsby', 'pcu-0002@permit-control.local', TRUE, NULL, 'Day Supervisor', 'PCU-0002', 'SS', '5200', NULL, 'patrick.grigsby', '', 'patrick.grigsby');
    INSERT INTO users ("Id", "AuthProvider", "CreatedAt", "Department", "DisplayName", "Email", "Enabled", "ExternalSubjectId", "JobTitle", "PermitUserCode", "PersonnelCode", "PersonnelReference", "UpdatedAt", "Username", "WindowsDomain", "WindowsUsername")
    VALUES ('b0000003-0000-4000-8000-000000000003', 'LOCAL', TIMESTAMPTZ '2026-10-23T00:00:00+00:00', NULL, 'Mike Distefano', 'pcu-0003@permit-control.local', TRUE, NULL, 'Shift Supervisor', 'PCU-0003', 'SS', '5200', NULL, 'mike.distefano', '', 'mike.distefano');
    INSERT INTO users ("Id", "AuthProvider", "CreatedAt", "Department", "DisplayName", "Email", "Enabled", "ExternalSubjectId", "JobTitle", "PermitUserCode", "PersonnelCode", "PersonnelReference", "UpdatedAt", "Username", "WindowsDomain", "WindowsUsername")
    VALUES ('b0000004-0000-4000-8000-000000000004', 'LOCAL', TIMESTAMPTZ '2026-10-23T00:00:00+00:00', NULL, 'Tommy M Pantoja', 'pcu-0004@permit-control.local', TRUE, NULL, 'Shift Supervisor', 'PCU-0004', 'SS', '5200', NULL, 'tommy.pantoja', '', 'tommy.pantoja');
    INSERT INTO users ("Id", "AuthProvider", "CreatedAt", "Department", "DisplayName", "Email", "Enabled", "ExternalSubjectId", "JobTitle", "PermitUserCode", "PersonnelCode", "PersonnelReference", "UpdatedAt", "Username", "WindowsDomain", "WindowsUsername")
    VALUES ('b0000005-0000-4000-8000-000000000005', 'LOCAL', TIMESTAMPTZ '2026-10-23T00:00:00+00:00', NULL, 'John B. Fugere', 'pcu-0005@permit-control.local', TRUE, NULL, 'Shift Supervisor', 'PCU-0005', 'SS', '5200', NULL, 'john.fugere', '', 'john.fugere');
    INSERT INTO users ("Id", "AuthProvider", "CreatedAt", "Department", "DisplayName", "Email", "Enabled", "ExternalSubjectId", "JobTitle", "PermitUserCode", "PersonnelCode", "PersonnelReference", "UpdatedAt", "Username", "WindowsDomain", "WindowsUsername")
    VALUES ('b0000006-0000-4000-8000-000000000006', 'LOCAL', TIMESTAMPTZ '2026-10-23T00:00:00+00:00', NULL, 'Cody Lane Stanfill', 'pcu-0006@permit-control.local', TRUE, NULL, 'Finishing Board Operator', 'PCU-0006', 'STEPUP', '5200', NULL, 'cody.stanfill', '', 'cody.stanfill');
    INSERT INTO users ("Id", "AuthProvider", "CreatedAt", "Department", "DisplayName", "Email", "Enabled", "ExternalSubjectId", "JobTitle", "PermitUserCode", "PersonnelCode", "PersonnelReference", "UpdatedAt", "Username", "WindowsDomain", "WindowsUsername")
    VALUES ('b0000007-0000-4000-8000-000000000007', 'LOCAL', TIMESTAMPTZ '2026-10-23T00:00:00+00:00', NULL, 'Myral Niemtschk', 'pcu-0007@permit-control.local', TRUE, NULL, 'Finishing Board Operator', 'PCU-0007', 'STEPUP', '5200', NULL, 'myral.niemtschk', '', 'myral.niemtschk');
    INSERT INTO users ("Id", "AuthProvider", "CreatedAt", "Department", "DisplayName", "Email", "Enabled", "ExternalSubjectId", "JobTitle", "PermitUserCode", "PersonnelCode", "PersonnelReference", "UpdatedAt", "Username", "WindowsDomain", "WindowsUsername")
    VALUES ('b0000008-0000-4000-8000-000000000008', 'LOCAL', TIMESTAMPTZ '2026-10-23T00:00:00+00:00', NULL, 'Angie Balderaz', 'pcu-0008@permit-control.local', TRUE, NULL, 'Reaction Board Operator', 'PCU-0008', 'RBOP', '5200', NULL, 'angie.balderaz', '', 'angie.balderaz');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    INSERT INTO user_credentials ("Id", "CreatedAt", "FailedAttempts", "LockedUntil", "PinChangedAt", "PinHash", "ResumeState", "State", "UpdatedAt", "UserId")
    VALUES ('c0000001-0000-4000-8000-000000000001', TIMESTAMPTZ '2026-10-23T00:00:00+00:00', 0, NULL, NULL, NULL, NULL, 'NOT_ENROLLED', NULL, 'b0000001-0000-4000-8000-000000000001');
    INSERT INTO user_credentials ("Id", "CreatedAt", "FailedAttempts", "LockedUntil", "PinChangedAt", "PinHash", "ResumeState", "State", "UpdatedAt", "UserId")
    VALUES ('c0000002-0000-4000-8000-000000000002', TIMESTAMPTZ '2026-10-23T00:00:00+00:00', 0, NULL, NULL, NULL, NULL, 'NOT_ENROLLED', NULL, 'b0000002-0000-4000-8000-000000000002');
    INSERT INTO user_credentials ("Id", "CreatedAt", "FailedAttempts", "LockedUntil", "PinChangedAt", "PinHash", "ResumeState", "State", "UpdatedAt", "UserId")
    VALUES ('c0000003-0000-4000-8000-000000000003', TIMESTAMPTZ '2026-10-23T00:00:00+00:00', 0, NULL, NULL, NULL, NULL, 'NOT_ENROLLED', NULL, 'b0000003-0000-4000-8000-000000000003');
    INSERT INTO user_credentials ("Id", "CreatedAt", "FailedAttempts", "LockedUntil", "PinChangedAt", "PinHash", "ResumeState", "State", "UpdatedAt", "UserId")
    VALUES ('c0000004-0000-4000-8000-000000000004', TIMESTAMPTZ '2026-10-23T00:00:00+00:00', 0, NULL, NULL, NULL, NULL, 'NOT_ENROLLED', NULL, 'b0000004-0000-4000-8000-000000000004');
    INSERT INTO user_credentials ("Id", "CreatedAt", "FailedAttempts", "LockedUntil", "PinChangedAt", "PinHash", "ResumeState", "State", "UpdatedAt", "UserId")
    VALUES ('c0000005-0000-4000-8000-000000000005', TIMESTAMPTZ '2026-10-23T00:00:00+00:00', 0, NULL, NULL, NULL, NULL, 'NOT_ENROLLED', NULL, 'b0000005-0000-4000-8000-000000000005');
    INSERT INTO user_credentials ("Id", "CreatedAt", "FailedAttempts", "LockedUntil", "PinChangedAt", "PinHash", "ResumeState", "State", "UpdatedAt", "UserId")
    VALUES ('c0000006-0000-4000-8000-000000000006', TIMESTAMPTZ '2026-10-23T00:00:00+00:00', 0, NULL, NULL, NULL, NULL, 'NOT_ENROLLED', NULL, 'b0000006-0000-4000-8000-000000000006');
    INSERT INTO user_credentials ("Id", "CreatedAt", "FailedAttempts", "LockedUntil", "PinChangedAt", "PinHash", "ResumeState", "State", "UpdatedAt", "UserId")
    VALUES ('c0000007-0000-4000-8000-000000000007', TIMESTAMPTZ '2026-10-23T00:00:00+00:00', 0, NULL, NULL, NULL, NULL, 'NOT_ENROLLED', NULL, 'b0000007-0000-4000-8000-000000000007');
    INSERT INTO user_credentials ("Id", "CreatedAt", "FailedAttempts", "LockedUntil", "PinChangedAt", "PinHash", "ResumeState", "State", "UpdatedAt", "UserId")
    VALUES ('c0000008-0000-4000-8000-000000000008', TIMESTAMPTZ '2026-10-23T00:00:00+00:00', 0, NULL, NULL, NULL, NULL, 'NOT_ENROLLED', NULL, 'b0000008-0000-4000-8000-000000000008');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    INSERT INTO user_roles ("RoleId", "UserId")
    VALUES ('a0000001-0000-4000-8000-000000000001', 'b0000001-0000-4000-8000-000000000001');
    INSERT INTO user_roles ("RoleId", "UserId")
    VALUES ('a0000003-0000-4000-8000-000000000003', 'b0000002-0000-4000-8000-000000000002');
    INSERT INTO user_roles ("RoleId", "UserId")
    VALUES ('a0000004-0000-4000-8000-000000000004', 'b0000002-0000-4000-8000-000000000002');
    INSERT INTO user_roles ("RoleId", "UserId")
    VALUES ('a0000005-0000-4000-8000-000000000005', 'b0000002-0000-4000-8000-000000000002');
    INSERT INTO user_roles ("RoleId", "UserId")
    VALUES ('a0000003-0000-4000-8000-000000000003', 'b0000003-0000-4000-8000-000000000003');
    INSERT INTO user_roles ("RoleId", "UserId")
    VALUES ('a0000004-0000-4000-8000-000000000004', 'b0000003-0000-4000-8000-000000000003');
    INSERT INTO user_roles ("RoleId", "UserId")
    VALUES ('a0000005-0000-4000-8000-000000000005', 'b0000003-0000-4000-8000-000000000003');
    INSERT INTO user_roles ("RoleId", "UserId")
    VALUES ('a0000003-0000-4000-8000-000000000003', 'b0000004-0000-4000-8000-000000000004');
    INSERT INTO user_roles ("RoleId", "UserId")
    VALUES ('a0000004-0000-4000-8000-000000000004', 'b0000004-0000-4000-8000-000000000004');
    INSERT INTO user_roles ("RoleId", "UserId")
    VALUES ('a0000005-0000-4000-8000-000000000005', 'b0000004-0000-4000-8000-000000000004');
    INSERT INTO user_roles ("RoleId", "UserId")
    VALUES ('a0000003-0000-4000-8000-000000000003', 'b0000005-0000-4000-8000-000000000005');
    INSERT INTO user_roles ("RoleId", "UserId")
    VALUES ('a0000004-0000-4000-8000-000000000004', 'b0000005-0000-4000-8000-000000000005');
    INSERT INTO user_roles ("RoleId", "UserId")
    VALUES ('a0000005-0000-4000-8000-000000000005', 'b0000005-0000-4000-8000-000000000005');
    INSERT INTO user_roles ("RoleId", "UserId")
    VALUES ('a0000003-0000-4000-8000-000000000003', 'b0000006-0000-4000-8000-000000000006');
    INSERT INTO user_roles ("RoleId", "UserId")
    VALUES ('a0000004-0000-4000-8000-000000000004', 'b0000006-0000-4000-8000-000000000006');
    INSERT INTO user_roles ("RoleId", "UserId")
    VALUES ('a0000003-0000-4000-8000-000000000003', 'b0000007-0000-4000-8000-000000000007');
    INSERT INTO user_roles ("RoleId", "UserId")
    VALUES ('a0000004-0000-4000-8000-000000000004', 'b0000007-0000-4000-8000-000000000007');
    INSERT INTO user_roles ("RoleId", "UserId")
    VALUES ('a0000003-0000-4000-8000-000000000003', 'b0000008-0000-4000-8000-000000000008');
    INSERT INTO user_roles ("RoleId", "UserId")
    VALUES ('a0000004-0000-4000-8000-000000000004', 'b0000008-0000-4000-8000-000000000008');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    CREATE UNIQUE INDEX "IX_users_PermitUserCode" ON users ("PermitUserCode");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    CREATE UNIQUE INDEX "IX_users_WindowsDomain_WindowsUsername" ON users ("WindowsDomain", "WindowsUsername");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    CREATE INDEX "IX_permit_approvals_UserId" ON permit_approvals ("UserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    CREATE INDEX "IX_credential_audits_PerformedByUserId" ON credential_audits ("PerformedByUserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    CREATE INDEX "IX_credential_audits_TargetUserId_OccurredAt" ON credential_audits ("TargetUserId", "OccurredAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    CREATE UNIQUE INDEX "IX_user_credentials_UserId" ON user_credentials ("UserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    CREATE INDEX "IX_user_pin_history_UserId_CreatedAt" ON user_pin_history ("UserId", "CreatedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    CREATE INDEX "IX_user_qualifications_UserId_QualificationType" ON user_qualifications ("UserId", "QualificationType");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    CREATE UNIQUE INDEX "IX_user_sessions_TokenHash" ON user_sessions ("TokenHash");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    CREATE INDEX "IX_user_sessions_UserId" ON user_sessions ("UserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    ALTER TABLE permit_approvals ADD CONSTRAINT "FK_permit_approvals_users_UserId" FOREIGN KEY ("UserId") REFERENCES users ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    ALTER TABLE user_roles ADD CONSTRAINT "FK_user_roles_roles_RoleId" FOREIGN KEY ("RoleId") REFERENCES roles ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    ALTER TABLE user_roles ADD CONSTRAINT "FK_user_roles_users_UserId" FOREIGN KEY ("UserId") REFERENCES users ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    PERFORM setval(
        pg_get_serial_sequence('user_code_counters', 'Id'),
        GREATEST(
            (SELECT MAX("Id") FROM user_code_counters) + 1,
            nextval(pg_get_serial_sequence('user_code_counters', 'Id'))),
        false);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023145009_UserDirectory') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261023145009_UserDirectory', '9.0.16');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    ALTER TABLE permits ADD "FormConfigurationVersion" integer;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    ALTER TABLE equipment ADD "CreatedAt" timestamptz NOT NULL DEFAULT TIMESTAMPTZ '-infinity';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    ALTER TABLE equipment ADD "Enabled" boolean NOT NULL DEFAULT TRUE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    ALTER TABLE equipment ADD "EquipmentType" character varying(80);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    ALTER TABLE equipment ADD "UpdatedAt" timestamptz;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    ALTER TABLE contractors ADD "CreatedAt" timestamptz NOT NULL DEFAULT TIMESTAMPTZ '-infinity';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    ALTER TABLE contractors ADD "Enabled" boolean NOT NULL DEFAULT TRUE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    ALTER TABLE contractors ADD "ShortName" character varying(40);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    ALTER TABLE contractors ADD "UpdatedAt" timestamptz;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    ALTER TABLE areas ADD "Enabled" boolean NOT NULL DEFAULT TRUE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    ALTER TABLE areas ADD "UpdatedAt" timestamptz;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    CREATE TABLE configuration_audits (
        "Id" uuid NOT NULL,
        "PerformedByUserId" uuid NOT NULL,
        "OccurredAt" timestamptz NOT NULL,
        "EntityType" character varying(40) NOT NULL,
        "EntityId" uuid,
        "Action" character varying(40) NOT NULL,
        "Summary" character varying(200) NOT NULL,
        "DeviceId" uuid,
        CONSTRAINT "PK_configuration_audits" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_configuration_audits_users_PerformedByUserId" FOREIGN KEY ("PerformedByUserId") REFERENCES users ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    CREATE TABLE control_definitions (
        "Id" uuid NOT NULL,
        "Code" character varying(40) NOT NULL,
        "Name" character varying(160) NOT NULL,
        "Description" character varying(500),
        "Enabled" boolean NOT NULL,
        "DisplayOrder" integer NOT NULL,
        "ApplicablePermitTypes" text,
        "CreatedAt" timestamptz NOT NULL,
        "UpdatedAt" timestamptz,
        CONSTRAINT "PK_control_definitions" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    CREATE TABLE form_publications (
        "Id" integer NOT NULL,
        "PublishedVersion" integer NOT NULL,
        "PublishedAt" timestamptz,
        "PublishedByUserId" uuid,
        CONSTRAINT "PK_form_publications" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    CREATE TABLE hazard_definitions (
        "Id" uuid NOT NULL,
        "Code" character varying(40) NOT NULL,
        "Name" character varying(160) NOT NULL,
        "Description" character varying(500),
        "Enabled" boolean NOT NULL,
        "DisplayOrder" integer NOT NULL,
        "ApplicablePermitTypes" text,
        "CreatedAt" timestamptz NOT NULL,
        "UpdatedAt" timestamptz,
        CONSTRAINT "PK_hazard_definitions" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    CREATE TABLE permit_field_definitions (
        "Id" uuid NOT NULL,
        "PermitType" character varying(40) NOT NULL,
        "ModuleKind" character varying(40),
        "Code" character varying(40) NOT NULL,
        "Label" character varying(160) NOT NULL,
        "HelpText" character varying(400),
        "FieldType" character varying(32) NOT NULL,
        "Required" boolean NOT NULL,
        "DisplayOrder" integer NOT NULL,
        "Enabled" boolean NOT NULL,
        "ConfigurationVersion" integer NOT NULL,
        CONSTRAINT "PK_permit_field_definitions" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    CREATE TABLE permit_rules (
        "Id" uuid NOT NULL,
        "ConfigurationVersion" integer NOT NULL,
        "ConditionCode" character varying(40) NOT NULL,
        "ConditionValue" character varying(80) NOT NULL,
        "Action" character varying(40) NOT NULL,
        "ActionTarget" character varying(40) NOT NULL,
        "Enabled" boolean NOT NULL,
        CONSTRAINT "PK_permit_rules" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    CREATE TABLE ppe_definitions (
        "Id" uuid NOT NULL,
        "Code" character varying(40) NOT NULL,
        "Name" character varying(160) NOT NULL,
        "Description" character varying(500),
        "Enabled" boolean NOT NULL,
        "DisplayOrder" integer NOT NULL,
        "CreatedAt" timestamptz NOT NULL,
        "UpdatedAt" timestamptz,
        CONSTRAINT "PK_ppe_definitions" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    CREATE TABLE work_types (
        "Id" uuid NOT NULL,
        "Code" character varying(40) NOT NULL,
        "Name" character varying(160) NOT NULL,
        "Description" character varying(500),
        "Enabled" boolean NOT NULL,
        "DisplayOrder" integer NOT NULL,
        "CreatedAt" timestamptz NOT NULL,
        "UpdatedAt" timestamptz,
        CONSTRAINT "PK_work_types" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    CREATE TABLE permit_field_choices (
        "Id" uuid NOT NULL,
        "FieldDefinitionId" uuid NOT NULL,
        "Code" character varying(40) NOT NULL,
        "Label" character varying(160) NOT NULL,
        "Description" character varying(400),
        "DisplayOrder" integer NOT NULL,
        "Enabled" boolean NOT NULL,
        CONSTRAINT "PK_permit_field_choices" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_permit_field_choices_permit_field_definitions_FieldDefiniti~" FOREIGN KEY ("FieldDefinitionId") REFERENCES permit_field_definitions ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    CREATE TABLE permit_templates (
        "Id" uuid NOT NULL,
        "Name" character varying(160) NOT NULL,
        "Description" character varying(500),
        "PermitType" character varying(40) NOT NULL,
        "DefaultAreaId" uuid,
        "DefaultWorkTypeId" uuid,
        "Enabled" boolean NOT NULL,
        "Version" integer NOT NULL,
        "CreatedAt" timestamptz NOT NULL,
        "UpdatedAt" timestamptz,
        CONSTRAINT "PK_permit_templates" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_permit_templates_areas_DefaultAreaId" FOREIGN KEY ("DefaultAreaId") REFERENCES areas ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_permit_templates_work_types_DefaultWorkTypeId" FOREIGN KEY ("DefaultWorkTypeId") REFERENCES work_types ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    CREATE TABLE permit_template_items (
        "Id" uuid NOT NULL,
        "TemplateId" uuid NOT NULL,
        "Kind" character varying(20) NOT NULL,
        "Code" character varying(40) NOT NULL,
        "Label" character varying(160) NOT NULL,
        CONSTRAINT "PK_permit_template_items" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_permit_template_items_permit_templates_TemplateId" FOREIGN KEY ("TemplateId") REFERENCES permit_templates ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    INSERT INTO form_publications ("Id", "PublishedAt", "PublishedByUserId", "PublishedVersion")
    VALUES (1, NULL, NULL, 0);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    CREATE INDEX "IX_configuration_audits_OccurredAt" ON configuration_audits ("OccurredAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    CREATE INDEX "IX_configuration_audits_PerformedByUserId" ON configuration_audits ("PerformedByUserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    CREATE UNIQUE INDEX "IX_control_definitions_Code" ON control_definitions ("Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    CREATE UNIQUE INDEX "IX_hazard_definitions_Code" ON hazard_definitions ("Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    CREATE UNIQUE INDEX "IX_permit_field_choices_FieldDefinitionId_Code" ON permit_field_choices ("FieldDefinitionId", "Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    CREATE UNIQUE INDEX "IX_permit_field_definitions_PermitType_Code_ConfigurationVersi~" ON permit_field_definitions ("PermitType", "Code", "ConfigurationVersion");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    CREATE INDEX "IX_permit_template_items_TemplateId" ON permit_template_items ("TemplateId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    CREATE INDEX "IX_permit_templates_DefaultAreaId" ON permit_templates ("DefaultAreaId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    CREATE INDEX "IX_permit_templates_DefaultWorkTypeId" ON permit_templates ("DefaultWorkTypeId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    CREATE UNIQUE INDEX "IX_ppe_definitions_Code" ON ppe_definitions ("Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    CREATE UNIQUE INDEX "IX_work_types_Code" ON work_types ("Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261023171410_AdministrationCatalogs') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261023171410_AdministrationCatalogs', '9.0.16');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261027150430_UserProfileContact') THEN
    ALTER TABLE users ADD "AlternatePhone" character varying(20);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261027150430_UserProfileContact') THEN
    ALTER TABLE users ADD "MobilePhone" character varying(20);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261027150430_UserProfileContact') THEN
    ALTER TABLE users ADD "MobileVerifiedAt" timestamptz;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261027150430_UserProfileContact') THEN
    CREATE TABLE user_notification_preferences (
        "UserId" uuid NOT NULL,
        "Channel" character varying(16) NOT NULL,
        "Topic" character varying(40) NOT NULL,
        "Enabled" boolean NOT NULL,
        CONSTRAINT "PK_user_notification_preferences" PRIMARY KEY ("UserId", "Channel", "Topic"),
        CONSTRAINT "FK_user_notification_preferences_users_UserId" FOREIGN KEY ("UserId") REFERENCES users ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261027150430_UserProfileContact') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261027150430_UserProfileContact', '9.0.16');
    END IF;
END $EF$;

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

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261102194526_PlantAreaCatalog') THEN
    ALTER TABLE permits ADD "OtherAreaDescription" character varying(120);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261102194526_PlantAreaCatalog') THEN
    ALTER TABLE areas ADD "DisplayOrder" integer NOT NULL DEFAULT 0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261102194526_PlantAreaCatalog') THEN
    CREATE INDEX "IX_areas_DisplayOrder_Name" ON areas ("DisplayOrder", "Name");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261102194526_PlantAreaCatalog') THEN
    UPDATE areas SET "DisplayOrder" = 1, "Enabled" = TRUE, "UpdatedAt" = TIMESTAMPTZ '2026-11-02 00:00:00+00' WHERE "Name" = '100';
    INSERT INTO areas ("Id", "Name", "Enabled", "DisplayOrder", "UpdatedAt")
    SELECT 'aa000100-0000-4000-8000-000000000100', '100', TRUE, 1, TIMESTAMPTZ '2026-11-02 00:00:00+00'
    WHERE NOT EXISTS (SELECT 1 FROM areas WHERE "Name" = '100');

    UPDATE areas SET "DisplayOrder" = 2, "Enabled" = TRUE, "UpdatedAt" = TIMESTAMPTZ '2026-11-02 00:00:00+00' WHERE "Name" = '200';
    INSERT INTO areas ("Id", "Name", "Enabled", "DisplayOrder", "UpdatedAt")
    SELECT 'aa000200-0000-4000-8000-000000000200', '200', TRUE, 2, TIMESTAMPTZ '2026-11-02 00:00:00+00'
    WHERE NOT EXISTS (SELECT 1 FROM areas WHERE "Name" = '200');

    UPDATE areas SET "DisplayOrder" = 3, "Enabled" = TRUE, "UpdatedAt" = TIMESTAMPTZ '2026-11-02 00:00:00+00' WHERE "Name" = '300';
    INSERT INTO areas ("Id", "Name", "Enabled", "DisplayOrder", "UpdatedAt")
    SELECT 'aa000300-0000-4000-8000-000000000300', '300', TRUE, 3, TIMESTAMPTZ '2026-11-02 00:00:00+00'
    WHERE NOT EXISTS (SELECT 1 FROM areas WHERE "Name" = '300');

    UPDATE areas SET "DisplayOrder" = 4, "Enabled" = TRUE, "UpdatedAt" = TIMESTAMPTZ '2026-11-02 00:00:00+00' WHERE "Name" = '400';
    INSERT INTO areas ("Id", "Name", "Enabled", "DisplayOrder", "UpdatedAt")
    SELECT 'aa000400-0000-4000-8000-000000000400', '400', TRUE, 4, TIMESTAMPTZ '2026-11-02 00:00:00+00'
    WHERE NOT EXISTS (SELECT 1 FROM areas WHERE "Name" = '400');

    UPDATE areas SET "DisplayOrder" = 5, "Enabled" = TRUE, "UpdatedAt" = TIMESTAMPTZ '2026-11-02 00:00:00+00' WHERE "Name" = '500';
    INSERT INTO areas ("Id", "Name", "Enabled", "DisplayOrder", "UpdatedAt")
    SELECT 'aa000500-0000-4000-8000-000000000500', '500', TRUE, 5, TIMESTAMPTZ '2026-11-02 00:00:00+00'
    WHERE NOT EXISTS (SELECT 1 FROM areas WHERE "Name" = '500');

    UPDATE areas SET "DisplayOrder" = 6, "Enabled" = TRUE, "UpdatedAt" = TIMESTAMPTZ '2026-11-02 00:00:00+00' WHERE "Name" = '600';
    INSERT INTO areas ("Id", "Name", "Enabled", "DisplayOrder", "UpdatedAt")
    SELECT 'aa000600-0000-4000-8000-000000000600', '600', TRUE, 6, TIMESTAMPTZ '2026-11-02 00:00:00+00'
    WHERE NOT EXISTS (SELECT 1 FROM areas WHERE "Name" = '600');

    UPDATE areas SET "DisplayOrder" = 7, "Enabled" = TRUE, "UpdatedAt" = TIMESTAMPTZ '2026-11-02 00:00:00+00' WHERE "Name" = '700';
    INSERT INTO areas ("Id", "Name", "Enabled", "DisplayOrder", "UpdatedAt")
    SELECT 'aa000700-0000-4000-8000-000000000700', '700', TRUE, 7, TIMESTAMPTZ '2026-11-02 00:00:00+00'
    WHERE NOT EXISTS (SELECT 1 FROM areas WHERE "Name" = '700');

    UPDATE areas SET "DisplayOrder" = 8, "Enabled" = TRUE, "UpdatedAt" = TIMESTAMPTZ '2026-11-02 00:00:00+00' WHERE "Name" = '800';
    INSERT INTO areas ("Id", "Name", "Enabled", "DisplayOrder", "UpdatedAt")
    SELECT 'aa000800-0000-4000-8000-000000000800', '800', TRUE, 8, TIMESTAMPTZ '2026-11-02 00:00:00+00'
    WHERE NOT EXISTS (SELECT 1 FROM areas WHERE "Name" = '800');

    UPDATE areas SET "DisplayOrder" = 9, "Enabled" = TRUE, "UpdatedAt" = TIMESTAMPTZ '2026-11-02 00:00:00+00' WHERE "Name" = '900';
    INSERT INTO areas ("Id", "Name", "Enabled", "DisplayOrder", "UpdatedAt")
    SELECT 'aa000900-0000-4000-8000-000000000900', '900', TRUE, 9, TIMESTAMPTZ '2026-11-02 00:00:00+00'
    WHERE NOT EXISTS (SELECT 1 FROM areas WHERE "Name" = '900');

    UPDATE areas SET "DisplayOrder" = 10, "Enabled" = TRUE, "UpdatedAt" = TIMESTAMPTZ '2026-11-02 00:00:00+00' WHERE "Name" = 'Plant Admin';
    INSERT INTO areas ("Id", "Name", "Enabled", "DisplayOrder", "UpdatedAt")
    SELECT 'aa000a01-0000-4000-8000-000000000a01', 'Plant Admin', TRUE, 10, TIMESTAMPTZ '2026-11-02 00:00:00+00'
    WHERE NOT EXISTS (SELECT 1 FROM areas WHERE "Name" = 'Plant Admin');

    UPDATE areas SET "DisplayOrder" = 11, "Enabled" = TRUE, "UpdatedAt" = TIMESTAMPTZ '2026-11-02 00:00:00+00' WHERE "Name" = 'Reaction Lab';
    INSERT INTO areas ("Id", "Name", "Enabled", "DisplayOrder", "UpdatedAt")
    SELECT 'aa000a02-0000-4000-8000-000000000a02', 'Reaction Lab', TRUE, 11, TIMESTAMPTZ '2026-11-02 00:00:00+00'
    WHERE NOT EXISTS (SELECT 1 FROM areas WHERE "Name" = 'Reaction Lab');

    UPDATE areas SET "DisplayOrder" = 12, "Enabled" = TRUE, "UpdatedAt" = TIMESTAMPTZ '2026-11-02 00:00:00+00' WHERE "Name" = 'QC Lab';
    INSERT INTO areas ("Id", "Name", "Enabled", "DisplayOrder", "UpdatedAt")
    SELECT 'aa000a03-0000-4000-8000-000000000a03', 'QC Lab', TRUE, 12, TIMESTAMPTZ '2026-11-02 00:00:00+00'
    WHERE NOT EXISTS (SELECT 1 FROM areas WHERE "Name" = 'QC Lab');

    UPDATE areas SET "DisplayOrder" = 13, "Enabled" = TRUE, "UpdatedAt" = TIMESTAMPTZ '2026-11-02 00:00:00+00' WHERE "Name" = 'West Admin';
    INSERT INTO areas ("Id", "Name", "Enabled", "DisplayOrder", "UpdatedAt")
    SELECT 'aa000a04-0000-4000-8000-000000000a04', 'West Admin', TRUE, 13, TIMESTAMPTZ '2026-11-02 00:00:00+00'
    WHERE NOT EXISTS (SELECT 1 FROM areas WHERE "Name" = 'West Admin');

    UPDATE areas SET "DisplayOrder" = 14, "Enabled" = TRUE, "UpdatedAt" = TIMESTAMPTZ '2026-11-02 00:00:00+00' WHERE "Name" = 'Product Warehouse';
    INSERT INTO areas ("Id", "Name", "Enabled", "DisplayOrder", "UpdatedAt")
    SELECT 'aa000a05-0000-4000-8000-000000000a05', 'Product Warehouse', TRUE, 14, TIMESTAMPTZ '2026-11-02 00:00:00+00'
    WHERE NOT EXISTS (SELECT 1 FROM areas WHERE "Name" = 'Product Warehouse');

    UPDATE areas SET "DisplayOrder" = 15, "Enabled" = TRUE, "UpdatedAt" = TIMESTAMPTZ '2026-11-02 00:00:00+00' WHERE "Name" = 'Other';
    INSERT INTO areas ("Id", "Name", "Enabled", "DisplayOrder", "UpdatedAt")
    SELECT 'aa000a06-0000-4000-8000-000000000a06', 'Other', TRUE, 15, TIMESTAMPTZ '2026-11-02 00:00:00+00'
    WHERE NOT EXISTS (SELECT 1 FROM areas WHERE "Name" = 'Other');

    UPDATE areas
    SET "Enabled" = FALSE, "UpdatedAt" = TIMESTAMPTZ '2026-11-02 00:00:00+00'
    WHERE "Enabled" = TRUE
      AND "Name" NOT IN (
        '100', '200', '300', '400', '500', '600', '700', '800', '900',
        'Plant Admin', 'Reaction Lab', 'QC Lab', 'West Admin', 'Product Warehouse', 'Other'
      );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261102194526_PlantAreaCatalog') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261102194526_PlantAreaCatalog', '9.0.16');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211173301_UnifiedPermitClassificationFoundation') THEN
    CREATE TABLE classification_definitions (
        "Id" uuid NOT NULL,
        "Code" character varying(40) NOT NULL,
        "Name" character varying(160) NOT NULL,
        "TitleFragment" character varying(80) NOT NULL,
        "DisplayOrder" integer NOT NULL,
        "Enabled" boolean NOT NULL,
        "IsSpecialty" boolean NOT NULL,
        "CreatedAt" timestamptz NOT NULL,
        "UpdatedAt" timestamptz,
        CONSTRAINT "PK_classification_definitions" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211173301_UnifiedPermitClassificationFoundation') THEN
    CREATE TABLE permit_classifications (
        "Id" uuid NOT NULL,
        "PermitId" uuid NOT NULL,
        "PermitRevision" integer NOT NULL,
        "ClassificationCode" character varying(40) NOT NULL,
        "DisplayOrder" integer NOT NULL,
        "Source" character varying(40) NOT NULL,
        "CreatedAt" timestamptz NOT NULL,
        CONSTRAINT "PK_permit_classifications" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_permit_classifications_permits_PermitId" FOREIGN KEY ("PermitId") REFERENCES permits ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211173301_UnifiedPermitClassificationFoundation') THEN
    INSERT INTO classification_definitions ("Id", "Code", "CreatedAt", "DisplayOrder", "Enabled", "IsSpecialty", "Name", "TitleFragment", "UpdatedAt")
    VALUES ('c1000001-0000-4000-8000-000000000001', 'EXCAVATION', TIMESTAMPTZ '2026-12-11T00:00:00+00:00', 10, TRUE, TRUE, 'Excavation', 'EXCAVATION', NULL);
    INSERT INTO classification_definitions ("Id", "Code", "CreatedAt", "DisplayOrder", "Enabled", "IsSpecialty", "Name", "TitleFragment", "UpdatedAt")
    VALUES ('c1000002-0000-4000-8000-000000000002', 'HOT_WORK', TIMESTAMPTZ '2026-12-11T00:00:00+00:00', 20, TRUE, TRUE, 'Hot Work', 'HOT WORK', NULL);
    INSERT INTO classification_definitions ("Id", "Code", "CreatedAt", "DisplayOrder", "Enabled", "IsSpecialty", "Name", "TitleFragment", "UpdatedAt")
    VALUES ('c1000003-0000-4000-8000-000000000003', 'CONFINED_SPACE', TIMESTAMPTZ '2026-12-11T00:00:00+00:00', 30, TRUE, TRUE, 'Confined Space', 'CONFINED SPACE', NULL);
    INSERT INTO classification_definitions ("Id", "Code", "CreatedAt", "DisplayOrder", "Enabled", "IsSpecialty", "Name", "TitleFragment", "UpdatedAt")
    VALUES ('c1000004-0000-4000-8000-000000000004', 'OPENING_BLINDING', TIMESTAMPTZ '2026-12-11T00:00:00+00:00', 40, TRUE, TRUE, 'Opening / Blinding', 'OPENING / BLINDING', NULL);
    INSERT INTO classification_definitions ("Id", "Code", "CreatedAt", "DisplayOrder", "Enabled", "IsSpecialty", "Name", "TitleFragment", "UpdatedAt")
    VALUES ('c1000005-0000-4000-8000-000000000005', 'LIVE_ELECTRICAL', TIMESTAMPTZ '2026-12-11T00:00:00+00:00', 50, TRUE, TRUE, 'Live Electrical', 'LIVE ELECTRICAL', NULL);
    INSERT INTO classification_definitions ("Id", "Code", "CreatedAt", "DisplayOrder", "Enabled", "IsSpecialty", "Name", "TitleFragment", "UpdatedAt")
    VALUES ('c1000006-0000-4000-8000-000000000006', 'GENERAL_WORK', TIMESTAMPTZ '2026-12-11T00:00:00+00:00', 100, TRUE, FALSE, 'General Work', 'GENERAL WORK', NULL);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211173301_UnifiedPermitClassificationFoundation') THEN
    INSERT INTO permit_policies ("Key", "Enabled")
    VALUES ('RequirePinForLifecycleSignOff', TRUE);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211173301_UnifiedPermitClassificationFoundation') THEN
    CREATE UNIQUE INDEX "IX_classification_definitions_Code" ON classification_definitions ("Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211173301_UnifiedPermitClassificationFoundation') THEN
    CREATE INDEX "IX_classification_definitions_DisplayOrder" ON classification_definitions ("DisplayOrder");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211173301_UnifiedPermitClassificationFoundation') THEN
    CREATE INDEX "IX_permit_classifications_ClassificationCode" ON permit_classifications ("ClassificationCode");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211173301_UnifiedPermitClassificationFoundation') THEN
    CREATE UNIQUE INDEX "IX_permit_classifications_PermitId_PermitRevision_Classificati~" ON permit_classifications ("PermitId", "PermitRevision", "ClassificationCode");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211173301_UnifiedPermitClassificationFoundation') THEN
    CREATE INDEX "IX_permit_classifications_PermitId_PermitRevision_DisplayOrder" ON permit_classifications ("PermitId", "PermitRevision", "DisplayOrder");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211173301_UnifiedPermitClassificationFoundation') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261211173301_UnifiedPermitClassificationFoundation', '9.0.16');
    END IF;
END $EF$;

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

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211193859_Phase3ConditionalFormsCatalogs') THEN
    ALTER TABLE ppe_definitions ADD "IsPlaceholder" boolean NOT NULL DEFAULT FALSE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211193859_Phase3ConditionalFormsCatalogs') THEN
    ALTER TABLE permit_field_definitions ADD "IsPlaceholder" boolean NOT NULL DEFAULT FALSE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211193859_Phase3ConditionalFormsCatalogs') THEN
    ALTER TABLE permit_field_choices ADD "IsPlaceholder" boolean NOT NULL DEFAULT FALSE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211193859_Phase3ConditionalFormsCatalogs') THEN
    ALTER TABLE hazard_definitions ADD "IsPlaceholder" boolean NOT NULL DEFAULT FALSE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211193859_Phase3ConditionalFormsCatalogs') THEN
    ALTER TABLE control_definitions ADD "IsPlaceholder" boolean NOT NULL DEFAULT FALSE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211193859_Phase3ConditionalFormsCatalogs') THEN
    CREATE TABLE department_definitions (
        "Id" uuid NOT NULL,
        "Code" character varying(40) NOT NULL,
        "Name" character varying(160) NOT NULL,
        "Description" character varying(500),
        "Enabled" boolean NOT NULL,
        "DisplayOrder" integer NOT NULL,
        "IsPlaceholder" boolean NOT NULL DEFAULT FALSE,
        "CreatedAt" timestamptz NOT NULL,
        "UpdatedAt" timestamptz,
        CONSTRAINT "PK_department_definitions" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211193859_Phase3ConditionalFormsCatalogs') THEN
    CREATE TABLE fire_extinguisher_definitions (
        "Id" uuid NOT NULL,
        "Code" character varying(40) NOT NULL,
        "Name" character varying(160) NOT NULL,
        "Description" character varying(500),
        "Enabled" boolean NOT NULL,
        "DisplayOrder" integer NOT NULL,
        "IsPlaceholder" boolean NOT NULL DEFAULT FALSE,
        "CreatedAt" timestamptz NOT NULL,
        "UpdatedAt" timestamptz,
        CONSTRAINT "PK_fire_extinguisher_definitions" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211193859_Phase3ConditionalFormsCatalogs') THEN
    CREATE TABLE material_definitions (
        "Id" uuid NOT NULL,
        "Code" character varying(40) NOT NULL,
        "Name" character varying(160) NOT NULL,
        "Description" character varying(500),
        "Enabled" boolean NOT NULL,
        "DisplayOrder" integer NOT NULL,
        "IsPlaceholder" boolean NOT NULL DEFAULT FALSE,
        "CreatedAt" timestamptz NOT NULL,
        "UpdatedAt" timestamptz,
        CONSTRAINT "PK_material_definitions" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211193859_Phase3ConditionalFormsCatalogs') THEN
    CREATE UNIQUE INDEX "IX_department_definitions_Code" ON department_definitions ("Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211193859_Phase3ConditionalFormsCatalogs') THEN
    CREATE UNIQUE INDEX "IX_fire_extinguisher_definitions_Code" ON fire_extinguisher_definitions ("Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211193859_Phase3ConditionalFormsCatalogs') THEN
    CREATE UNIQUE INDEX "IX_material_definitions_Code" ON material_definitions ("Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211193859_Phase3ConditionalFormsCatalogs') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261211193859_Phase3ConditionalFormsCatalogs', '9.0.16');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211204628_Phase3ApprovedSafetyCatalogs') THEN
    CREATE TABLE work_platform_definitions (
        "Id" uuid NOT NULL,
        "Code" character varying(40) NOT NULL,
        "Name" character varying(160) NOT NULL,
        "Description" character varying(500),
        "Enabled" boolean NOT NULL,
        "DisplayOrder" integer NOT NULL,
        "IsPlaceholder" boolean NOT NULL DEFAULT FALSE,
        "CreatedAt" timestamptz NOT NULL,
        "UpdatedAt" timestamptz,
        CONSTRAINT "PK_work_platform_definitions" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211204628_Phase3ApprovedSafetyCatalogs') THEN
    CREATE UNIQUE INDEX "IX_work_platform_definitions_Code" ON work_platform_definitions ("Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211204628_Phase3ApprovedSafetyCatalogs') THEN
    INSERT INTO hazard_definitions ("Id", "Code", "Name", "Description", "Enabled", "DisplayOrder", "IsPlaceholder", "CreatedAt")
    VALUES
    ('a1000001-0001-4000-8000-000000000001', 'CHEMICAL_EXPOSURE', 'Potential chemical exposure', 'Approved from hazards.xlsx', TRUE, 10, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('a1000001-0001-4000-8000-000000000002', 'STANDING_WATER', 'Standing water', 'Approved from hazards.xlsx', TRUE, 20, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('a1000001-0001-4000-8000-000000000003', 'FLAMMABLE_ATMOSPHERE', 'Flammable atmosphere', 'Approved from hazards.xlsx', TRUE, 30, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('a1000001-0001-4000-8000-000000000004', 'PRESSURIZED_EQUIPMENT', 'Pressurized equipment', 'Approved from hazards.xlsx', TRUE, 40, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('a1000001-0001-4000-8000-000000000005', 'OXYGEN_ATMOSPHERE', 'Oxygen deficient or oxygen enriched atmosphere', 'Approved from hazards.xlsx', TRUE, 50, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('a1000001-0001-4000-8000-000000000006', 'STORED_MECHANICAL_ENERGY', 'Stored mechanical energy', 'Approved from hazards.xlsx', TRUE, 60, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('a1000001-0001-4000-8000-000000000007', 'HOT_SURFACES', 'Hot Surfaces', 'Approved from hazards.xlsx', TRUE, 70, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('a1000001-0001-4000-8000-000000000008', 'SLIP_TRIP_FALLS', 'Slip, trip, falls', 'Approved from hazards.xlsx', TRUE, 80, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('a1000001-0001-4000-8000-000000000009', 'FALLING_OBJECTS', 'Falling objects', 'Approved from hazards.xlsx', TRUE, 90, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('a1000001-0001-4000-8000-00000000000a', 'OVERHEAD_WORK', 'Overhead work', 'Approved from hazards.xlsx', TRUE, 100, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('a1000001-0001-4000-8000-00000000000b', 'CONGESTED_WORK', 'Congested work environment', 'Approved from hazards.xlsx', TRUE, 110, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('a1000001-0001-4000-8000-00000000000c', 'EXCESSIVE_NOISE', 'Excessive noise', 'Approved from hazards.xlsx', TRUE, 120, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('a1000001-0001-4000-8000-00000000000d', 'HEAT_STRESS', 'Heat stress', 'Approved from hazards.xlsx', TRUE, 130, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('a1000001-0001-4000-8000-00000000000e', 'COLD_STRESS', 'Cold stress', 'Approved from hazards.xlsx', TRUE, 140, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('a1000001-0001-4000-8000-00000000000f', 'INADEQUATE_LIGHTING', 'Inadequate lighting', 'Approved from hazards.xlsx', TRUE, 150, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('a1000001-0001-4000-8000-000000000010', 'RESTRICTED_ACCESS', 'Restricted access or egress', 'Approved from hazards.xlsx', TRUE, 160, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('a1000001-0001-4000-8000-000000000011', 'VEHICLE_TRAFFIC', 'Vehicle or mobile equipment traffic', 'Approved from hazards.xlsx', TRUE, 170, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('a1000001-0001-4000-8000-000000000012', 'PINCH_POINTS', 'Pinch Points', 'Approved from hazards.xlsx', TRUE, 180, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('a1000001-0001-4000-8000-000000000013', 'ROTATING_EQUIPMENT', 'Rotating equipment or moving machinery', 'Approved from hazards.xlsx', TRUE, 190, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('a1000001-0001-4000-8000-000000000014', 'SHARP_EDGES', 'Sharp edges', 'Approved from hazards.xlsx', TRUE, 200, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('a1000001-0001-4000-8000-000000000015', 'FALLING_SHIFTING_MATERIALS', 'Falling or shifting materials', 'Approved from hazards.xlsx', TRUE, 210, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('a1000001-0001-4000-8000-000000000016', 'MANUAL_MATERIAL_HANDLING', 'Manual material handling', 'Approved from hazards.xlsx', TRUE, 220, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('a1000001-0001-4000-8000-000000000017', 'ERGONOMIC_HAZARDS', 'Ergonomic or repetitive-motion hazards', 'Approved from hazards.xlsx', TRUE, 230, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('a1000001-0001-4000-8000-000000000018', 'DEFECTIVE_EQUIPMENT', 'Defective or damaged equipment', 'Approved from hazards.xlsx', TRUE, 240, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('a1000001-0001-4000-8000-000000000019', 'SIMOPS', 'Simultaneous operations (SIMOPS)', 'Approved from hazards.xlsx', TRUE, 250, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('a1000001-0001-4000-8000-00000000001a', 'NEAR_ACTIVE_PROCESS', 'Work near active process equipment', 'Approved from hazards.xlsx', TRUE, 260, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('a1000001-0001-4000-8000-00000000001b', 'SAFETY_CRITICAL_IMPACT', 'Potential impact to safety critical equipment', 'Approved from hazards.xlsx', TRUE, 270, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('a1000001-0001-4000-8000-00000000001c', 'ENVIRONMENTAL_IMPACTS', 'Environmental impacts', 'Approved from hazards.xlsx', TRUE, 280, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('a1000001-0001-4000-8000-00000000001d', 'FALL', 'Working at Heights', 'Replaces operator-facing Fall terminology; stable code FALL', TRUE, 290, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('a1000001-0001-4000-8000-00000000001e', 'OTHER', 'Other', 'Manual other hazard', TRUE, 900, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00')
    ON CONFLICT ("Code") DO UPDATE SET
      "Name" = EXCLUDED."Name",
      "Description" = EXCLUDED."Description",
      "Enabled" = TRUE,
      "DisplayOrder" = EXCLUDED."DisplayOrder",
      "IsPlaceholder" = FALSE,
      "UpdatedAt" = TIMESTAMPTZ '2026-12-11 00:00:00+00';

    UPDATE hazard_definitions
    SET "Enabled" = FALSE, "UpdatedAt" = TIMESTAMPTZ '2026-12-11 00:00:00+00'
    WHERE "Code" IN ('ATMOSPHERIC', 'STORED_ENERGY', 'FIRE_HOT_WORK', 'ENGULFMENT', 'EXCAVATION_CAVE_IN', 'UNDERGROUND_UTILITIES', 'TRAFFIC', 'WATER', 'ELECTRICAL')
      AND "Code" NOT IN (
        'CHEMICAL_EXPOSURE','STANDING_WATER','FLAMMABLE_ATMOSPHERE','PRESSURIZED_EQUIPMENT','OXYGEN_ATMOSPHERE',
        'STORED_MECHANICAL_ENERGY','HOT_SURFACES','SLIP_TRIP_FALLS','FALLING_OBJECTS','OVERHEAD_WORK','CONGESTED_WORK',
        'EXCESSIVE_NOISE','HEAT_STRESS','COLD_STRESS','INADEQUATE_LIGHTING','RESTRICTED_ACCESS','VEHICLE_TRAFFIC',
        'PINCH_POINTS','ROTATING_EQUIPMENT','SHARP_EDGES','FALLING_SHIFTING_MATERIALS','MANUAL_MATERIAL_HANDLING',
        'ERGONOMIC_HAZARDS','DEFECTIVE_EQUIPMENT','SIMOPS','NEAR_ACTIVE_PROCESS','SAFETY_CRITICAL_IMPACT',
        'ENVIRONMENTAL_IMPACTS','FALL','OTHER'
      );

    INSERT INTO ppe_definitions ("Id", "Code", "Name", "Description", "Enabled", "DisplayOrder", "Classification", "IsPlaceholder", "CreatedAt")
    VALUES
    ('b2000001-0001-4000-8000-000000000001', 'HARD_HAT', 'Hard Hat', 'Plant Standard PPE', TRUE, 10, 'PLANT_STANDARD', FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('b2000001-0001-4000-8000-000000000002', 'SAFETY_GLASSES', 'Safety Glasses', 'Plant Standard PPE', TRUE, 20, 'PLANT_STANDARD', FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('b2000001-0001-4000-8000-000000000003', 'FR_CLOTHING', 'FR Clothing', 'Plant Standard PPE', TRUE, 30, 'PLANT_STANDARD', FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('b2000001-0001-4000-8000-000000000004', 'STEEL_TOE_BOOTS', 'Steel-Toe Boots', 'Plant Standard PPE', TRUE, 40, 'PLANT_STANDARD', FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('b2000001-0001-4000-8000-000000000005', 'GLOVES', 'Gloves', 'Plant Standard PPE', TRUE, 50, 'PLANT_STANDARD', FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('b2000001-0001-4000-8000-000000000006', 'HEARING_PROTECTION', 'Hearing Protection', 'Plant Standard PPE', TRUE, 60, 'PLANT_STANDARD', FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('b2000001-0001-4000-8000-000000000011', 'RESPIRATORY', 'Respiratory Protection', 'Additional PPE', TRUE, 110, 'ADDITIONAL', FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('b2000001-0001-4000-8000-000000000012', 'GOGGLES', 'Goggles', 'Additional PPE', TRUE, 120, 'ADDITIONAL', FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('b2000001-0001-4000-8000-000000000013', 'FACE_SHIELD', 'Face Shield', 'Additional PPE', TRUE, 130, 'ADDITIONAL', FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('b2000001-0001-4000-8000-000000000014', 'CHEMICAL_SUIT', 'Chemical Suit', 'Additional PPE', TRUE, 140, 'ADDITIONAL', FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('b2000001-0001-4000-8000-000000000015', 'CHEMICAL_GLOVES', 'Chemical Gloves', 'Additional PPE', TRUE, 150, 'ADDITIONAL', FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('b2000001-0001-4000-8000-000000000016', 'CHEMICAL_BOOTS', 'Chemical Boots', 'Additional PPE', TRUE, 160, 'ADDITIONAL', FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00')
    ON CONFLICT ("Code") DO UPDATE SET
      "Name" = EXCLUDED."Name",
      "Description" = EXCLUDED."Description",
      "Enabled" = TRUE,
      "DisplayOrder" = EXCLUDED."DisplayOrder",
      "Classification" = EXCLUDED."Classification",
      "IsPlaceholder" = FALSE,
      "UpdatedAt" = TIMESTAMPTZ '2026-12-11 00:00:00+00';

    UPDATE ppe_definitions
    SET "Enabled" = FALSE, "UpdatedAt" = TIMESTAMPTZ '2026-12-11 00:00:00+00'
    WHERE "Code" IN ('WELDING_HOOD', 'WELDING_GLOVES', 'FALL_PROTECTION', 'ARC_RATED');

    INSERT INTO fire_extinguisher_definitions ("Id", "Code", "Name", "Description", "Enabled", "DisplayOrder", "IsPlaceholder", "CreatedAt")
    VALUES
    ('c3000001-0001-4000-8000-000000000001', 'CO2', 'CO₂', 'Approved fire extinguisher type', TRUE, 10, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('c3000001-0001-4000-8000-000000000002', 'DRY_CHEMICAL_MULTIPURPOSE', 'Dry Chemical Multipurpose', 'Approved fire extinguisher type', TRUE, 20, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00')
    ON CONFLICT ("Code") DO UPDATE SET
      "Name" = EXCLUDED."Name",
      "Description" = EXCLUDED."Description",
      "Enabled" = TRUE,
      "DisplayOrder" = EXCLUDED."DisplayOrder",
      "IsPlaceholder" = FALSE,
      "UpdatedAt" = TIMESTAMPTZ '2026-12-11 00:00:00+00';

    UPDATE fire_extinguisher_definitions
    SET "Enabled" = FALSE, "UpdatedAt" = TIMESTAMPTZ '2026-12-11 00:00:00+00'
    WHERE "Code" IN ('ABC', 'OTHER') AND "Code" NOT IN ('CO2', 'DRY_CHEMICAL_MULTIPURPOSE');

    INSERT INTO work_platform_definitions ("Id", "Code", "Name", "Description", "Enabled", "DisplayOrder", "IsPlaceholder", "CreatedAt")
    VALUES
    ('d4000001-0001-4000-8000-000000000001', 'JLG', 'JLG', 'Working at Heights platform', TRUE, 10, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('d4000001-0001-4000-8000-000000000002', 'SCISSOR_LIFT', 'Scissor Lift', 'Working at Heights platform', TRUE, 20, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('d4000001-0001-4000-8000-000000000003', 'PERSONNEL_BASKET', 'Personnel Basket', 'Working at Heights platform', TRUE, 30, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('d4000001-0001-4000-8000-000000000004', 'LADDER', 'Ladder', 'Working at Heights platform', TRUE, 40, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('d4000001-0001-4000-8000-000000000005', 'SCAFFOLD', 'Scaffold', 'Working at Heights platform', TRUE, 50, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('d4000001-0001-4000-8000-000000000006', 'OTHER', 'Other', 'Requires manual description', TRUE, 90, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00')
    ON CONFLICT ("Code") DO UPDATE SET
      "Name" = EXCLUDED."Name",
      "Description" = EXCLUDED."Description",
      "Enabled" = TRUE,
      "DisplayOrder" = EXCLUDED."DisplayOrder",
      "IsPlaceholder" = FALSE,
      "UpdatedAt" = TIMESTAMPTZ '2026-12-11 00:00:00+00';

    INSERT INTO control_definitions ("Id", "Code", "Name", "Description", "Enabled", "DisplayOrder", "IsPlaceholder", "CreatedAt")
    VALUES
    ('e5000001-0001-4000-8000-000000000001', 'FIRE_EXTINGUISHER', 'Fire Extinguisher', 'Control — reveals extinguisher type', TRUE, 200, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00'),
    ('e5000001-0001-4000-8000-000000000002', 'FALL_PROTECTION_HARNESS', 'Fall Protection Harness', 'Protection/control item for Working at Heights', TRUE, 210, FALSE, TIMESTAMPTZ '2026-12-11 00:00:00+00')
    ON CONFLICT ("Code") DO UPDATE SET
      "Name" = EXCLUDED."Name",
      "Description" = EXCLUDED."Description",
      "Enabled" = TRUE,
      "DisplayOrder" = EXCLUDED."DisplayOrder",
      "IsPlaceholder" = FALSE,
      "UpdatedAt" = TIMESTAMPTZ '2026-12-11 00:00:00+00';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261211204628_Phase3ApprovedSafetyCatalogs') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261211204628_Phase3ApprovedSafetyCatalogs', '9.0.16');
    END IF;
END $EF$;
COMMIT;

