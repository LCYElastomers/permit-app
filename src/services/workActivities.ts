import {
  compatibilityPermitType,
  displayPermitTitle,
  resolveClassifications,
  type ClassificationCode,
  type ClassificationSetView,
} from "./permitClassification";
import { permitType } from "../permitTypes";
import type { PermitDraft, PermitKind } from "../types";
import { requiredModules } from "./lifecyclePrompt";
import { isWorkingAtHeightsHazard } from "./plantSafetyCatalogs";

/** Stable activity codes — never use display labels as identifiers. */
export const WORK_ACTIVITY_CODES = [
  "ENTRY",
  "HOT_WORK",
  "CONTROL_OF_HAZARDOUS_ENERGY",
  "LINE_BREAK",
  "CONFINED_SPACE",
  "EXCAVATION",
  "LIVE_ELECTRICAL",
  "OPENING_BLINDING",
] as const;

export type WorkActivityCode = (typeof WORK_ACTIVITY_CODES)[number];

export interface WorkActivityOption {
  code: WorkActivityCode;
  label: string;
  /** Direct specialty classification when unambiguous. */
  classification: ClassificationCode | null;
  /** Extra modules without becoming a title classification. */
  modules: string[];
  /** Needs stakeholder policy before silent mapping. */
  unresolved: boolean;
}

export const WORK_ACTIVITIES: WorkActivityOption[] = [
  { code: "ENTRY", label: "Entry", classification: null, modules: [], unresolved: true },
  { code: "HOT_WORK", label: "Hot Work", classification: "HOT_WORK", modules: [], unresolved: false },
  {
    code: "CONTROL_OF_HAZARDOUS_ENERGY",
    label: "Control of Hazardous Energy",
    classification: null,
    modules: ["LOTO_ISOLATION"],
    unresolved: false,
  },
  { code: "LINE_BREAK", label: "Line Break", classification: null, modules: [], unresolved: true },
  { code: "CONFINED_SPACE", label: "Confined Space", classification: "CONFINED_SPACE", modules: [], unresolved: false },
  { code: "EXCAVATION", label: "Excavation", classification: "EXCAVATION", modules: [], unresolved: false },
  { code: "LIVE_ELECTRICAL", label: "Live Electrical Work", classification: "LIVE_ELECTRICAL", modules: [], unresolved: false },
  { code: "OPENING_BLINDING", label: "Opening & Blinding", classification: "OPENING_BLINDING", modules: [], unresolved: false },
];

const KIND_FROM_CODE: Record<ClassificationCode, PermitKind> = {
  GENERAL_WORK: "general",
  HOT_WORK: "hot-work",
  CONFINED_SPACE: "confined-space",
  OPENING_BLINDING: "opening-blinding",
  EXCAVATION: "excavation",
  LIVE_ELECTRICAL: "live-electrical",
};

export function presentWorkActivities(
  catalog: { code: string; name: string; enabled: boolean; isPlaceholder: boolean; displayOrder: number }[],
): WorkActivityOption[] {
  return catalog
    .filter((item) => item.enabled && !item.isPlaceholder)
    .sort((left, right) => left.displayOrder - right.displayOrder || left.name.localeCompare(right.name))
    .map((item) => {
      const known = WORK_ACTIVITIES.find((activity) => activity.code === item.code);
      if (known) return { ...known, label: item.name };
      return {
        code: item.code as WorkActivityCode,
        label: item.name,
        classification: null,
        modules: [],
        unresolved: false,
      };
    });
}

export function isWorkActivityCode(value: string): value is WorkActivityCode {
  return (WORK_ACTIVITY_CODES as readonly string[]).includes(value);
}

export function normalizeActivities(values: string[] | undefined | null): WorkActivityCode[] {
  if (!values?.length) return [];
  const seen = new Set<WorkActivityCode>();
  for (const value of values) {
    if (isWorkActivityCode(value)) seen.add(value);
  }
  return WORK_ACTIVITY_CODES.filter((code) => seen.has(code));
}

export function classificationsFromActivities(activities: string[]): ClassificationSetView {
  const codes: ClassificationCode[] = [];
  for (const activity of normalizeActivities(activities)) {
    const option = WORK_ACTIVITIES.find((item) => item.code === activity);
    if (option?.classification) codes.push(option.classification);
  }
  return resolveClassifications(codes.length > 0 ? codes : ["GENERAL_WORK"]);
}

export function unresolvedActivities(activities: string[]): WorkActivityOption[] {
  return normalizeActivities(activities)
    .map((code) => WORK_ACTIVITIES.find((item) => item.code === code)!)
    .filter((item) => item.unresolved);
}

export function activityExtraModules(activities: string[]): string[] {
  const modules = new Set<string>();
  for (const activity of normalizeActivities(activities)) {
    const option = WORK_ACTIVITIES.find((item) => item.code === activity);
    for (const module of option?.modules ?? []) modules.add(module);
  }
  return [...modules];
}

export function kindFromClassification(code: ClassificationCode): PermitKind {
  return KIND_FROM_CODE[code] ?? "general";
}

export function unionModulesForDraft(draft: Pick<PermitDraft, "activities" | "hazards">): string[] {
  const set = classificationsFromActivities(draft.activities ?? []);
  const modules = new Set<string>();
  for (const row of set.applicable) {
    for (const module of requiredModules(row.code)) modules.add(module);
  }
  for (const module of activityExtraModules(draft.activities ?? [])) modules.add(module);
  if (draft.hazards.some(isWorkingAtHeightsHazard)) modules.add("WORKING_AT_HEIGHT");
  return [...modules].sort((a, b) => a.localeCompare(b));
}

export function applicableKindsForDraft(draft: Pick<PermitDraft, "activities">): PermitKind[] {
  const set = classificationsFromActivities(draft.activities ?? []);
  const kinds = set.applicable.map((item) => kindFromClassification(item.code));
  return kinds.length > 0 ? kinds : ["general"];
}

export function draftDisplayTitle(draft: Pick<PermitDraft, "activities">): string {
  return displayPermitTitle(classificationsFromActivities(draft.activities ?? []));
}

export function draftPrimaryKind(draft: Pick<PermitDraft, "activities">): PermitKind {
  const set = classificationsFromActivities(draft.activities ?? []);
  return kindFromClassification(compatibilityPermitType(set));
}

export function fieldKeysForKind(kind: PermitKind): string[] {
  return permitType(kind).fields.map((field) => field.key);
}

/**
 * Applicable specialty detail fields for the Details step.
 * Unions fields across active classifications; hides unrelated specialty sections.
 * Working-at-height applicability comes from the Hazards step (`fall`), not a duplicate question.
 */
export function applicableDetailFields(draft: PermitDraft) {
  const kinds = applicableKindsForDraft(draft);
  const seen = new Set<string>();
  const fields: { key: string; label: string; wide?: boolean; kind: PermitKind }[] = [];
  const ordered = kinds.includes("general")
    ? ["general" as PermitKind, ...kinds.filter((kind) => kind !== "general")]
    : kinds;
  for (const kind of ordered) {
    for (const field of permitType(kind).fields) {
      if (field.key === "heightControls" && !draft.hazards.some(isWorkingAtHeightsHazard)) continue;
      if (seen.has(field.key)) continue;
      seen.add(field.key);
      fields.push({ ...field, kind });
    }
  }
  // WaH details come from the published conditional pack, not the legacy heightControls free-text.
  return fields;
}

export function applyActivityChange(
  draft: PermitDraft,
  nextActivities: string[],
): Partial<PermitDraft> {
  const activities = normalizeActivities(nextActivities);
  const previousSet = classificationsFromActivities(draft.activities ?? []);
  const nextSet = classificationsFromActivities(activities);
  const previousKinds = new Set(previousSet.applicable.map((item) => kindFromClassification(item.code)));
  const nextKinds = new Set(nextSet.applicable.map((item) => kindFromClassification(item.code)));

  const retained = { ...(draft.retainedModuleState ?? {}) };
  const fields = { ...draft.fields };

  for (const kind of previousKinds) {
    if (nextKinds.has(kind) || kind === "general") continue;
    const bag: Record<string, string> = {};
    for (const key of fieldKeysForKind(kind)) {
      if (typeof fields[key] === "string" && fields[key].length > 0) {
        bag[key] = fields[key];
        delete fields[key];
      }
    }
    if (Object.keys(bag).length > 0) retained[kind] = bag;
  }

  for (const kind of nextKinds) {
    if (kind === "general") continue;
    const bag = retained[kind];
    if (!bag || typeof bag !== "object") continue;
    for (const [key, value] of Object.entries(bag)) {
      if (typeof value === "string" && !(key in fields)) fields[key] = value;
    }
    delete retained[kind];
  }

  return {
    activities,
    kind: kindFromClassification(compatibilityPermitType(nextSet)),
    fields,
    retainedModuleState: retained,
  };
}
