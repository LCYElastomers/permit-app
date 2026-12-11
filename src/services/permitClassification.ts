/**
 * Shared client mirror of PermitControl.Domain.PermitClassificationModel.
 * Classification Engine, Conditional Form Engine, and Readiness must use the
 * same codes/order/title rules as the server. Do not invent a client-only order.
 */

export const CLASSIFICATION_CODES = [
  "GENERAL_WORK",
  "HOT_WORK",
  "CONFINED_SPACE",
  "OPENING_BLINDING",
  "EXCAVATION",
  "LIVE_ELECTRICAL",
] as const;

export type ClassificationCode = (typeof CLASSIFICATION_CODES)[number];

export type ClassificationMatchMode = "MATCH_ANY" | "MATCH_ALL";

export const DEFAULT_ARCHIVE_MATCH: ClassificationMatchMode = "MATCH_ANY";

export interface ClassificationDefinitionView {
  code: ClassificationCode;
  name: string;
  titleFragment: string;
  displayOrder: number;
  enabled: boolean;
  isSpecialty: boolean;
}

export interface ClassificationAssignmentView {
  code: ClassificationCode;
  displayOrder: number;
}

export interface ClassificationSetView {
  primary: ClassificationCode;
  applicable: ClassificationAssignmentView[];
}

/** Built-in ranks — Administration may override via classification_definitions. */
export const DEFAULT_CLASSIFICATION_CATALOG: ClassificationDefinitionView[] = [
  { code: "EXCAVATION", name: "Excavation", titleFragment: "EXCAVATION", displayOrder: 10, enabled: true, isSpecialty: true },
  { code: "HOT_WORK", name: "Hot Work", titleFragment: "HOT WORK", displayOrder: 20, enabled: true, isSpecialty: true },
  { code: "CONFINED_SPACE", name: "Confined Space", titleFragment: "CONFINED SPACE", displayOrder: 30, enabled: true, isSpecialty: true },
  { code: "OPENING_BLINDING", name: "Opening / Blinding", titleFragment: "OPENING / BLINDING", displayOrder: 40, enabled: true, isSpecialty: true },
  { code: "LIVE_ELECTRICAL", name: "Live Electrical", titleFragment: "LIVE ELECTRICAL", displayOrder: 50, enabled: true, isSpecialty: true },
  { code: "GENERAL_WORK", name: "General Work", titleFragment: "GENERAL WORK", displayOrder: 100, enabled: true, isSpecialty: false },
];

export function isClassificationCode(value: string): value is ClassificationCode {
  return (CLASSIFICATION_CODES as readonly string[]).includes(value);
}

export function rankFor(
  code: ClassificationCode,
  catalog: ClassificationDefinitionView[] = DEFAULT_CLASSIFICATION_CATALOG,
): number {
  return catalog.find((item) => item.code === code)?.displayOrder
    ?? DEFAULT_CLASSIFICATION_CATALOG.find((item) => item.code === code)?.displayOrder
    ?? 1000;
}

export function titleFragmentFor(
  code: ClassificationCode,
  catalog: ClassificationDefinitionView[] = DEFAULT_CLASSIFICATION_CATALOG,
): string {
  return catalog.find((item) => item.code === code)?.titleFragment
    ?? DEFAULT_CLASSIFICATION_CATALOG.find((item) => item.code === code)?.titleFragment
    ?? code.replaceAll("_", " ");
}

export function resolveClassifications(
  selected: ClassificationCode[],
  catalog: ClassificationDefinitionView[] = DEFAULT_CLASSIFICATION_CATALOG,
): ClassificationSetView {
  const distinct = [...new Set(selected.length > 0 ? selected : ["GENERAL_WORK" as ClassificationCode])];
  const applicable = distinct
    .map((code) => ({ code, displayOrder: rankFor(code, catalog) }))
    .sort((a, b) => a.displayOrder - b.displayOrder || a.code.localeCompare(b.code));
  const specialties = applicable.filter((item) => item.code !== "GENERAL_WORK");
  const primary = specialties[0]?.code ?? "GENERAL_WORK";
  return { primary, applicable };
}

export function displayPermitTitle(
  set: ClassificationSetView,
  catalog: ClassificationDefinitionView[] = DEFAULT_CLASSIFICATION_CATALOG,
): string {
  const specialties = set.applicable.filter((item) => item.code !== "GENERAL_WORK").map((item) => item.code);
  const codes = specialties.length > 0 ? specialties : (["GENERAL_WORK"] as ClassificationCode[]);
  return `${codes.map((code) => titleFragmentFor(code, catalog)).join(" / ")} PERMIT`;
}

export function compatibilityPermitType(set: ClassificationSetView): ClassificationCode {
  return set.primary;
}

export function matchesArchiveFilter(
  held: ClassificationCode[],
  filters: ClassificationCode[],
  mode: ClassificationMatchMode = DEFAULT_ARCHIVE_MATCH,
): boolean {
  if (filters.length === 0) return true;
  const set = new Set(held);
  return mode === "MATCH_ALL" ? filters.every((code) => set.has(code)) : filters.some((code) => set.has(code));
}

export function fromLegacyPermitType(
  permitType: string,
  catalog: ClassificationDefinitionView[] = DEFAULT_CLASSIFICATION_CATALOG,
): ClassificationSetView {
  const code = isClassificationCode(permitType) ? permitType : "GENERAL_WORK";
  return resolveClassifications([code], catalog);
}
