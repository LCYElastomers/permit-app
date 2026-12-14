-- Authoritative safety catalogs.
-- Idempotent reconciliation for PostgreSQL. Do not apply automatically.
-- Inserts missing catalog rows only (ON CONFLICT DO NOTHING).
-- Does not update names, order, enabled state, or UUIDs already stored.
-- Does not delete permits, events, exports, or historical catalog rows.
-- Does not disable existing selections.
-- Working at Heights platforms are permit_field_choices on WAH_PLATFORM.
-- This script does not create or write work_platform_definitions.
--
-- After this script, form_publications.PublishedVersion is at least 1 and
-- published_catalog_items holds the snapshot Permit creation synchronizes.
-- Built-in application defaults are not a substitute for this snapshot.
--
-- The matching EF migration is 20261214155238_AuthoritativeSafetyCatalogs.
-- Recording it here lets a later `dotnet ef database update` skip the table
-- create when this script has already been applied.

CREATE TABLE IF NOT EXISTS published_catalog_items (
    "Id" uuid NOT NULL,
    "ConfigurationVersion" integer NOT NULL,
    "Catalog" character varying(40) NOT NULL,
    "Code" character varying(40) NOT NULL,
    "Name" character varying(160) NOT NULL,
    "Description" character varying(500),
    "Classification" character varying(40),
    "Enabled" boolean NOT NULL,
    "DisplayOrder" integer NOT NULL,
    "IsPlaceholder" boolean NOT NULL,
    CONSTRAINT "PK_published_catalog_items" PRIMARY KEY ("Id")
);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_published_catalog_items_ConfigurationVersion_Catalog_Code"
    ON published_catalog_items ("ConfigurationVersion", "Catalog", "Code");

INSERT INTO form_publications ("Id", "PublishedVersion")
VALUES (1, 0)
ON CONFLICT ("Id") DO NOTHING;

UPDATE form_publications
SET "PublishedVersion" = GREATEST(
        "PublishedVersion",
        COALESCE((SELECT MAX("ConfigurationVersion") FROM permit_field_definitions), 0),
        1),
    "PublishedAt" = COALESCE("PublishedAt", now())
WHERE "Id" = 1
  AND "PublishedVersion" = 0;

INSERT INTO hazard_definitions ("Id", "Code", "Name", "Description", "Enabled", "DisplayOrder", "IsPlaceholder", "CreatedAt")
VALUES
('a1000001-0001-4000-8000-000000000001', 'CHEMICAL_EXPOSURE', 'Potential chemical exposure', 'Approved from hazards.xlsx', TRUE, 10, FALSE, now()),
('a1000001-0001-4000-8000-000000000002', 'STANDING_WATER', 'Standing water', 'Approved from hazards.xlsx', TRUE, 20, FALSE, now()),
('a1000001-0001-4000-8000-000000000003', 'FLAMMABLE_ATMOSPHERE', 'Flammable atmosphere', 'Approved from hazards.xlsx', TRUE, 30, FALSE, now()),
('a1000001-0001-4000-8000-000000000004', 'PRESSURIZED_EQUIPMENT', 'Pressurized equipment', 'Approved from hazards.xlsx', TRUE, 40, FALSE, now()),
('a1000001-0001-4000-8000-000000000005', 'OXYGEN_ATMOSPHERE', 'Oxygen deficient or oxygen enriched atmosphere', 'Approved from hazards.xlsx', TRUE, 50, FALSE, now()),
('a1000001-0001-4000-8000-000000000006', 'STORED_MECHANICAL_ENERGY', 'Stored mechanical energy', 'Approved from hazards.xlsx', TRUE, 60, FALSE, now()),
('a1000001-0001-4000-8000-000000000007', 'HOT_SURFACES', 'Hot Surfaces', 'Approved from hazards.xlsx', TRUE, 70, FALSE, now()),
('a1000001-0001-4000-8000-000000000008', 'SLIP_TRIP_FALLS', 'Slip, trip, falls', 'Approved from hazards.xlsx', TRUE, 80, FALSE, now()),
('a1000001-0001-4000-8000-000000000009', 'FALLING_OBJECTS', 'Falling objects', 'Approved from hazards.xlsx', TRUE, 90, FALSE, now()),
('a1000001-0001-4000-8000-00000000000a', 'OVERHEAD_WORK', 'Overhead work', 'Approved from hazards.xlsx', TRUE, 100, FALSE, now()),
('a1000001-0001-4000-8000-00000000000b', 'CONGESTED_WORK', 'Congested work environment', 'Approved from hazards.xlsx', TRUE, 110, FALSE, now()),
('a1000001-0001-4000-8000-00000000000c', 'EXCESSIVE_NOISE', 'Excessive noise', 'Approved from hazards.xlsx', TRUE, 120, FALSE, now()),
('a1000001-0001-4000-8000-00000000000d', 'HEAT_STRESS', 'Heat stress', 'Approved from hazards.xlsx', TRUE, 130, FALSE, now()),
('a1000001-0001-4000-8000-00000000000e', 'COLD_STRESS', 'Cold stress', 'Approved from hazards.xlsx', TRUE, 140, FALSE, now()),
('a1000001-0001-4000-8000-00000000000f', 'INADEQUATE_LIGHTING', 'Inadequate lighting', 'Approved from hazards.xlsx', TRUE, 150, FALSE, now()),
('a1000001-0001-4000-8000-000000000010', 'RESTRICTED_ACCESS', 'Restricted access or egress', 'Approved from hazards.xlsx', TRUE, 160, FALSE, now()),
('a1000001-0001-4000-8000-000000000011', 'VEHICLE_TRAFFIC', 'Vehicle or mobile equipment traffic', 'Approved from hazards.xlsx', TRUE, 170, FALSE, now()),
('a1000001-0001-4000-8000-000000000012', 'PINCH_POINTS', 'Pinch Points', 'Approved from hazards.xlsx', TRUE, 180, FALSE, now()),
('a1000001-0001-4000-8000-000000000013', 'ROTATING_EQUIPMENT', 'Rotating equipment or moving machinery', 'Approved from hazards.xlsx', TRUE, 190, FALSE, now()),
('a1000001-0001-4000-8000-000000000014', 'SHARP_EDGES', 'Sharp edges', 'Approved from hazards.xlsx', TRUE, 200, FALSE, now()),
('a1000001-0001-4000-8000-000000000015', 'FALLING_SHIFTING_MATERIALS', 'Falling or shifting materials', 'Approved from hazards.xlsx', TRUE, 210, FALSE, now()),
('a1000001-0001-4000-8000-000000000016', 'MANUAL_MATERIAL_HANDLING', 'Manual material handling', 'Approved from hazards.xlsx', TRUE, 220, FALSE, now()),
('a1000001-0001-4000-8000-000000000017', 'ERGONOMIC_HAZARDS', 'Ergonomic or repetitive-motion hazards', 'Approved from hazards.xlsx', TRUE, 230, FALSE, now()),
('a1000001-0001-4000-8000-000000000018', 'DEFECTIVE_EQUIPMENT', 'Defective or damaged equipment', 'Approved from hazards.xlsx', TRUE, 240, FALSE, now()),
('a1000001-0001-4000-8000-000000000019', 'SIMOPS', 'Simultaneous operations (SIMOPS)', 'Approved from hazards.xlsx', TRUE, 250, FALSE, now()),
('a1000001-0001-4000-8000-00000000001a', 'NEAR_ACTIVE_PROCESS', 'Work near active process equipment', 'Approved from hazards.xlsx', TRUE, 260, FALSE, now()),
('a1000001-0001-4000-8000-00000000001b', 'SAFETY_CRITICAL_IMPACT', 'Potential impact to safety critical equipment', 'Approved from hazards.xlsx', TRUE, 270, FALSE, now()),
('a1000001-0001-4000-8000-00000000001c', 'ENVIRONMENTAL_IMPACTS', 'Environmental impacts', 'Approved from hazards.xlsx', TRUE, 280, FALSE, now()),
('a1000001-0001-4000-8000-00000000001d', 'FALL', 'Working at Heights', 'Stable code FALL. Selecting it shows Working at Heights details.', TRUE, 290, FALSE, now()),
('a1000001-0001-4000-8000-00000000001e', 'OTHER', 'Other', 'Manual other hazard', TRUE, 900, FALSE, now())
ON CONFLICT ("Code") DO NOTHING;

INSERT INTO hazard_definitions ("Id", "Code", "Name", "Description", "Enabled", "DisplayOrder", "IsPlaceholder", "CreatedAt")
VALUES
('a1000001-0001-4000-8000-000000000101', 'atmospheric', 'Atmospheric', 'Previously selectable hazard. Not superseded by hazards.xlsx.', TRUE, 1010, FALSE, now()),
('a1000001-0001-4000-8000-000000000102', 'stored energy', 'Stored Energy', 'Previously selectable hazard. Not superseded by hazards.xlsx.', TRUE, 1020, FALSE, now()),
('a1000001-0001-4000-8000-000000000103', 'chemical exposure', 'Chemical Exposure', 'Previously selectable hazard. Not superseded by hazards.xlsx.', TRUE, 1030, FALSE, now()),
('a1000001-0001-4000-8000-000000000104', 'fire/hot work', 'Fire / Hot Work', 'Previously selectable hazard. Not superseded by hazards.xlsx.', TRUE, 1040, FALSE, now()),
('a1000001-0001-4000-8000-000000000105', 'engulfment', 'Engulfment', 'Previously selectable hazard. Not superseded by hazards.xlsx.', TRUE, 1050, FALSE, now()),
('a1000001-0001-4000-8000-000000000106', 'excavation/cave-in', 'Excavation / Cave-In', 'Previously selectable hazard. Not superseded by hazards.xlsx.', TRUE, 1060, FALSE, now()),
('a1000001-0001-4000-8000-000000000107', 'underground utilities', 'Underground Utilities', 'Previously selectable hazard. Not superseded by hazards.xlsx.', TRUE, 1070, FALSE, now()),
('a1000001-0001-4000-8000-000000000108', 'traffic', 'Traffic', 'Previously selectable hazard. Not superseded by hazards.xlsx.', TRUE, 1080, FALSE, now()),
('a1000001-0001-4000-8000-000000000109', 'water', 'Water', 'Previously selectable hazard. Not superseded by hazards.xlsx.', TRUE, 1090, FALSE, now()),
('a1000001-0001-4000-8000-00000000010a', 'electrical', 'Electrical', 'Previously selectable hazard. Not superseded by hazards.xlsx.', TRUE, 1100, FALSE, now())
ON CONFLICT ("Code") DO NOTHING;

INSERT INTO ppe_definitions ("Id", "Code", "Name", "Description", "Enabled", "DisplayOrder", "Classification", "IsPlaceholder", "CreatedAt")
VALUES
('b2000001-0001-4000-8000-000000000001', 'HARD_HAT', 'Hard Hat', 'Plant standard PPE', TRUE, 10, 'PLANT_STANDARD', FALSE, now()),
('b2000001-0001-4000-8000-000000000002', 'SAFETY_GLASSES', 'Safety Glasses', 'Plant standard PPE', TRUE, 20, 'PLANT_STANDARD', FALSE, now()),
('b2000001-0001-4000-8000-000000000003', 'FR_CLOTHING', 'FR Clothing', 'Plant standard PPE', TRUE, 30, 'PLANT_STANDARD', FALSE, now()),
('b2000001-0001-4000-8000-000000000004', 'STEEL_TOE_BOOTS', 'Steel-Toe Boots', 'Plant standard PPE', TRUE, 40, 'PLANT_STANDARD', FALSE, now()),
('b2000001-0001-4000-8000-000000000005', 'GLOVES', 'Gloves', 'Plant standard PPE', TRUE, 50, 'PLANT_STANDARD', FALSE, now()),
('b2000001-0001-4000-8000-000000000006', 'HEARING_PROTECTION', 'Hearing Protection', 'Plant standard PPE', TRUE, 60, 'PLANT_STANDARD', FALSE, now()),
('b2000001-0001-4000-8000-000000000011', 'RESPIRATORY', 'Respiratory Protection', 'Additional PPE. Selecting it requires APR or ASR.', TRUE, 10, 'ADDITIONAL', FALSE, now()),
('b2000001-0001-4000-8000-000000000012', 'GOGGLES', 'Goggles', 'Additional PPE', TRUE, 20, 'ADDITIONAL', FALSE, now()),
('b2000001-0001-4000-8000-000000000013', 'FACE_SHIELD', 'Face Shield', 'Additional PPE', TRUE, 30, 'ADDITIONAL', FALSE, now()),
('b2000001-0001-4000-8000-000000000014', 'CHEMICAL_SUIT', 'Chemical Suit', 'Additional PPE', TRUE, 40, 'ADDITIONAL', FALSE, now()),
('b2000001-0001-4000-8000-000000000015', 'CHEMICAL_GLOVES', 'Chemical Gloves', 'Additional PPE', TRUE, 50, 'ADDITIONAL', FALSE, now()),
('b2000001-0001-4000-8000-000000000016', 'CHEMICAL_BOOTS', 'Chemical Boots', 'Additional PPE', TRUE, 60, 'ADDITIONAL', FALSE, now())
ON CONFLICT ("Code") DO NOTHING;

INSERT INTO fire_extinguisher_definitions ("Id", "Code", "Name", "Description", "Enabled", "DisplayOrder", "IsPlaceholder", "CreatedAt")
VALUES
('c3000001-0001-4000-8000-000000000001', 'CO2', 'CO₂', 'Hot Work control. Not PPE.', TRUE, 10, FALSE, now()),
('c3000001-0001-4000-8000-000000000002', 'DRY_CHEMICAL_MULTIPURPOSE', 'Dry Chemical Multipurpose', 'Hot Work control. Not PPE.', TRUE, 20, FALSE, now())
ON CONFLICT ("Code") DO NOTHING;

INSERT INTO control_definitions ("Id", "Code", "Name", "Description", "Enabled", "DisplayOrder", "IsPlaceholder", "CreatedAt")
VALUES
('e5000001-0001-4000-8000-000000000020', 'JSA', 'JSA', 'Previously selectable control. Not mandatory unless an approved rule requires it.', TRUE, 10, FALSE, now()),
('e5000001-0001-4000-8000-000000000021', 'SOP', 'SOP', 'Previously selectable control. Not mandatory unless an approved rule requires it.', TRUE, 20, FALSE, now()),
('e5000001-0001-4000-8000-000000000022', 'LOTO', 'LOTO', 'Previously selectable control. Not mandatory unless an approved rule requires it.', TRUE, 30, FALSE, now()),
('e5000001-0001-4000-8000-000000000023', 'barricades', 'Barricades', 'Previously selectable control. Not mandatory unless an approved rule requires it.', TRUE, 40, FALSE, now()),
('e5000001-0001-4000-8000-000000000024', 'ventilation', 'Ventilation', 'Previously selectable control. Not mandatory unless an approved rule requires it.', TRUE, 50, FALSE, now()),
('e5000001-0001-4000-8000-000000000025', 'monitoring', 'Monitoring', 'Previously selectable control. Not mandatory unless an approved rule requires it.', TRUE, 60, FALSE, now()),
('e5000001-0001-4000-8000-000000000026', 'fire watch', 'Fire Watch', 'Previously selectable control. Not mandatory unless an approved rule requires it.', TRUE, 70, FALSE, now()),
('e5000001-0001-4000-8000-000000000027', 'rescue', 'Rescue', 'Previously selectable control. Not mandatory unless an approved rule requires it.', TRUE, 80, FALSE, now()),
('e5000001-0001-4000-8000-000000000028', 'PPE', 'PPE', 'Previously selectable control. Not mandatory unless an approved rule requires it.', TRUE, 90, FALSE, now()),
('e5000001-0001-4000-8000-000000000001', 'FIRE_EXTINGUISHER', 'Fire Extinguisher', 'Control. Reveals extinguisher type. Not PPE.', TRUE, 200, FALSE, now()),
('e5000001-0001-4000-8000-000000000002', 'FALL_PROTECTION_HARNESS', 'Fall Protection Harness', 'Working at Heights control.', TRUE, 210, FALSE, now()),
('e5000001-0001-4000-8000-000000000029', 'other controls', 'Other Controls', 'Previously selectable control. Requires a manual description.', TRUE, 900, FALSE, now())
ON CONFLICT ("Code") DO NOTHING;

INSERT INTO work_types ("Id", "Code", "Name", "Description", "Enabled", "DisplayOrder", "CreatedAt")
VALUES
('f6000001-0001-4000-8000-000000000001', 'ENTRY', 'Entry', 'Recorded for review. Does not assign a specialty classification.', TRUE, 10, now()),
('f6000001-0001-4000-8000-000000000002', 'HOT_WORK', 'Hot Work', 'Activates the Hot Work classification.', TRUE, 20, now()),
('f6000001-0001-4000-8000-000000000003', 'CONTROL_OF_HAZARDOUS_ENERGY', 'Control of Hazardous Energy', 'Activates the LOTO isolation module.', TRUE, 30, now()),
('f6000001-0001-4000-8000-000000000004', 'LINE_BREAK', 'Line Break', 'Recorded for review. Does not assign a specialty classification.', TRUE, 40, now()),
('f6000001-0001-4000-8000-000000000005', 'CONFINED_SPACE', 'Confined Space', 'Activates the Confined Space classification.', TRUE, 50, now()),
('f6000001-0001-4000-8000-000000000006', 'EXCAVATION', 'Excavation', 'Activates the Excavation classification.', TRUE, 60, now()),
('f6000001-0001-4000-8000-000000000007', 'LIVE_ELECTRICAL', 'Live Electrical Work', 'Activates the Live Electrical classification.', TRUE, 70, now()),
('f6000001-0001-4000-8000-000000000008', 'OPENING_BLINDING', 'Opening & Blinding', 'Activates the Opening & Blinding classification.', TRUE, 80, now())
ON CONFLICT ("Code") DO NOTHING;

INSERT INTO department_definitions ("Id", "Code", "Name", "Description", "Enabled", "DisplayOrder", "IsPlaceholder", "CreatedAt")
VALUES
('g7000001-0001-4000-8000-000000000001', 'MECH', 'Mechanical', 'Confirmed LCY department', TRUE, 10, FALSE, now()),
('g7000001-0001-4000-8000-000000000002', 'CIVIL', 'Civil', 'Confirmed LCY department', TRUE, 20, FALSE, now()),
('g7000001-0001-4000-8000-000000000003', 'IE', 'I&E', 'Confirmed LCY department', TRUE, 30, FALSE, now()),
('g7000001-0001-4000-8000-000000000004', 'ENG', 'Engineering', 'Confirmed LCY department', TRUE, 40, FALSE, now())
ON CONFLICT ("Code") DO NOTHING;

INSERT INTO permit_field_definitions (
    "Id", "PermitType", "ModuleKind", "Code", "Label", "FieldType", "Required", "DisplayOrder", "Enabled", "IsPlaceholder", "ConfigurationVersion")
SELECT gen_random_uuid(), v.permit_type, NULLIF(v.module_kind, ''), v.code, v.label, v.field_type, v.required, v.display_order, TRUE, FALSE, fp."PublishedVersion"
FROM form_publications fp
JOIN (VALUES
    ('GENERAL_WORK', '', 'EQUIPMENT_IN_SERVICE', 'Is equipment in service?', 'YES_NO', FALSE, 10),
    ('ANY', 'WORKING_AT_HEIGHT', 'WAH_PLATFORM', 'Work platform', 'SINGLE_SELECT', TRUE, 100),
    ('ANY', 'WORKING_AT_HEIGHT', 'WAH_PLATFORM_OTHER', 'Specify work platform', 'TEXT', TRUE, 105),
    ('ANY', 'WORKING_AT_HEIGHT', 'WAH_FALL_PROTECTION_HARNESS', 'Fall Protection Harness', 'CHECKBOX', FALSE, 108),
    ('ANY', 'WORKING_AT_HEIGHT', 'WAH_FALL_PROTECTION', 'Fall protection method', 'TEXT', FALSE, 110),
    ('ANY', 'WORKING_AT_HEIGHT', 'WAH_ADDITIONAL_PPE', 'Additional PPE for working at heights', 'MULTI_SELECT', FALSE, 120),
    ('ANY', 'WORKING_AT_HEIGHT', 'WAH_CONTROLS', 'Applicable controls for working at heights', 'MULTI_SELECT', FALSE, 130),
    ('ANY', '', 'RESPIRATORY_TYPE', 'Respiratory protection type', 'SINGLE_SELECT', TRUE, 60),
    ('HOT_WORK', 'HOT_WORK', 'VESSEL_VENTED', 'Has the vessel been vented or drained?', 'YES_NO', FALSE, 200),
    ('HOT_WORK', 'HOT_WORK', 'VESSEL_BLINDED', 'Has the vessel been blinded?', 'YES_NO', FALSE, 210),
    ('HOT_WORK', 'HOT_WORK', 'BLIND_LIST_VERIFIED', 'Has the blind list been verified?', 'YES_NO', FALSE, 220),
    ('HOT_WORK', 'HOT_WORK', 'VESSEL_CLEANED', 'Has the vessel been cleaned or steamed?', 'YES_NO', FALSE, 230),
    ('HOT_WORK', 'HOT_WORK', 'CLEANING_MATERIAL', 'Cleaning material used', 'TEXT', TRUE, 240),
    ('CONFINED_SPACE', 'CONFINED_SPACE', 'CS_VESSEL_VENTED', 'Has the vessel been vented or drained?', 'YES_NO', FALSE, 300),
    ('CONFINED_SPACE', 'CONFINED_SPACE', 'CS_VESSEL_BLINDED', 'Has the vessel been blinded?', 'YES_NO', FALSE, 310),
    ('CONFINED_SPACE', 'CONFINED_SPACE', 'CS_BLIND_LIST_VERIFIED', 'Has the blind list been verified?', 'YES_NO', FALSE, 320),
    ('CONFINED_SPACE', 'CONFINED_SPACE', 'CS_VESSEL_CLEANED', 'Has the vessel been cleaned or steamed?', 'YES_NO', FALSE, 330),
    ('CONFINED_SPACE', 'CONFINED_SPACE', 'CS_CLEANING_MATERIAL', 'Cleaning material used', 'TEXT', TRUE, 340),
    ('ANY', '', 'FIRE_EXTINGUISHER_TYPE', 'Fire extinguisher type', 'CATALOG_PICKER', FALSE, 250),
    ('GENERAL_WORK', '', 'MATERIALS', 'Materials Being Used', 'MULTILINE_TEXT', FALSE, 50),
    ('OPENING_BLINDING', 'OPENING_BLINDING', 'OB_VESSEL_VENTED', 'Has the vessel been vented or drained?', 'YES_NO', FALSE, 400),
    ('OPENING_BLINDING', 'OPENING_BLINDING', 'OB_VESSEL_BLINDED', 'Has the vessel been blinded?', 'YES_NO', FALSE, 410),
    ('OPENING_BLINDING', 'OPENING_BLINDING', 'OB_BLIND_LIST_VERIFIED', 'Has the blind list been verified?', 'YES_NO', FALSE, 420),
    ('OPENING_BLINDING', 'OPENING_BLINDING', 'OB_VESSEL_CLEANED', 'Has the vessel been cleaned or steamed?', 'YES_NO', FALSE, 430),
    ('OPENING_BLINDING', 'OPENING_BLINDING', 'OB_CLEANING_MATERIAL', 'Cleaning material used', 'TEXT', TRUE, 440)
) AS v(permit_type, module_kind, code, label, field_type, required, display_order) ON TRUE
WHERE fp."Id" = 1
  AND NOT EXISTS (SELECT 1 FROM permit_field_definitions);

-- Attach platforms and respiratory types to the field row that already exists.
-- A missing WAH_PLATFORM or RESPIRATORY_TYPE field is added without replacing other fields.
INSERT INTO permit_field_definitions (
    "Id", "PermitType", "ModuleKind", "Code", "Label", "FieldType", "Required", "DisplayOrder", "Enabled", "IsPlaceholder", "ConfigurationVersion")
SELECT gen_random_uuid(), v.permit_type, NULLIF(v.module_kind, ''), v.code, v.label, v.field_type, v.required, v.display_order, TRUE, FALSE, fp."PublishedVersion"
FROM form_publications fp
JOIN (VALUES
    ('ANY', 'WORKING_AT_HEIGHT', 'WAH_PLATFORM', 'Work platform', 'SINGLE_SELECT', TRUE, 100),
    ('ANY', '', 'RESPIRATORY_TYPE', 'Respiratory protection type', 'SINGLE_SELECT', TRUE, 60)
) AS v(permit_type, module_kind, code, label, field_type, required, display_order) ON TRUE
WHERE fp."Id" = 1
  AND NOT EXISTS (
      SELECT 1 FROM permit_field_definitions existing WHERE existing."Code" = v.code
  );

INSERT INTO permit_field_choices ("Id", "FieldDefinitionId", "Code", "Label", "DisplayOrder", "IsPlaceholder", "Enabled")
SELECT gen_random_uuid(), field."Id", v.code, v.label, v.display_order, FALSE, TRUE
FROM permit_field_definitions field
JOIN (VALUES
    ('WAH_PLATFORM', 'JLG', 'JLG', 10),
    ('WAH_PLATFORM', 'SCISSOR_LIFT', 'Scissor Lift', 20),
    ('WAH_PLATFORM', 'PERSONNEL_BASKET', 'Personnel Basket', 30),
    ('WAH_PLATFORM', 'LADDER', 'Ladder', 40),
    ('WAH_PLATFORM', 'SCAFFOLD', 'Scaffold', 50),
    ('WAH_PLATFORM', 'OTHER', 'Other', 90),
    ('RESPIRATORY_TYPE', 'APR', 'APR', 10),
    ('RESPIRATORY_TYPE', 'ASR', 'ASR', 20)
) AS v(field_code, code, label, display_order) ON field."Code" = v.field_code
WHERE NOT EXISTS (
    SELECT 1 FROM permit_field_choices choice
    WHERE choice."FieldDefinitionId" = field."Id" AND choice."Code" = v.code
);

INSERT INTO permit_rules ("Id", "ConfigurationVersion", "ConditionCode", "ConditionValue", "Action", "ActionTarget", "Enabled")
SELECT gen_random_uuid(), fp."PublishedVersion", v.condition_code, v.condition_value, v.action, v.target, TRUE
FROM form_publications fp
JOIN (VALUES
    ('HAZARD', 'FALL', 'REQUIRE_MODULE', 'WORKING_AT_HEIGHT'),
    ('HAZARD', 'fall', 'REQUIRE_MODULE', 'WORKING_AT_HEIGHT'),
    ('HAZARD', 'FALL', 'SHOW_FIELD', 'WAH_PLATFORM'),
    ('HAZARD', 'fall', 'SHOW_FIELD', 'WAH_PLATFORM'),
    ('HAZARD', 'FALL', 'REQUIRE_FIELD', 'WAH_PLATFORM'),
    ('HAZARD', 'fall', 'REQUIRE_FIELD', 'WAH_PLATFORM'),
    ('HAZARD', 'FALL', 'SHOW_FIELD', 'WAH_FALL_PROTECTION_HARNESS'),
    ('HAZARD', 'fall', 'SHOW_FIELD', 'WAH_FALL_PROTECTION_HARNESS'),
    ('HAZARD', 'FALL', 'SHOW_FIELD', 'WAH_FALL_PROTECTION'),
    ('HAZARD', 'fall', 'SHOW_FIELD', 'WAH_FALL_PROTECTION'),
    ('HAZARD', 'FALL', 'SHOW_FIELD', 'WAH_ADDITIONAL_PPE'),
    ('HAZARD', 'fall', 'SHOW_FIELD', 'WAH_ADDITIONAL_PPE'),
    ('HAZARD', 'FALL', 'SHOW_FIELD', 'WAH_CONTROLS'),
    ('HAZARD', 'fall', 'SHOW_FIELD', 'WAH_CONTROLS'),
    ('ANSWER', 'WAH_PLATFORM=OTHER', 'SHOW_FIELD', 'WAH_PLATFORM_OTHER'),
    ('ANSWER', 'WAH_PLATFORM=OTHER', 'REQUIRE_FIELD', 'WAH_PLATFORM_OTHER'),
    ('PPE_SELECTED', 'RESPIRATORY', 'SHOW_FIELD', 'RESPIRATORY_TYPE'),
    ('PPE_SELECTED', 'RESPIRATORY', 'REQUIRE_FIELD', 'RESPIRATORY_TYPE'),
    ('CONTROL', 'FIRE_EXTINGUISHER', 'SHOW_FIELD', 'FIRE_EXTINGUISHER_TYPE'),
    ('CLASSIFICATION', 'HOT_WORK', 'SHOW_FIELD', 'FIRE_EXTINGUISHER_TYPE'),
    ('ANSWER', 'VESSEL_CLEANED=true', 'SHOW_FIELD', 'CLEANING_MATERIAL'),
    ('ANSWER', 'VESSEL_CLEANED=true', 'REQUIRE_FIELD', 'CLEANING_MATERIAL'),
    ('ANSWER', 'CS_VESSEL_CLEANED=true', 'SHOW_FIELD', 'CS_CLEANING_MATERIAL'),
    ('ANSWER', 'CS_VESSEL_CLEANED=true', 'REQUIRE_FIELD', 'CS_CLEANING_MATERIAL'),
    ('ANSWER', 'OB_VESSEL_CLEANED=true', 'SHOW_FIELD', 'OB_CLEANING_MATERIAL'),
    ('ANSWER', 'OB_VESSEL_CLEANED=true', 'REQUIRE_FIELD', 'OB_CLEANING_MATERIAL')
) AS v(condition_code, condition_value, action, target) ON TRUE
WHERE fp."Id" = 1
  AND NOT EXISTS (SELECT 1 FROM permit_rules);

INSERT INTO published_catalog_items (
    "Id", "ConfigurationVersion", "Catalog", "Code", "Name", "Description", "Classification", "Enabled", "DisplayOrder", "IsPlaceholder")
SELECT gen_random_uuid(), fp."PublishedVersion", source.catalog, source.code, source.name, source.description, source.classification, source.enabled, source.display_order, source.placeholder
FROM form_publications fp
JOIN (
    SELECT 'HAZARD' AS catalog, "Code" AS code, "Name" AS name, "Description" AS description, 'HAZARD' AS classification, "Enabled" AS enabled, "DisplayOrder" AS display_order, "IsPlaceholder" AS placeholder FROM hazard_definitions
    UNION ALL
    SELECT 'CONTROL', "Code", "Name", "Description", 'CONTROL', "Enabled", "DisplayOrder", "IsPlaceholder" FROM control_definitions
    UNION ALL
    SELECT 'PPE', "Code", "Name", "Description", "Classification"::text, "Enabled", "DisplayOrder", "IsPlaceholder" FROM ppe_definitions
    UNION ALL
    SELECT 'FIRE_EXTINGUISHER', "Code", "Name", "Description", 'FIRE_EXTINGUISHER', "Enabled", "DisplayOrder", "IsPlaceholder" FROM fire_extinguisher_definitions
    UNION ALL
    SELECT 'WORK_PLATFORM', platform.code, platform.name, platform.description, 'WORK_PLATFORM', platform.enabled, platform.display_order, platform.placeholder
    FROM (
        SELECT DISTINCT ON (choice."Code")
            choice."Code" AS code,
            choice."Label" AS name,
            choice."Description" AS description,
            choice."Enabled" AS enabled,
            choice."DisplayOrder" AS display_order,
            choice."IsPlaceholder" AS placeholder
        FROM permit_field_choices choice
        JOIN permit_field_definitions field
          ON field."Id" = choice."FieldDefinitionId"
         AND field."Code" = 'WAH_PLATFORM'
        ORDER BY choice."Code", field."ConfigurationVersion" DESC
    ) platform
    UNION ALL
    SELECT 'DEPARTMENT', "Code", "Name", "Description", 'DEPARTMENT', "Enabled", "DisplayOrder", "IsPlaceholder" FROM department_definitions
    UNION ALL
    SELECT 'WORK_ACTIVITY', "Code", "Name", "Description", 'WORK_ACTIVITY', "Enabled", "DisplayOrder", FALSE FROM work_types
) AS source ON TRUE
WHERE fp."Id" = 1
  AND fp."PublishedVersion" > 0
  AND NOT EXISTS (
      SELECT 1 FROM published_catalog_items existing
      WHERE existing."ConfigurationVersion" = fp."PublishedVersion"
        AND existing."Catalog" = source.catalog
        AND existing."Code" = source.code
  );

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
SELECT '20261214155238_AuthoritativeSafetyCatalogs', '9.0.16'
WHERE NOT EXISTS (
    SELECT 1 FROM "__EFMigrationsHistory"
    WHERE "MigrationId" = '20261214155238_AuthoritativeSafetyCatalogs'
);
