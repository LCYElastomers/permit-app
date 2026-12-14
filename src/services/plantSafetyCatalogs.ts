/** Stakeholder-approved plant safety catalogs (mirrors server PlantSafetyCatalogs). */

export const WORKING_AT_HEIGHTS_CODE = "FALL";
export const WORKING_AT_HEIGHTS_NAME = "Working at Heights";

export function isWorkingAtHeightsHazard(code: string | undefined | null): boolean {
  if (!code) return false;
  const value = code.trim();
  return (
    value.toLowerCase() === "fall" ||
    value.toUpperCase() === WORKING_AT_HEIGHTS_CODE ||
    value.toLowerCase() === "working_at_heights" ||
    value === WORKING_AT_HEIGHTS_NAME
  );
}

export interface SafetyCatalogRow {
  code: string;
  name: string;
  displayOrder: number;
}

/** From docs/hazards.xlsx + Working at Heights + Other. */
export const APPROVED_HAZARDS: SafetyCatalogRow[] = [
  { code: "CHEMICAL_EXPOSURE", name: "Potential chemical exposure", displayOrder: 10 },
  { code: "STANDING_WATER", name: "Standing water", displayOrder: 20 },
  { code: "FLAMMABLE_ATMOSPHERE", name: "Flammable atmosphere", displayOrder: 30 },
  { code: "PRESSURIZED_EQUIPMENT", name: "Pressurized equipment", displayOrder: 40 },
  { code: "OXYGEN_ATMOSPHERE", name: "Oxygen deficient or oxygen enriched atmosphere", displayOrder: 50 },
  { code: "STORED_MECHANICAL_ENERGY", name: "Stored mechanical energy", displayOrder: 60 },
  { code: "HOT_SURFACES", name: "Hot Surfaces", displayOrder: 70 },
  { code: "SLIP_TRIP_FALLS", name: "Slip, trip, falls", displayOrder: 80 },
  { code: "FALLING_OBJECTS", name: "Falling objects", displayOrder: 90 },
  { code: "OVERHEAD_WORK", name: "Overhead work", displayOrder: 100 },
  { code: "CONGESTED_WORK", name: "Congested work environment", displayOrder: 110 },
  { code: "EXCESSIVE_NOISE", name: "Excessive noise", displayOrder: 120 },
  { code: "HEAT_STRESS", name: "Heat stress", displayOrder: 130 },
  { code: "COLD_STRESS", name: "Cold stress", displayOrder: 140 },
  { code: "INADEQUATE_LIGHTING", name: "Inadequate lighting", displayOrder: 150 },
  { code: "RESTRICTED_ACCESS", name: "Restricted access or egress", displayOrder: 160 },
  { code: "VEHICLE_TRAFFIC", name: "Vehicle or mobile equipment traffic", displayOrder: 170 },
  { code: "PINCH_POINTS", name: "Pinch Points", displayOrder: 180 },
  { code: "ROTATING_EQUIPMENT", name: "Rotating equipment or moving machinery", displayOrder: 190 },
  { code: "SHARP_EDGES", name: "Sharp edges", displayOrder: 200 },
  { code: "FALLING_SHIFTING_MATERIALS", name: "Falling or shifting materials", displayOrder: 210 },
  { code: "MANUAL_MATERIAL_HANDLING", name: "Manual material handling", displayOrder: 220 },
  { code: "ERGONOMIC_HAZARDS", name: "Ergonomic or repetitive-motion hazards", displayOrder: 230 },
  { code: "DEFECTIVE_EQUIPMENT", name: "Defective or damaged equipment", displayOrder: 240 },
  { code: "SIMOPS", name: "Simultaneous operations (SIMOPS)", displayOrder: 250 },
  { code: "NEAR_ACTIVE_PROCESS", name: "Work near active process equipment", displayOrder: 260 },
  { code: "SAFETY_CRITICAL_IMPACT", name: "Potential impact to safety critical equipment", displayOrder: 270 },
  { code: "ENVIRONMENTAL_IMPACTS", name: "Environmental impacts", displayOrder: 280 },
  { code: WORKING_AT_HEIGHTS_CODE, name: WORKING_AT_HEIGHTS_NAME, displayOrder: 290 },
  { code: "OTHER", name: "Other", displayOrder: 900 },
];

/** Permit hazards offered before hazards.xlsx. fall and other are already FALL and OTHER. */
export const PREVIOUSLY_SELECTABLE_HAZARDS: SafetyCatalogRow[] = [
  { code: "atmospheric", name: "Atmospheric", displayOrder: 1010 },
  { code: "stored energy", name: "Stored Energy", displayOrder: 1020 },
  { code: "chemical exposure", name: "Chemical Exposure", displayOrder: 1030 },
  { code: "fire/hot work", name: "Fire / Hot Work", displayOrder: 1040 },
  { code: "engulfment", name: "Engulfment", displayOrder: 1050 },
  { code: "excavation/cave-in", name: "Excavation / Cave-In", displayOrder: 1060 },
  { code: "underground utilities", name: "Underground Utilities", displayOrder: 1070 },
  { code: "traffic", name: "Traffic", displayOrder: 1080 },
  { code: "water", name: "Water", displayOrder: 1090 },
  { code: "electrical", name: "Electrical", displayOrder: 1100 },
];

export const PLANT_STANDARD_PPE: SafetyCatalogRow[] = [
  { code: "HARD_HAT", name: "Hard Hat", displayOrder: 10 },
  { code: "SAFETY_GLASSES", name: "Safety Glasses", displayOrder: 20 },
  { code: "FR_CLOTHING", name: "FR Clothing", displayOrder: 30 },
  { code: "STEEL_TOE_BOOTS", name: "Steel-Toe Boots", displayOrder: 40 },
  { code: "GLOVES", name: "Gloves", displayOrder: 50 },
  { code: "HEARING_PROTECTION", name: "Hearing Protection", displayOrder: 60 },
];

export const ADDITIONAL_PPE: SafetyCatalogRow[] = [
  { code: "RESPIRATORY", name: "Respiratory Protection", displayOrder: 10 },
  { code: "GOGGLES", name: "Goggles", displayOrder: 20 },
  { code: "FACE_SHIELD", name: "Face Shield", displayOrder: 30 },
  { code: "CHEMICAL_SUIT", name: "Chemical Suit", displayOrder: 40 },
  { code: "CHEMICAL_GLOVES", name: "Chemical Gloves", displayOrder: 50 },
  { code: "CHEMICAL_BOOTS", name: "Chemical Boots", displayOrder: 60 },
];

export const FIRE_EXTINGUISHER_TYPES: SafetyCatalogRow[] = [
  { code: "CO2", name: "CO₂", displayOrder: 10 },
  { code: "DRY_CHEMICAL_MULTIPURPOSE", name: "Dry Chemical Multipurpose", displayOrder: 20 },
];

export const WORK_PLATFORMS: SafetyCatalogRow[] = [
  { code: "JLG", name: "JLG", displayOrder: 10 },
  { code: "SCISSOR_LIFT", name: "Scissor Lift", displayOrder: 20 },
  { code: "PERSONNEL_BASKET", name: "Personnel Basket", displayOrder: 30 },
  { code: "LADDER", name: "Ladder", displayOrder: 40 },
  { code: "SCAFFOLD", name: "Scaffold", displayOrder: 50 },
  { code: "OTHER", name: "Other", displayOrder: 90 },
];

export const CONTROL_ADDITIONS: SafetyCatalogRow[] = [
  { code: "FIRE_EXTINGUISHER", name: "Fire Extinguisher", displayOrder: 200 },
  { code: "FALL_PROTECTION_HARNESS", name: "Fall Protection Harness", displayOrder: 210 },
];

export function plantStandardPpeCodesCsv(): string {
  return PLANT_STANDARD_PPE.map((item) => item.code).join(",");
}
