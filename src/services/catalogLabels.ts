import { APPROVED_HAZARDS, ADDITIONAL_PPE, CONTROL_ADDITIONS, FIRE_EXTINGUISHER_TYPES, PLANT_STANDARD_PPE, WORK_PLATFORMS } from "./plantSafetyCatalogs";

/** Presentation names for catalog codes. Historical codes keep readable labels. */
const LABELS: Record<string, string> = {
  // Legacy hazard codes (historical permits)
  atmospheric: "Atmospheric",
  "stored energy": "Stored Energy",
  "chemical exposure": "Chemical Exposure",
  "fire/hot work": "Fire / Hot Work",
  fall: "Working at Heights",
  FALL: "Working at Heights",
  engulfment: "Engulfment",
  "excavation/cave-in": "Excavation / Cave-In",
  "underground utilities": "Underground Utilities",
  traffic: "Traffic",
  water: "Water",
  electrical: "Electrical",
  other: "Other",
  OTHER: "Other",
  // Controls
  JSA: "JSA",
  SOP: "SOP",
  LOTO: "LOTO",
  barricades: "Barricades",
  ventilation: "Ventilation",
  monitoring: "Monitoring",
  "fire watch": "Fire Watch",
  rescue: "Rescue",
  PPE: "PPE",
  "other controls": "Other Controls",
  BARRICADES: "Barricades",
  VENTILATION: "Ventilation",
  MONITORING: "Monitoring",
  FIRE_WATCH: "Fire Watch",
  RESCUE: "Rescue",
  OTHER_CONTROLS: "Other Controls",
  H2S: "H2S",
  LEL: "LEL",
  O2: "O2",
  APR: "APR",
  ASR: "ASR",
};

for (const item of APPROVED_HAZARDS) LABELS[item.code] = item.name;
for (const item of PLANT_STANDARD_PPE) LABELS[item.code] = item.name;
for (const item of ADDITIONAL_PPE) LABELS[item.code] = item.name;
for (const item of FIRE_EXTINGUISHER_TYPES) LABELS[item.code] = item.name;
for (const item of WORK_PLATFORMS) LABELS[item.code] = item.name;
for (const item of CONTROL_ADDITIONS) LABELS[item.code] = item.name;

const publishedLabels = new Map<string, string>();

/** Published catalog names, including disabled rows, override the built-in label map. */
export function rememberCatalogLabels(items: { code: string; name: string }[]): void {
  for (const item of items) {
    if (item.code) publishedLabels.set(item.code, item.name);
  }
}

export function catalogLabel(code: string): string {
  return publishedLabels.get(code) ?? LABELS[code] ?? code;
}
