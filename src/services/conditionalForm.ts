import type { PermitDraft } from "../types";
import { classificationsFromActivities, unionModulesForDraft } from "./workActivities";
import { compatibilityPermitType } from "./permitClassification";
import { rememberCatalogLabels } from "./catalogLabels";
import {
  ADDITIONAL_PPE,
  FIRE_EXTINGUISHER_TYPES,
  isWorkingAtHeightsHazard,
  PLANT_STANDARD_PPE,
  WORK_PLATFORMS,
} from "./plantSafetyCatalogs";

export type FieldType =
  | "TEXT"
  | "MULTILINE_TEXT"
  | "YES_NO"
  | "CHECKBOX"
  | "NUMBER"
  | "DECIMAL"
  | "DATE"
  | "TIME"
  | "DATETIME"
  | "SINGLE_SELECT"
  | "MULTI_SELECT"
  | "CATALOG_PICKER"
  | "PERSON_PICKER";

export interface PublishedFieldChoice {
  code: string;
  label: string;
  displayOrder: number;
  enabled: boolean;
  isPlaceholder: boolean;
}

export interface PublishedFieldDefinition {
  code: string;
  label: string;
  fieldType: FieldType | string;
  moduleKind: string | null;
  permitType: string;
  required: boolean;
  displayOrder: number;
  enabled: boolean;
  isPlaceholder: boolean;
  choices: PublishedFieldChoice[];
}

export interface PublishedRule {
  conditionCode: string;
  conditionValue: string;
  action: string;
  actionTarget: string;
  enabled: boolean;
}

export interface CatalogItem {
  code: string;
  name: string;
  classification: string;
  isPlaceholder: boolean;
  enabled: boolean;
  displayOrder: number;
}

export interface PublishedFormPack {
  configurationVersion: number;
  fields: PublishedFieldDefinition[];
  rules: PublishedRule[];
}

export interface RequirementEvaluation {
  visibleFields: string[];
  requiredFields: string[];
  requiredModules: string[];
  mandatoryPpe: string[];
  readinessBlockers: string[];
  displayTitle: string;
}

export const YES_NO_TRUE = "true";
export const YES_NO_FALSE = "false";

export function parseYesNo(value: string | undefined | null): boolean | null {
  if (value == null || value.trim() === "") return null;
  const raw = value.trim().toLowerCase();
  if (raw === YES_NO_TRUE || raw === "yes") return true;
  if (raw === YES_NO_FALSE || raw === "no") return false;
  return null;
}

export function encodeYesNo(value: boolean | null): string {
  if (value === true) return YES_NO_TRUE;
  if (value === false) return YES_NO_FALSE;
  return "";
}

const WAH_CHOICES: PublishedFieldChoice[] = WORK_PLATFORMS.map((item) => ({
  code: item.code,
  label: item.name,
  displayOrder: item.displayOrder,
  enabled: true,
  isPlaceholder: false,
}));

const RESPIRATORY_CHOICES: PublishedFieldChoice[] = [
  { code: "APR", label: "APR", displayOrder: 10, enabled: true, isPlaceholder: false },
  { code: "ASR", label: "ASR", displayOrder: 20, enabled: true, isPlaceholder: false },
];

function field(
  code: string,
  label: string,
  fieldType: FieldType,
  moduleKind: string | null,
  permitType: string,
  required: boolean,
  displayOrder: number,
  isPlaceholder = false,
  choices: PublishedFieldChoice[] = [],
): PublishedFieldDefinition {
  return { code, label, fieldType, moduleKind, permitType, required, displayOrder, enabled: true, isPlaceholder, choices };
}

function rule(conditionCode: string, conditionValue: string, action: string, actionTarget: string): PublishedRule {
  return { conditionCode, conditionValue, action, actionTarget, enabled: true };
}

/** Built-in pack mirrors server PublishedFormPacks.Default for offline operation. */
export const DEFAULT_FORM_PACK: PublishedFormPack = {
  configurationVersion: 3,
  fields: [
    field("EQUIPMENT_IN_SERVICE", "Is equipment in service?", "YES_NO", null, "GENERAL_WORK", false, 10),
    field("WAH_PLATFORM", "Work platform", "SINGLE_SELECT", "WORKING_AT_HEIGHT", "ANY", true, 100, false, WAH_CHOICES),
    field("WAH_PLATFORM_OTHER", "Specify work platform", "TEXT", "WORKING_AT_HEIGHT", "ANY", true, 105),
    field("WAH_FALL_PROTECTION_HARNESS", "Fall Protection Harness", "CHECKBOX", "WORKING_AT_HEIGHT", "ANY", false, 108),
    field("WAH_FALL_PROTECTION", "Fall protection method", "TEXT", "WORKING_AT_HEIGHT", "ANY", false, 110),
    field("WAH_ADDITIONAL_PPE", "Additional PPE for working at heights", "MULTI_SELECT", "WORKING_AT_HEIGHT", "ANY", false, 120),
    field("WAH_CONTROLS", "Applicable controls for working at heights", "MULTI_SELECT", "WORKING_AT_HEIGHT", "ANY", false, 130),
    field("RESPIRATORY_TYPE", "Respiratory protection type", "SINGLE_SELECT", null, "ANY", true, 60, false, RESPIRATORY_CHOICES),
    field("VESSEL_VENTED", "Has the vessel been vented or drained?", "YES_NO", "HOT_WORK", "HOT_WORK", false, 200),
    field("VESSEL_BLINDED", "Has the vessel been blinded?", "YES_NO", "HOT_WORK", "HOT_WORK", false, 210),
    field("BLIND_LIST_VERIFIED", "Has the blind list been verified?", "YES_NO", "HOT_WORK", "HOT_WORK", false, 220),
    field("VESSEL_CLEANED", "Has the vessel been cleaned or steamed?", "YES_NO", "HOT_WORK", "HOT_WORK", false, 230),
    field("CLEANING_MATERIAL", "Cleaning material used", "TEXT", "HOT_WORK", "HOT_WORK", true, 240),
    field("CS_VESSEL_VENTED", "Has the vessel been vented or drained?", "YES_NO", "CONFINED_SPACE", "CONFINED_SPACE", false, 300),
    field("CS_VESSEL_BLINDED", "Has the vessel been blinded?", "YES_NO", "CONFINED_SPACE", "CONFINED_SPACE", false, 310),
    field("CS_BLIND_LIST_VERIFIED", "Has the blind list been verified?", "YES_NO", "CONFINED_SPACE", "CONFINED_SPACE", false, 320),
    field("CS_VESSEL_CLEANED", "Has the vessel been cleaned or steamed?", "YES_NO", "CONFINED_SPACE", "CONFINED_SPACE", false, 330),
    field("CS_CLEANING_MATERIAL", "Cleaning material used", "TEXT", "CONFINED_SPACE", "CONFINED_SPACE", true, 340),
    field("FIRE_EXTINGUISHER_TYPE", "Fire extinguisher type", "CATALOG_PICKER", null, "ANY", false, 250),
    field("MATERIALS", "Materials Being Used", "MULTILINE_TEXT", null, "GENERAL_WORK", false, 50),
    field("OB_VESSEL_VENTED", "Has the vessel been vented or drained?", "YES_NO", "OPENING_BLINDING", "OPENING_BLINDING", false, 400),
    field("OB_VESSEL_BLINDED", "Has the vessel been blinded?", "YES_NO", "OPENING_BLINDING", "OPENING_BLINDING", false, 410),
    field("OB_BLIND_LIST_VERIFIED", "Has the blind list been verified?", "YES_NO", "OPENING_BLINDING", "OPENING_BLINDING", false, 420),
    field("OB_VESSEL_CLEANED", "Has the vessel been cleaned or steamed?", "YES_NO", "OPENING_BLINDING", "OPENING_BLINDING", false, 430),
    field("OB_CLEANING_MATERIAL", "Cleaning material used", "TEXT", "OPENING_BLINDING", "OPENING_BLINDING", true, 440),
  ],
  rules: [
    rule("HAZARD", "FALL", "REQUIRE_MODULE", "WORKING_AT_HEIGHT"),
    rule("HAZARD", "fall", "REQUIRE_MODULE", "WORKING_AT_HEIGHT"),
    rule("HAZARD", "FALL", "SHOW_FIELD", "WAH_PLATFORM"),
    rule("HAZARD", "fall", "SHOW_FIELD", "WAH_PLATFORM"),
    rule("HAZARD", "FALL", "REQUIRE_FIELD", "WAH_PLATFORM"),
    rule("HAZARD", "fall", "REQUIRE_FIELD", "WAH_PLATFORM"),
    rule("HAZARD", "FALL", "SHOW_FIELD", "WAH_FALL_PROTECTION_HARNESS"),
    rule("HAZARD", "fall", "SHOW_FIELD", "WAH_FALL_PROTECTION_HARNESS"),
    rule("HAZARD", "FALL", "SHOW_FIELD", "WAH_FALL_PROTECTION"),
    rule("HAZARD", "fall", "SHOW_FIELD", "WAH_FALL_PROTECTION"),
    rule("HAZARD", "FALL", "SHOW_FIELD", "WAH_ADDITIONAL_PPE"),
    rule("HAZARD", "fall", "SHOW_FIELD", "WAH_ADDITIONAL_PPE"),
    rule("HAZARD", "FALL", "SHOW_FIELD", "WAH_CONTROLS"),
    rule("HAZARD", "fall", "SHOW_FIELD", "WAH_CONTROLS"),
    rule("ANSWER", "WAH_PLATFORM=OTHER", "SHOW_FIELD", "WAH_PLATFORM_OTHER"),
    rule("ANSWER", "WAH_PLATFORM=OTHER", "REQUIRE_FIELD", "WAH_PLATFORM_OTHER"),
    rule("PPE_SELECTED", "RESPIRATORY", "SHOW_FIELD", "RESPIRATORY_TYPE"),
    rule("PPE_SELECTED", "RESPIRATORY", "REQUIRE_FIELD", "RESPIRATORY_TYPE"),
    rule("CONTROL", "FIRE_EXTINGUISHER", "SHOW_FIELD", "FIRE_EXTINGUISHER_TYPE"),
    rule("CLASSIFICATION", "HOT_WORK", "SHOW_FIELD", "FIRE_EXTINGUISHER_TYPE"),
    rule("ANSWER", "VESSEL_CLEANED=true", "SHOW_FIELD", "CLEANING_MATERIAL"),
    rule("ANSWER", "VESSEL_CLEANED=true", "REQUIRE_FIELD", "CLEANING_MATERIAL"),
    rule("ANSWER", "CS_VESSEL_CLEANED=true", "SHOW_FIELD", "CS_CLEANING_MATERIAL"),
    rule("ANSWER", "CS_VESSEL_CLEANED=true", "REQUIRE_FIELD", "CS_CLEANING_MATERIAL"),
    rule("ANSWER", "OB_VESSEL_CLEANED=true", "SHOW_FIELD", "OB_CLEANING_MATERIAL"),
    rule("ANSWER", "OB_VESSEL_CLEANED=true", "REQUIRE_FIELD", "OB_CLEANING_MATERIAL"),
  ],
};

export const DEFAULT_ADDITIONAL_PPE: CatalogItem[] = ADDITIONAL_PPE.map((item) => ({
  code: item.code,
  name: item.name,
  classification: "ADDITIONAL",
  isPlaceholder: false,
  enabled: true,
  displayOrder: item.displayOrder,
}));

export const DEFAULT_PLANT_STANDARD_PPE: CatalogItem[] = PLANT_STANDARD_PPE.map((item) => ({
  code: item.code,
  name: item.name,
  classification: "PLANT_STANDARD",
  isPlaceholder: false,
  enabled: true,
  displayOrder: item.displayOrder,
}));

/** Materials are free-text on the Permit; no selectable catalog in Phase 3. */
export const DEFAULT_MATERIALS: CatalogItem[] = [];

/** Confirmed LCY departments for Company Type = LCY. */
export const DEFAULT_DEPARTMENTS: CatalogItem[] = [
  { code: "MECH", name: "Mechanical", classification: "DEPARTMENT", isPlaceholder: false, enabled: true, displayOrder: 10 },
  { code: "CIVIL", name: "Civil", classification: "DEPARTMENT", isPlaceholder: false, enabled: true, displayOrder: 20 },
  { code: "IE", name: "I&E", classification: "DEPARTMENT", isPlaceholder: false, enabled: true, displayOrder: 30 },
  { code: "ENG", name: "Engineering", classification: "DEPARTMENT", isPlaceholder: false, enabled: true, displayOrder: 40 },
];

export const CONFIRMED_DEPARTMENT_CODES = new Set(DEFAULT_DEPARTMENTS.map((item) => item.code));

export const DEFAULT_FIRE_EXTINGUISHERS: CatalogItem[] = FIRE_EXTINGUISHER_TYPES.map((item) => ({
  code: item.code,
  name: item.name,
  classification: "FIRE_EXTINGUISHER",
  isPlaceholder: false,
  enabled: true,
  displayOrder: item.displayOrder,
}));

export const DEFAULT_WORK_PLATFORMS: CatalogItem[] = WORK_PLATFORMS.map((item) => ({
  code: item.code,
  name: item.name,
  classification: "WORK_PLATFORM",
  isPlaceholder: false,
  enabled: true,
  displayOrder: item.displayOrder,
}));

let cachedPack: PublishedFormPack = DEFAULT_FORM_PACK;
let cachedPpe: CatalogItem[] = [...DEFAULT_PLANT_STANDARD_PPE, ...DEFAULT_ADDITIONAL_PPE];
let cachedMaterials: CatalogItem[] = DEFAULT_MATERIALS;
let cachedDepartments: CatalogItem[] = DEFAULT_DEPARTMENTS;
let cachedExtinguishers: CatalogItem[] = DEFAULT_FIRE_EXTINGUISHERS;
let cachedHazards: CatalogItem[] = [];
let cachedControls: CatalogItem[] = [];
let cachedActivities: CatalogItem[] = [];
let cachedPlatforms: CatalogItem[] = DEFAULT_WORK_PLATFORMS;
let configurationReady = false;
let publishedVersion = 0;
let publishedAt: string | null = null;

export function getFormPack(): PublishedFormPack {
  return cachedPack;
}

export function getPpeCatalog(): CatalogItem[] {
  return cachedPpe;
}

export function getMaterialsCatalog(): CatalogItem[] {
  return cachedMaterials;
}

export function isPublishedConfiguration(): boolean {
  return configurationReady;
}

export function publishedConfigurationLabel(): string {
  if (!configurationReady) return "Not published";
  return `Version ${publishedVersion}${publishedAt ? ` · ${publishedAt}` : ""}`;
}

function selectable(items: CatalogItem[]): CatalogItem[] {
  if (!configurationReady) return [];
  return items
    .filter((item) => item.enabled && !item.isPlaceholder)
    .sort((left, right) => left.displayOrder - right.displayOrder || left.name.localeCompare(right.name));
}

export function selectableHazards(): CatalogItem[] {
  return selectable(cachedHazards);
}

export function selectableControls(): CatalogItem[] {
  return selectable(cachedControls);
}

export function selectableWorkActivities(): CatalogItem[] {
  return selectable(cachedActivities);
}

export function selectablePpe(): CatalogItem[] {
  return selectable(cachedPpe);
}

export function selectableFireExtinguishers(): CatalogItem[] {
  return selectable(cachedExtinguishers);
}

export function selectableWorkPlatforms(): CatalogItem[] {
  return selectable(cachedPlatforms);
}

/** An unapproved, disabled, or placeholder choice does not satisfy production readiness. */
export function approvedCatalogSelection(item: CatalogItem | undefined): boolean {
  return configurationReady && !!item && item.enabled && !item.isPlaceholder;
}

export function getDepartmentsCatalog(): CatalogItem[] {
  if (configurationReady) return selectable(cachedDepartments);
  const rows = cachedDepartments.filter((item) => item.enabled && CONFIRMED_DEPARTMENT_CODES.has(item.code));
  return rows.length > 0 ? rows : DEFAULT_DEPARTMENTS;
}

export function departmentDisplayName(code: string | undefined): string | null {
  if (!code) return null;
  const match = getDepartmentsCatalog().find((item) => item.code === code);
  return match?.name ?? null;
}

export function lcyCompanyLabel(departmentCode: string | undefined): string {
  const name = departmentDisplayName(departmentCode);
  return name ? `LCY - ${name}` : "";
}

export function activeCompanyDisplay(draft: {
  companyType: "LCY" | "Contractor";
  company: string;
  fields: Record<string, string>;
}): string {
  if (draft.companyType === "LCY") {
    return lcyCompanyLabel(draft.fields.departmentCode);
  }
  const manual = (draft.fields.contractorCompany ?? "").trim();
  if (manual) return manual;
  const company = draft.company.trim();
  if (company && !company.startsWith("LCY")) return company;
  return "";
}

export function getFireExtinguisherCatalog(): CatalogItem[] {
  return cachedExtinguishers;
}

export function getHazardCatalog(): CatalogItem[] {
  return cachedHazards;
}

export function getWorkPlatformCatalog(): CatalogItem[] {
  return cachedPlatforms;
}

export function applyPublishedFormCache(payload: {
  configurationVersion: number;
  configurationReady?: boolean;
  publishedAt?: string | null;
  fields: PublishedFieldDefinition[];
  rules: PublishedRule[];
  catalogs?: {
    materials?: CatalogItem[];
    departments?: CatalogItem[];
    fireExtinguishers?: CatalogItem[];
    workPlatforms?: CatalogItem[];
    hazards?: CatalogItem[];
    controls?: CatalogItem[];
    workActivities?: CatalogItem[];
    ppe?: CatalogItem[];
  };
}) {
  const ready = payload.configurationReady === true && (payload.configurationVersion ?? 0) > 0;
  if (!ready) return;
  configurationReady = true;
  publishedVersion = payload.configurationVersion;
  publishedAt = payload.publishedAt ?? null;
  const fields = payload.fields ?? [];
  const rules = payload.rules ?? [];
  cachedPack = fields.length > 0 || rules.length > 0
    ? { configurationVersion: payload.configurationVersion, fields, rules }
    : { ...cachedPack, configurationVersion: payload.configurationVersion };
  const catalogs = payload.catalogs ?? {};
  cachedPpe = catalogs.ppe ?? [];
  cachedMaterials = catalogs.materials ?? [];
  cachedDepartments = catalogs.departments ?? [];
  cachedExtinguishers = catalogs.fireExtinguishers ?? [];
  cachedPlatforms = catalogs.workPlatforms ?? [];
  cachedHazards = catalogs.hazards ?? [];
  cachedControls = catalogs.controls ?? [];
  cachedActivities = catalogs.workActivities ?? [];
  rememberCatalogLabels([
    ...cachedPpe,
    ...cachedDepartments,
    ...cachedExtinguishers,
    ...cachedPlatforms,
    ...cachedHazards,
    ...cachedControls,
    ...cachedActivities,
  ]);
}

export function resetCatalogAuthorityForTests(): void {
  configurationReady = false;
  publishedVersion = 0;
  publishedAt = null;
  cachedPack = DEFAULT_FORM_PACK;
  cachedPpe = [...DEFAULT_PLANT_STANDARD_PPE, ...DEFAULT_ADDITIONAL_PPE];
  cachedMaterials = DEFAULT_MATERIALS;
  cachedDepartments = DEFAULT_DEPARTMENTS;
  cachedExtinguishers = DEFAULT_FIRE_EXTINGUISHERS;
  cachedHazards = [];
  cachedControls = [];
  cachedActivities = [];
  cachedPlatforms = DEFAULT_WORK_PLATFORMS;
}

function answerMatches(answers: Record<string, string>, expected: string): boolean {
  const parts = expected.split("=");
  if (parts.length !== 2) return false;
  const raw = answers[parts[0]]?.trim() ?? "";
  if (!raw) return false;
  const wanted = parts[1].trim();
  if (raw.toLowerCase() === wanted.toLowerCase()) return true;
  return raw.split(",").map((item) => item.trim()).some((item) => item.toLowerCase() === wanted.toLowerCase());
}

function conditionMet(
  ruleRow: PublishedRule,
  input: { hazards: string[]; controls: string[]; activities: string[]; answers: Record<string, string>; classifications: string[]; modules: string[]; selectedPpe: string[] },
): boolean {
  if (!ruleRow.enabled) return false;
  const code = ruleRow.conditionCode.trim().toUpperCase();
  const expected = ruleRow.conditionValue.trim();
  switch (code) {
    case "HAZARD":
      return input.hazards.some(
        (item) =>
          item.toLowerCase() === expected.toLowerCase() ||
          (isWorkingAtHeightsHazard(expected) && isWorkingAtHeightsHazard(item)),
      );
    case "CONTROL":
      return input.controls.some((item) => item.toLowerCase() === expected.toLowerCase());
    case "ACTIVITY":
      return input.activities.some((item) => item.toLowerCase() === expected.toLowerCase());
    case "CLASSIFICATION":
      return input.classifications.some((item) => item.toLowerCase() === expected.toLowerCase());
    case "MODULE":
      return input.modules.some((item) => item.toLowerCase() === expected.toLowerCase());
    case "ANSWER":
      return answerMatches(input.answers, expected);
    case "PPE_SELECTED":
      return input.selectedPpe.some((item) => item.toLowerCase() === expected.toLowerCase());
    case "ALWAYS":
      return true;
    default:
      return false;
  }
}

function isAnswerDependentOnly(fieldDef: PublishedFieldDefinition, pack: PublishedFormPack): boolean {
  const gated = pack.rules.some(
    (row) =>
      row.enabled &&
      ["ANSWER", "PPE_SELECTED", "CONTROL", "CLASSIFICATION", "HAZARD"].includes(row.conditionCode.toUpperCase()) &&
      row.actionTarget.toLowerCase() === fieldDef.code.toLowerCase() &&
      ["SHOW_FIELD", "REQUIRE_FIELD"].includes(row.action.toUpperCase()),
  );
  if (!gated) return false;
  const alwaysShow = pack.rules.some(
    (row) =>
      row.enabled &&
      !["ANSWER", "PPE_SELECTED", "CONTROL", "CLASSIFICATION", "HAZARD"].includes(row.conditionCode.toUpperCase()) &&
      row.actionTarget.toLowerCase() === fieldDef.code.toLowerCase() &&
      ["SHOW_FIELD", "REQUIRE_FIELD"].includes(row.action.toUpperCase()),
  );
  return !alwaysShow;
}

function isPlaceholderPpe(code: string, catalog: CatalogItem[]): boolean {
  const match = catalog.find((item) => item.code.toLowerCase() === code.toLowerCase());
  return match?.isPlaceholder === true;
}

function answerSatisfied(answers: Record<string, string>, fieldDef: PublishedFieldDefinition): boolean {
  const raw = answers[fieldDef.code];
  if (fieldDef.fieldType === "YES_NO") return parseYesNo(raw) !== null;
  return Boolean(raw?.trim());
}

function usesPlaceholderChoice(answers: Record<string, string>, fieldDef: PublishedFieldDefinition): boolean {
  const raw = answers[fieldDef.code]?.trim() ?? "";
  if (!raw) return false;
  return raw.split(",").map((item) => item.trim()).some((code) =>
    fieldDef.choices.some((choice) => choice.code.toLowerCase() === code.toLowerCase() && choice.isPlaceholder),
  );
}

export function selectedPpeFromDraft(draft: PermitDraft): string[] {
  const fromField = `${draft.fields.ppe ?? ""} ${draft.fields.electricalPpe ?? ""}`
    .split(",")
    .map((item) => item.trim())
    .filter(Boolean);
  const catalogSelected = (draft.fields.selectedPpe ?? "")
    .split(",")
    .map((item) => item.trim())
    .filter(Boolean);
  const plant = (draft.fields.plantStandardPpe ?? "")
    .split(",")
    .map((item) => item.trim())
    .filter(Boolean);
  return [...new Set([...plant, ...catalogSelected, ...fromField])];
}

export function evaluateRequirements(draft: PermitDraft, pack: PublishedFormPack = getFormPack()): RequirementEvaluation {
  const set = classificationsFromActivities(draft.activities ?? []);
  const classifications = set.applicable.map((item) => item.code);
  const modules = new Set(unionModulesForDraft(draft));
  const answers = { ...draft.fields };
  const selectedPpe = selectedPpeFromDraft(draft);
  const input = {
    hazards: draft.hazards,
    controls: draft.controls,
    activities: draft.activities ?? [],
    answers,
    classifications,
    modules: [...modules],
    selectedPpe,
  };

  const visible = new Set<string>();
  const requiredFields = new Set<string>();
  const requiredControls = new Set<string>();
  const mandatoryPpe = new Set<string>();

  const applyRules = () => {
    for (const row of pack.rules) {
      if (!conditionMet(row, { ...input, modules: [...modules] })) continue;
      const action = row.action.toUpperCase();
      const target = row.actionTarget.trim();
      if (action === "REQUIRE_MODULE") modules.add(target);
      if (action === "SHOW_FIELD") visible.add(target);
      if (action === "REQUIRE_FIELD") {
        visible.add(target);
        requiredFields.add(target);
      }
      if (action === "REQUIRE_CONTROL") requiredControls.add(target);
      if (action === "REQUIRE_PPE") mandatoryPpe.add(target);
    }
  };

  applyRules();

  for (const fieldDef of pack.fields.filter((item) => item.enabled)) {
    const typeOk =
      !fieldDef.permitType ||
      fieldDef.permitType === "ANY" ||
      fieldDef.permitType === "GENERAL_WORK" ||
      classifications.some((code) => code === fieldDef.permitType);
    const moduleOk = !fieldDef.moduleKind || modules.has(fieldDef.moduleKind);
    if (!typeOk || !moduleOk) continue;
    if (isAnswerDependentOnly(fieldDef, pack)) continue;
    visible.add(fieldDef.code);
  }

  applyRules();

  for (const fieldDef of pack.fields) {
    if (fieldDef.enabled && fieldDef.required && visible.has(fieldDef.code)) requiredFields.add(fieldDef.code);
  }
  for (const code of [...requiredFields]) {
    if (!visible.has(code)) requiredFields.delete(code);
  }
  // Ignore rules that target fields removed from the active pack (legacy published rules).
  for (const code of [...requiredFields]) {
    if (!pack.fields.some((item) => item.enabled && item.code.toLowerCase() === code.toLowerCase())) {
      requiredFields.delete(code);
    }
  }
  for (const code of [...visible]) {
    if (!pack.fields.some((item) => item.enabled && item.code.toLowerCase() === code.toLowerCase())) {
      visible.delete(code);
    }
  }

  const ppeCatalog = getPpeCatalog();
  const blockers: string[] = [];
  if (draft.hazards.length < 1) blockers.push("Hazards");
  if (draft.controls.length < 1) blockers.push("Controls");
  for (const control of requiredControls) {
    if (!draft.controls.some((item) => item.toLowerCase() === control.toLowerCase())) blockers.push(`Control:${control}`);
  }
  for (const ppe of [...mandatoryPpe].filter((code) => !isPlaceholderPpe(code, ppeCatalog))) {
    if (!selectedPpe.some((item) => item.toLowerCase() === ppe.toLowerCase())) blockers.push(`PPE:${ppe}`);
  }
  const plantStandardCodes = ppeCatalog
    .filter((item) => item.classification === "PLANT_STANDARD" && item.enabled && !item.isPlaceholder)
    .map((item) => item.code);
  const plantStandardApplied =
    plantStandardCodes.length > 0 &&
    plantStandardCodes.every((code) => selectedPpe.some((item) => item.toLowerCase() === code.toLowerCase()));
  const approvedCount = selectedPpe.filter((code) => !isPlaceholderPpe(code, ppeCatalog)).length;
  if (!plantStandardApplied && approvedCount < 1) blockers.push("PPE");

  for (const fieldCode of requiredFields) {
    const fieldDef = pack.fields.find((item) => item.code.toLowerCase() === fieldCode.toLowerCase());
    if (!fieldDef || !visible.has(fieldCode)) continue;
    if (fieldDef.isPlaceholder || usesPlaceholderChoice(answers, fieldDef) || !answerSatisfied(answers, fieldDef)) {
      blockers.push(`Field:${fieldCode}`);
    }
  }

  return {
    visibleFields: [...visible].sort(),
    requiredFields: [...requiredFields].sort(),
    requiredModules: [...modules].sort(),
    mandatoryPpe: [...mandatoryPpe].filter((code) => !isPlaceholderPpe(code, ppeCatalog)).sort(),
    readinessBlockers: blockers,
    displayTitle: set.applicable.length ? `${compatibilityPermitType(set)}` : "GENERAL_WORK",
  };
}

export function visibleFieldDefinitions(draft: PermitDraft, pack: PublishedFormPack = getFormPack()): PublishedFieldDefinition[] {
  const evaluation = evaluateRequirements(draft, pack);
  const visible = new Set(evaluation.visibleFields.map((item) => item.toLowerCase()));
  return pack.fields
    .filter((item) => item.enabled && visible.has(item.code.toLowerCase()))
    .sort((a, b) => a.displayOrder - b.displayOrder || a.code.localeCompare(b.code));
}

export function multiSelectValues(raw: string | undefined): string[] {
  if (!raw?.trim()) return [];
  return raw.split(",").map((item) => item.trim()).filter(Boolean);
}

export function toggleMultiSelect(raw: string | undefined, code: string): string {
  const current = multiSelectValues(raw);
  const next = current.includes(code) ? current.filter((item) => item !== code) : [...current, code];
  return next.join(",");
}

/** Retain hidden answers when a section deactivates; restore on reactivation. */
export function retainHiddenAnswers(
  draft: PermitDraft,
  previousVisible: string[],
  nextVisible: string[],
): { fields: Record<string, string>; retainedModuleState: Record<string, Record<string, string>> } {
  const fields = { ...draft.fields };
  const retained = { ...(draft.retainedModuleState ?? {}) };
  const bagKey = "conditional";
  const bag = { ...(retained[bagKey] ?? {}) };
  const next = new Set(nextVisible.map((item) => item.toLowerCase()));
  for (const key of previousVisible) {
    if (next.has(key.toLowerCase())) continue;
    const value = fields[key];
    if (typeof value === "string" && value.length > 0) {
      bag[key] = value;
      delete fields[key];
    }
  }
  for (const key of nextVisible) {
    if (key in fields) continue;
    if (bag[key] != null) {
      fields[key] = bag[key];
      delete bag[key];
    }
  }
  if (Object.keys(bag).length > 0) retained[bagKey] = bag;
  else delete retained[bagKey];
  return { fields, retainedModuleState: retained };
}
