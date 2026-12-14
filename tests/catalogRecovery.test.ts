import { readdirSync, readFileSync } from "node:fs";
import { describe, expect, it } from "vitest";
import { APPROVED_HAZARDS, PREVIOUSLY_SELECTABLE_HAZARDS, PLANT_STANDARD_PPE, ADDITIONAL_PPE, FIRE_EXTINGUISHER_TYPES, WORK_PLATFORMS } from "../src/services/plantSafetyCatalogs";
import { CONTROLS } from "../src/workflow";
import { WORK_ACTIVITIES } from "../src/services/workActivities";

const sql = readFileSync("deploy/sql/AuthoritativeSafetyCatalogs.sql", "utf8");
const verifySql = readFileSync("deploy/sql/AuthoritativeSafetyCatalogs.verify.sql", "utf8");

/** Tables created by EF migrations through Phase3ConditionalFormsCatalogs, before work_platform_definitions. */
function appliedPhase3Tables(): Set<string> {
  const directory = "server/PermitControl.Infrastructure/Persistence/Migrations";
  const tables = new Set<string>(["__EFMigrationsHistory", "published_catalog_items"]);
  for (const file of readdirSync(directory)) {
    if (!file.endsWith(".cs") || file.endsWith(".Designer.cs")) continue;
    if (file.slice(0, 14) > "20261211193859") continue;
    const source = readFileSync(`${directory}/${file}`, "utf8");
    for (const match of source.matchAll(/name:\s*"([a-z0-9_]+)"/g)) tables.add(match[1]);
  }
  return tables;
}

function referencedTables(script: string): string[] {
  const names = new Set<string>();
  for (const match of script.matchAll(/\b(?:INSERT\s+INTO|UPDATE|FROM|JOIN)\s+("?[A-Za-z_][A-Za-z0-9_]*"?)/g)) {
    const name = match[1].replaceAll('"', "");
    if (name.includes("_")) names.add(name);
  }
  return [...names];
}

describe("catalog reconciliation script", () => {
  it("inserts recovered selections and does not overwrite or disable existing rows", () => {
    expect(sql).toContain('ON CONFLICT ("Code") DO NOTHING');
    expect(sql).not.toMatch(/DO UPDATE SET[\s\S]*"Name"/);
    expect(sql).not.toMatch(/SET "Enabled" = FALSE/i);
    expect(sql).not.toMatch(/DELETE FROM/i);
  });

  it("keeps the stable hazard and extinguisher identifiers", () => {
    expect(sql).toContain("'a1000001-0001-4000-8000-000000000001', 'CHEMICAL_EXPOSURE'");
    expect(sql).toContain("'a1000001-0001-4000-8000-00000000001d', 'FALL'");
    expect(sql).toContain("'e5000001-0001-4000-8000-000000000001', 'FIRE_EXTINGUISHER'");
    expect(sql).toContain("'e5000001-0001-4000-8000-000000000002', 'FALL_PROTECTION_HARNESS'");
  });

  it("recovers every previously selectable control, hazard, activity, and confirmed catalog code", () => {
    for (const code of CONTROLS) expect(sql).toContain(`'${code}'`);
    for (const item of APPROVED_HAZARDS) expect(sql).toContain(`'${item.code}'`);
    for (const item of PREVIOUSLY_SELECTABLE_HAZARDS) expect(sql).toContain(`'${item.code}'`);
    for (const item of PLANT_STANDARD_PPE) expect(sql).toContain(`'${item.code}'`);
    for (const item of ADDITIONAL_PPE) expect(sql).toContain(`'${item.code}'`);
    for (const item of FIRE_EXTINGUISHER_TYPES) expect(sql).toContain(`'${item.code}'`);
    for (const item of WORK_PLATFORMS) expect(sql).toContain(`'${item.code}'`);
    for (const item of WORK_ACTIVITIES) expect(sql).toContain(`'${item.code}'`);
    for (const code of ["APR", "ASR", "MECH", "CIVIL", "IE", "ENG"]) expect(sql).toContain(`'${code}'`);
    expect(sql).not.toContain("'BARRICADES'");
    expect(sql).not.toContain("'OTHER_CONTROLS'");
  });

  it("stores work platforms on the existing WAH_PLATFORM field", () => {
    expect(sql).not.toMatch(/\b(?:INTO|FROM|JOIN|UPDATE|TABLE)\s+work_platform_definitions\b/);
    expect(verifySql).not.toMatch(/\b(?:INTO|FROM|JOIN|UPDATE|TABLE)\s+work_platform_definitions\b/);
    expect(sql).toContain("field.\"Code\" = 'WAH_PLATFORM'");
    expect(sql).toContain("('WAH_PLATFORM', 'JLG', 'JLG', 10)");
    expect(sql).toContain("('WAH_PLATFORM', 'OTHER', 'Other', 90)");
    expect(verifySql).toContain("field.\"Code\" = 'WAH_PLATFORM'");
    expect(verifySql).toContain("('respiratory_types', 'APR')");
    expect(verifySql).toContain("('respiratory_types', 'ASR')");
  });

  it("references only tables present in the applied Phase 3 migrations", () => {
    const tables = appliedPhase3Tables();
    expect(tables.has("permit_field_choices")).toBe(true);
    expect(tables.has("permit_field_definitions")).toBe(true);
    expect(tables.has("hazard_definitions")).toBe(true);
    expect(tables.has("control_definitions")).toBe(true);
    expect(tables.has("ppe_definitions")).toBe(true);
    expect(tables.has("fire_extinguisher_definitions")).toBe(true);
    expect(tables.has("department_definitions")).toBe(true);
    expect(tables.has("work_types")).toBe(true);
    expect(tables.has("work_platform_definitions")).toBe(false);
    const unknown = [...referencedTables(sql), ...referencedTables(verifySql)].filter((table) => !tables.has(table));
    expect(unknown).toEqual([]);
  });
});
