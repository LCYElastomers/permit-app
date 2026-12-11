import type { PermitDraft } from "../types";
import { classificationsFromActivities, unionModulesForDraft } from "./workActivities";
import { compatibilityPermitType } from "./permitClassification";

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

const WAH_CHOICES: PublishedFieldChoice[] = [
  { code: "OPTION_A", label: "Option A (DEVELOPMENT PLACEHOLDER)", displayOrder: 10, enabled: true, isPlaceholder: true },
  { code: "OPTION_B", label: "Option B (DEVELOPMENT PLACEHOLDER)", displayOrder: 20, enabled: true, isPlaceholder: true },
  { code: "OPTION_C", label: "Option C (DEVELOPMENT PLACEHOLDER)", displayOrder: 30, enabled: true, isPlaceholder: true },
  { code: "OPTION_D", label: "Option D (DEVELOPMENT PLACEHOLDER)", displayOrder: 40, enabled: true, isPlaceholder: true },
  { code: "OTHER", label: "Other", displayOrder: 90, enabled: true, isPlaceholder: false },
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
  configurationVersion: 1,
  fields: [
    field("EQUIPMENT_IN_SERVICE", "Is equipment in service?", "YES_NO", null, "GENERAL_WORK", false, 10),
    field("WAH_PLATFORM", "Work platform", "SINGLE_SELECT", "WORKING_AT_HEIGHT", "ANY", true, 100, false, WAH_CHOICES),
    field("WAH_PLATFORM_OTHER", "Specify work platform", "TEXT", "WORKING_AT_HEIGHT", "ANY", true, 105),
    field("WAH_FALL_PROTECTION", "Fall protection method", "TEXT", "WORKING_AT_HEIGHT", "ANY", true, 110),
    field("WAH_ADDITIONAL_PPE", "Additional PPE for working at heights", "MULTI_SELECT", "WORKING_AT_HEIGHT", "ANY", false, 120),
    field("WAH_CONTROLS", "Applicable controls for working at heights", "MULTI_SELECT", "WORKING_AT_HEIGHT", "ANY", false, 130),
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
    field("FIRE_EXTINGUISHER_TYPE", "Fire extinguisher type", "CATALOG_PICKER", "HOT_WORK", "HOT_WORK", false, 250, true),
    field("MATERIALS", "Materials", "MULTI_SELECT", null, "GENERAL_WORK", false, 50),
    field("MATERIAL_OTHER", "Specify material", "TEXT", null, "GENERAL_WORK", true, 51),
    field("OB_VESSEL_VENTED", "Has the vessel been vented or drained?", "YES_NO", "OPENING_BLINDING", "OPENING_BLINDING", false, 400),
    field("OB_VESSEL_BLINDED", "Has the vessel been blinded?", "YES_NO", "OPENING_BLINDING", "OPENING_BLINDING", false, 410),
    field("OB_BLIND_LIST_VERIFIED", "Has the blind list been verified?", "YES_NO", "OPENING_BLINDING", "OPENING_BLINDING", false, 420),
    field("OB_VESSEL_CLEANED", "Has the vessel been cleaned or steamed?", "YES_NO", "OPENING_BLINDING", "OPENING_BLINDING", false, 430),
    field("OB_CLEANING_MATERIAL", "Cleaning material used", "TEXT", "OPENING_BLINDING", "OPENING_BLINDING", true, 440),
  ],
  rules: [
    rule("HAZARD", "fall", "REQUIRE_MODULE", "WORKING_AT_HEIGHT"),
    rule("HAZARD", "fall", "SHOW_FIELD", "WAH_PLATFORM"),
    rule("HAZARD", "fall", "REQUIRE_FIELD", "WAH_PLATFORM"),
    rule("HAZARD", "fall", "SHOW_FIELD", "WAH_FALL_PROTECTION"),
    rule("HAZARD", "fall", "REQUIRE_FIELD", "WAH_FALL_PROTECTION"),
    rule("HAZARD", "fall", "SHOW_FIELD", "WAH_ADDITIONAL_PPE"),
    rule("HAZARD", "fall", "SHOW_FIELD", "WAH_CONTROLS"),
    rule("ANSWER", "WAH_PLATFORM=OTHER", "SHOW_FIELD", "WAH_PLATFORM_OTHER"),
    rule("ANSWER", "WAH_PLATFORM=OTHER", "REQUIRE_FIELD", "WAH_PLATFORM_OTHER"),
    rule("ANSWER", "VESSEL_CLEANED=true", "SHOW_FIELD", "CLEANING_MATERIAL"),
    rule("ANSWER", "VESSEL_CLEANED=true", "REQUIRE_FIELD", "CLEANING_MATERIAL"),
    rule("ANSWER", "CS_VESSEL_CLEANED=true", "SHOW_FIELD", "CS_CLEANING_MATERIAL"),
    rule("ANSWER", "CS_VESSEL_CLEANED=true", "REQUIRE_FIELD", "CS_CLEANING_MATERIAL"),
    rule("ANSWER", "OB_VESSEL_CLEANED=true", "SHOW_FIELD", "OB_CLEANING_MATERIAL"),
    rule("ANSWER", "OB_VESSEL_CLEANED=true", "REQUIRE_FIELD", "OB_CLEANING_MATERIAL"),
    rule("ANSWER", "MATERIALS=OTHER", "SHOW_FIELD", "MATERIAL_OTHER"),
    rule("ANSWER", "MATERIALS=OTHER", "REQUIRE_FIELD", "MATERIAL_OTHER"),
    rule("CLASSIFICATION", "HOT_WORK", "SHOW_FIELD", "FIRE_EXTINGUISHER_TYPE"),
  ],
};

export const DEFAULT_ADDITIONAL_PPE: CatalogItem[] = [
  { code: "RESPIRATORY", name: "Respiratory Protection", classification: "ADDITIONAL", isPlaceholder: true, enabled: true, displayOrder: 10 },
  { code: "GOGGLES", name: "Goggles", classification: "ADDITIONAL", isPlaceholder: true, enabled: true, displayOrder: 20 },
  { code: "FACE_SHIELD", name: "Face Shield", classification: "ADDITIONAL", isPlaceholder: true, enabled: true, displayOrder: 30 },
  { code: "CHEMICAL_SUIT", name: "Chemical Suit", classification: "ADDITIONAL", isPlaceholder: true, enabled: true, displayOrder: 40 },
  { code: "CHEMICAL_GLOVES", name: "Chemical Gloves", classification: "ADDITIONAL", isPlaceholder: true, enabled: true, displayOrder: 50 },
  { code: "CHEMICAL_BOOTS", name: "Chemical Boots", classification: "ADDITIONAL", isPlaceholder: true, enabled: true, displayOrder: 60 },
  { code: "WELDING_HOOD", name: "Welding Hood", classification: "ADDITIONAL", isPlaceholder: true, enabled: true, displayOrder: 70 },
  { code: "WELDING_GLOVES", name: "Welding Gloves", classification: "ADDITIONAL", isPlaceholder: true, enabled: true, displayOrder: 80 },
  { code: "FALL_PROTECTION", name: "Fall Protection", classification: "ADDITIONAL", isPlaceholder: true, enabled: true, displayOrder: 90 },
  { code: "ARC_RATED", name: "Arc-Rated PPE", classification: "ADDITIONAL", isPlaceholder: true, enabled: true, displayOrder: 100 },
];

/** Empty until Safety approves the LCY baseline. */
export const DEFAULT_PLANT_STANDARD_PPE: CatalogItem[] = [];

export const DEFAULT_MATERIALS: CatalogItem[] = [
  { code: "MAT_PLACEHOLDER_A", name: "Material Option A (DEVELOPMENT PLACEHOLDER)", classification: "MATERIAL", isPlaceholder: true, enabled: true, displayOrder: 10 },
  { code: "MAT_PLACEHOLDER_B", name: "Material Option B (DEVELOPMENT PLACEHOLDER)", classification: "MATERIAL", isPlaceholder: true, enabled: true, displayOrder: 20 },
  { code: "OTHER", name: "Other", classification: "MATERIAL", isPlaceholder: false, enabled: true, displayOrder: 900 },
];

export const DEFAULT_DEPARTMENTS: CatalogItem[] = [
  { code: "OPS", name: "Operations", classification: "DEPARTMENT", isPlaceholder: true, enabled: true, displayOrder: 10 },
  { code: "MAINT", name: "Maintenance", classification: "DEPARTMENT", isPlaceholder: true, enabled: true, displayOrder: 20 },
  { code: "ENG", name: "Engineering", classification: "DEPARTMENT", isPlaceholder: true, enabled: true, displayOrder: 30 },
  { code: "OTHER", name: "Other", classification: "DEPARTMENT", isPlaceholder: false, enabled: true, displayOrder: 900 },
];

export const DEFAULT_FIRE_EXTINGUISHERS: CatalogItem[] = [
  { code: "ABC", name: "ABC Dry Chemical (DEVELOPMENT PLACEHOLDER)", classification: "FIRE_EXTINGUISHER", isPlaceholder: true, enabled: true, displayOrder: 10 },
  { code: "CO2", name: "CO2 (DEVELOPMENT PLACEHOLDER)", classification: "FIRE_EXTINGUISHER", isPlaceholder: true, enabled: true, displayOrder: 20 },
  { code: "OTHER", name: "Other", classification: "FIRE_EXTINGUISHER", isPlaceholder: false, enabled: true, displayOrder: 900 },
];

let cachedPack: PublishedFormPack = DEFAULT_FORM_PACK;
let cachedPpe: CatalogItem[] = [...DEFAULT_PLANT_STANDARD_PPE, ...DEFAULT_ADDITIONAL_PPE];
let cachedMaterials: CatalogItem[] = DEFAULT_MATERIALS;
let cachedDepartments: CatalogItem[] = DEFAULT_DEPARTMENTS;
let cachedExtinguishers: CatalogItem[] = DEFAULT_FIRE_EXTINGUISHERS;

export function getFormPack(): PublishedFormPack {
  return cachedPack;
}

export function getPpeCatalog(): CatalogItem[] {
  return cachedPpe;
}

export function getMaterialsCatalog(): CatalogItem[] {
  return cachedMaterials;
}

export function getDepartmentsCatalog(): CatalogItem[] {
  return cachedDepartments;
}

export function getFireExtinguisherCatalog(): CatalogItem[] {
  return cachedExtinguishers;
}

export function applyPublishedFormCache(payload: {
  configurationVersion: number;
  fields: PublishedFieldDefinition[];
  rules: PublishedRule[];
  catalogs?: {
    materials?: CatalogItem[];
    departments?: CatalogItem[];
    fireExtinguishers?: CatalogItem[];
    ppe?: CatalogItem[];
  };
}) {
  if (payload.fields?.length) {
    cachedPack = {
      configurationVersion: payload.configurationVersion,
      fields: payload.fields,
      rules: payload.rules ?? [],
    };
  }
  if (payload.catalogs?.ppe?.length) cachedPpe = payload.catalogs.ppe;
  if (payload.catalogs?.materials?.length) cachedMaterials = payload.catalogs.materials;
  if (payload.catalogs?.departments?.length) cachedDepartments = payload.catalogs.departments;
  if (payload.catalogs?.fireExtinguishers?.length) cachedExtinguishers = payload.catalogs.fireExtinguishers;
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
      return input.hazards.some((item) => item.toLowerCase() === expected.toLowerCase());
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
  const answerShow = pack.rules.some(
    (row) =>
      row.enabled &&
      row.conditionCode.toUpperCase() === "ANSWER" &&
      row.actionTarget.toLowerCase() === fieldDef.code.toLowerCase() &&
      ["SHOW_FIELD", "REQUIRE_FIELD"].includes(row.action.toUpperCase()),
  );
  if (!answerShow) return false;
  const otherShow = pack.rules.some(
    (row) =>
      row.enabled &&
      row.conditionCode.toUpperCase() !== "ANSWER" &&
      row.actionTarget.toLowerCase() === fieldDef.code.toLowerCase() &&
      ["SHOW_FIELD", "REQUIRE_FIELD"].includes(row.action.toUpperCase()),
  );
  return !otherShow;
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
  const approvedCount = selectedPpe.filter((code) => !isPlaceholderPpe(code, ppeCatalog)).length;
  if (approvedCount < 1) blockers.push("PPE");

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
