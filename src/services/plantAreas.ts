/** Stakeholder-confirmed plant Area labels and display order. */
export const CONFIRMED_AREA_NAMES = [
  "100",
  "200",
  "300",
  "400",
  "500",
  "600",
  "700",
  "800",
  "900",
  "Plant Admin",
  "Reaction Lab",
  "QC Lab",
  "West Admin",
  "Product Warehouse",
  "Other",
] as const;

export const OTHER_AREA_NAME = "Other";
export const OTHER_AREA_DESCRIPTION_MAX = 120;

export function isOtherArea(name: string | null | undefined): boolean {
  return (name ?? "").trim() === OTHER_AREA_NAME;
}

export function isConfirmedArea(name: string | null | undefined): boolean {
  return (CONFIRMED_AREA_NAMES as readonly string[]).includes((name ?? "").trim());
}

export function formatAreaLabel(areaName: string | null | undefined, otherDescription?: string | null): string {
  const name = (areaName ?? "").trim();
  if (!isOtherArea(name)) return name;
  const detail = (otherDescription ?? "").trim();
  return detail ? `${OTHER_AREA_NAME} · ${detail}` : OTHER_AREA_NAME;
}

export function focusSpecifyAreaField() {
  window.setTimeout(() => document.getElementById("specify-area")?.focus(), 0);
}

export function sortAreasByPlantOrder<T extends { name: string }>(areas: T[]): T[] {
  const rank = new Map(CONFIRMED_AREA_NAMES.map((name, index) => [name, index]));
  return areas.slice().sort((left, right) => {
    const leftRank = rank.get(left.name as (typeof CONFIRMED_AREA_NAMES)[number]);
    const rightRank = rank.get(right.name as (typeof CONFIRMED_AREA_NAMES)[number]);
    if (leftRank !== undefined && rightRank !== undefined) return leftRank - rightRank;
    if (leftRank !== undefined) return -1;
    if (rightRank !== undefined) return 1;
    return left.name.localeCompare(right.name);
  });
}
