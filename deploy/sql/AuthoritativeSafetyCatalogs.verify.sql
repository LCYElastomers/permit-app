-- Read-only checks after deploy/sql/AuthoritativeSafetyCatalogs.sql.
-- Work platforms and respiratory types are permit_field_choices.
-- This file does not insert, update, or delete.

SELECT 'work_activities' AS catalog, COUNT(*) AS records, COUNT(*) FILTER (WHERE "Enabled") AS enabled, COUNT(DISTINCT "Code") AS distinct_codes
FROM work_types
UNION ALL
SELECT 'hazards', COUNT(*), COUNT(*) FILTER (WHERE "Enabled"), COUNT(DISTINCT "Code") FROM hazard_definitions
UNION ALL
SELECT 'controls', COUNT(*), COUNT(*) FILTER (WHERE "Enabled"), COUNT(DISTINCT "Code") FROM control_definitions
UNION ALL
SELECT 'ppe', COUNT(*), COUNT(*) FILTER (WHERE "Enabled"), COUNT(DISTINCT "Code") FROM ppe_definitions
UNION ALL
SELECT 'fire_extinguishers', COUNT(*), COUNT(*) FILTER (WHERE "Enabled"), COUNT(DISTINCT "Code") FROM fire_extinguisher_definitions
UNION ALL
SELECT 'work_platforms', COUNT(*), COUNT(*) FILTER (WHERE choice."Enabled"), COUNT(DISTINCT choice."Code")
FROM permit_field_choices choice
JOIN permit_field_definitions field ON field."Id" = choice."FieldDefinitionId" AND field."Code" = 'WAH_PLATFORM'
UNION ALL
SELECT 'respiratory_types', COUNT(*), COUNT(*) FILTER (WHERE choice."Enabled"), COUNT(DISTINCT choice."Code")
FROM permit_field_choices choice
JOIN permit_field_definitions field ON field."Id" = choice."FieldDefinitionId" AND field."Code" = 'RESPIRATORY_TYPE'
UNION ALL
SELECT 'departments', COUNT(*), COUNT(*) FILTER (WHERE "Enabled"), COUNT(DISTINCT "Code") FROM department_definitions
ORDER BY catalog;

-- Duplicate stable codes. Expect zero rows.
-- A platform or respiratory code may exist once per field version. A duplicate is two rows for the same field.
SELECT 'work_activities' AS catalog, "Code", COUNT(*)::bigint FROM work_types GROUP BY "Code" HAVING COUNT(*) > 1
UNION ALL SELECT 'hazards', "Code", COUNT(*) FROM hazard_definitions GROUP BY "Code" HAVING COUNT(*) > 1
UNION ALL SELECT 'controls', "Code", COUNT(*) FROM control_definitions GROUP BY "Code" HAVING COUNT(*) > 1
UNION ALL SELECT 'ppe', "Code", COUNT(*) FROM ppe_definitions GROUP BY "Code" HAVING COUNT(*) > 1
UNION ALL SELECT 'fire_extinguishers', "Code", COUNT(*) FROM fire_extinguisher_definitions GROUP BY "Code" HAVING COUNT(*) > 1
UNION ALL
SELECT 'work_platforms', choice."Code", COUNT(*)
FROM permit_field_choices choice
JOIN permit_field_definitions field ON field."Id" = choice."FieldDefinitionId" AND field."Code" = 'WAH_PLATFORM'
GROUP BY choice."FieldDefinitionId", choice."Code"
HAVING COUNT(*) > 1
UNION ALL
SELECT 'respiratory_types', choice."Code", COUNT(*)
FROM permit_field_choices choice
JOIN permit_field_definitions field ON field."Id" = choice."FieldDefinitionId" AND field."Code" = 'RESPIRATORY_TYPE'
GROUP BY choice."FieldDefinitionId", choice."Code"
HAVING COUNT(*) > 1
UNION ALL SELECT 'departments', "Code", COUNT(*) FROM department_definitions GROUP BY "Code" HAVING COUNT(*) > 1;

-- Recovered codes that are still missing. Expect zero rows.
SELECT missing.catalog, missing.code
FROM (VALUES
    ('work_activities', 'ENTRY'), ('work_activities', 'HOT_WORK'), ('work_activities', 'CONTROL_OF_HAZARDOUS_ENERGY'),
    ('work_activities', 'LINE_BREAK'), ('work_activities', 'CONFINED_SPACE'), ('work_activities', 'EXCAVATION'),
    ('work_activities', 'LIVE_ELECTRICAL'), ('work_activities', 'OPENING_BLINDING'),
    ('hazards', 'FALL'), ('hazards', 'CHEMICAL_EXPOSURE'), ('hazards', 'atmospheric'), ('hazards', 'electrical'),
    ('controls', 'JSA'), ('controls', 'barricades'), ('controls', 'fire watch'), ('controls', 'other controls'),
    ('controls', 'FIRE_EXTINGUISHER'), ('controls', 'FALL_PROTECTION_HARNESS'),
    ('ppe', 'HARD_HAT'), ('ppe', 'RESPIRATORY'),
    ('fire_extinguishers', 'CO2'), ('fire_extinguishers', 'DRY_CHEMICAL_MULTIPURPOSE'),
    ('work_platforms', 'JLG'), ('work_platforms', 'SCISSOR_LIFT'), ('work_platforms', 'PERSONNEL_BASKET'),
    ('work_platforms', 'LADDER'), ('work_platforms', 'SCAFFOLD'), ('work_platforms', 'OTHER'),
    ('respiratory_types', 'APR'), ('respiratory_types', 'ASR'),
    ('departments', 'MECH'), ('departments', 'CIVIL'), ('departments', 'IE'), ('departments', 'ENG')
) AS missing(catalog, code)
WHERE (catalog = 'work_activities' AND NOT EXISTS (SELECT 1 FROM work_types row WHERE row."Code" = missing.code))
   OR (catalog = 'hazards' AND NOT EXISTS (SELECT 1 FROM hazard_definitions row WHERE row."Code" = missing.code))
   OR (catalog = 'controls' AND NOT EXISTS (SELECT 1 FROM control_definitions row WHERE row."Code" = missing.code))
   OR (catalog = 'ppe' AND NOT EXISTS (SELECT 1 FROM ppe_definitions row WHERE row."Code" = missing.code))
   OR (catalog = 'fire_extinguishers' AND NOT EXISTS (SELECT 1 FROM fire_extinguisher_definitions row WHERE row."Code" = missing.code))
   OR (catalog = 'work_platforms' AND NOT EXISTS (
        SELECT 1 FROM permit_field_choices choice
        JOIN permit_field_definitions field ON field."Id" = choice."FieldDefinitionId"
        WHERE field."Code" = 'WAH_PLATFORM' AND choice."Code" = missing.code))
   OR (catalog = 'respiratory_types' AND NOT EXISTS (
        SELECT 1 FROM permit_field_choices choice
        JOIN permit_field_definitions field ON field."Id" = choice."FieldDefinitionId"
        WHERE field."Code" = 'RESPIRATORY_TYPE' AND choice."Code" = missing.code))
   OR (catalog = 'departments' AND NOT EXISTS (SELECT 1 FROM department_definitions row WHERE row."Code" = missing.code));

-- Existing rows whose display name differs from the recovered name.
-- These are preserved administrator edits. Review them. Do not overwrite them.
SELECT 'hazards' AS catalog, row."Code", row."Name" AS current_name, expected.name AS recovered_name
FROM hazard_definitions row
JOIN (VALUES
    ('FALL', 'Working at Heights'),
    ('atmospheric', 'Atmospheric'),
    ('electrical', 'Electrical')
) AS expected(code, name) ON expected.code = row."Code"
WHERE row."Name" IS DISTINCT FROM expected.name
UNION ALL
SELECT 'controls', row."Code", row."Name", expected.name
FROM control_definitions row
JOIN (VALUES
    ('fire watch', 'Fire Watch'),
    ('barricades', 'Barricades'),
    ('FIRE_EXTINGUISHER', 'Fire Extinguisher')
) AS expected(code, name) ON expected.code = row."Code"
WHERE row."Name" IS DISTINCT FROM expected.name
UNION ALL
SELECT 'work_platforms', choice."Code", choice."Label", expected.name
FROM permit_field_choices choice
JOIN permit_field_definitions field ON field."Id" = choice."FieldDefinitionId" AND field."Code" = 'WAH_PLATFORM'
JOIN (VALUES
    ('JLG', 'JLG'),
    ('SCISSOR_LIFT', 'Scissor Lift'),
    ('PERSONNEL_BASKET', 'Personnel Basket'),
    ('LADDER', 'Ladder'),
    ('SCAFFOLD', 'Scaffold'),
    ('OTHER', 'Other')
) AS expected(code, name) ON expected.code = choice."Code"
WHERE choice."Label" IS DISTINCT FROM expected.name;

SELECT "PublishedVersion", "PublishedAt",
       (SELECT COUNT(*) FROM published_catalog_items item WHERE item."ConfigurationVersion" = publication."PublishedVersion") AS snapshot_rows
FROM form_publications publication
WHERE "Id" = 1;
