import { permitType } from "./permitTypes";
import { APPROVED_HAZARDS, plantStandardPpeCodesCsv } from "./services/plantSafetyCatalogs";
import type { ListScreen, Permit, PermitDraft, PermitKind, PermitStatus } from "./types";

export const STEPS = [
  { num: "01", label: "SCOPE" },
  { num: "02", label: "HAZARDS" },
  { num: "03", label: "CONTROLS" },
  { num: "04", label: "PERMIT DETAILS" },
  { num: "05", label: "FINAL CHECK" },
  { num: "06", label: "AUTHORIZATION" },
] as const;

/** Approved hazard codes (docs/hazards.xlsx + Working at Heights). Fallback when catalog cache empty. */
export const HAZARDS = APPROVED_HAZARDS.map((item) => item.code);

export const CONTROLS = [
  "JSA",
  "SOP",
  "LOTO",
  "barricades",
  "ventilation",
  "monitoring",
  "fire watch",
  "rescue",
  "PPE",
  "FIRE_EXTINGUISHER",
  "FALL_PROTECTION_HARNESS",
  "other controls",
] as const;

export function kindTitle(kind: PermitKind): string {
  return permitType(kind).title;
}

export function kindShort(kind: PermitKind): string {
  return permitType(kind).short;
}

export function statusLabel(status: PermitStatus): string {
  switch (status) {
    case "active":
      return "ACTIVE";
    case "pending":
      return "PENDING REVIEW";
    case "suspended":
      return "SUSPENDED";
    case "closed":
      return "CLOSED";
    case "expired":
      return "EXPIRED";
  }
}

export function statusFromLabel(label: string): PermitStatus {
  switch (label) {
    case "PENDING REVIEW":
      return "pending";
    case "SUSPENDED":
      return "suspended";
    case "CLOSED":
      return "closed";
    case "EXPIRED":
      return "expired";
    default:
      return "active";
  }
}

export function screenLabel(screen: ListScreen): string {
  switch (screen) {
    case "command":
      return "Command Center";
    case "active":
    case "pending":
    case "suspended":
      return "Permits";
    case "new":
      return "New Permit";
    case "drafts":
      return "Drafts";
    case "archive":
      return "Archive";
    case "templates":
      return "Templates";
    case "contractors":
      return "Contractors";
    case "equipment":
      return "Equipment";
    case "users":
      return "Users";
    case "administration":
      return "Administration";
    case "profile":
      return "My Profile";
  }
}

export function parseHm(value: string): number | null {
  const match = /^(\d{2}):(\d{2})$/.exec(value);
  if (!match) return null;
  return Number(match[1]) * 60 + Number(match[2]);
}

export function shiftTime(value: string, minutes: number): string {
  const parsed = parseHm(value);
  if (parsed === null) return value;
  const total = (parsed + minutes + 24 * 60) % (24 * 60);
  const h = Math.floor(total / 60);
  const m = total % 60;
  return `${String(h).padStart(2, "0")}:${String(m).padStart(2, "0")}`;
}

export type ExpiryState = "ok" | "soon" | "overdue" | "none";

export function minutesUntil(expires: string, nowHm: string): number | null {
  const end = parseHm(expires);
  const now = parseHm(nowHm);
  if (end === null || now === null) return null;
  return end - now;
}

export function expiryState(expires: string, nowHm: string): ExpiryState {
  const diff = minutesUntil(expires, nowHm);
  if (diff === null) return "none";
  if (diff < 0) return "overdue";
  if (diff <= 120) return "soon";
  return "ok";
}

export function expiryLabel(expires: string, nowHm: string): string | null {
  const diff = minutesUntil(expires, nowHm);
  const state = expiryState(expires, nowHm);
  if (diff === null || state === "ok" || state === "none") return null;
  if (state === "overdue") return "EXPIRED";
  return `${diff} MIN REMAINING`;
}

export function authorizationHold(
  permit: Pick<Permit, "status" | "expires">,
  nowHm: string,
): "suspended" | "expired" | null {
  if (permit.status === "suspended") return "suspended";
  if (permit.status === "expired") return "expired";
  if (permit.status === "active" && expiryState(permit.expires, nowHm) === "overdue") return "expired";
  return null;
}

export function assetLine(permit: Pick<Permit, "kind" | "equipment" | "location" | "area">): string {
  const place =
    permitType(permit.kind).place === "location"
      ? permit.location || permit.equipment
      : permit.equipment || permit.location;
  return `${place} / ${permit.area}`;
}

export function detailFields(kind: PermitKind) {
  return permitType(kind).fields;
}

export interface AuthRole {
  id: string;
  label: string;
  required: boolean;
}

export function authorizationRoles(draft: PermitDraft): AuthRole[] {
  const roles: AuthRole[] = [
    { id: "supervisor", label: "Shift Supervisor", required: true },
    { id: "requester", label: "Requester", required: false },
    { id: "craft", label: "Craft / Permit Receiver", required: true },
  ];
  const seen = new Set(roles.map((role) => role.id));
  for (const kind of draft.activities?.length
    ? (() => {
        // Lazy import avoided: specialty roles from primary + activity-driven kinds.
        const kinds = new Set<PermitKind>([draft.kind]);
        if (draft.activities.includes("HOT_WORK")) kinds.add("hot-work");
        if (draft.activities.includes("CONFINED_SPACE")) kinds.add("confined-space");
        if (draft.activities.includes("OPENING_BLINDING")) kinds.add("opening-blinding");
        if (draft.activities.includes("EXCAVATION")) kinds.add("excavation");
        if (draft.activities.includes("LIVE_ELECTRICAL")) kinds.add("live-electrical");
        return [...kinds];
      })()
    : [draft.kind]) {
    for (const role of permitType(kind).roles) {
      if (seen.has(role.id)) continue;
      seen.add(role.id);
      roles.push({ ...role });
    }
  }
  const hotWorkSelected = draft.hazards.includes("fire/hot work")
    || draft.controls.includes("fire watch")
    || (draft.activities ?? []).includes("HOT_WORK");
  if (hotWorkSelected) {
    const fireWatch = roles.find((role) => role.id === "firewatch");
    if (fireWatch) fireWatch.required = true;
    else roles.push({ id: "firewatch", label: "Fire Watch", required: true });
  }
  return roles;
}

export function emptyDraft(kind: PermitKind = "general"): PermitDraft {
  return {
    id: "",
    code: "",
    kind,
    activities: [],
    step: 0,
    area: "",
    areaId: "",
    otherAreaDescription: "",
    place: "",
    workOrder: "",
    description: "",
    companyType: "Contractor",
    company: "",
    requester: "",
    craft: "",
    plannedStart: "",
    plannedEnd: "",
    hazards: [],
    controls: [],
    fields: {
      plantStandardPpe: plantStandardPpeCodesCsv(),
    },
    names: {},
    signatures: {},
    retainedModuleState: {},
    updated: "",
    permitNumber: null,
    outboxStatus: "",
  };
}

export function toggleItem(list: string[], value: string): string[] {
  return list.includes(value) ? list.filter((item) => item !== value) : [...list, value];
}

const SCOPE_GAPS = new Set([
  "Area",
  "Equipment / location",
  "Job description",
  "Work order",
  "Company",
  "Requester",
  "Craft / permit receiver",
  "Planned start",
  "Planned expiration",
]);

export function preparationSections(draft: PermitDraft): { label: string; complete: boolean }[] {
  const missing = new Set(preparationGaps(draft));
  return [
    { label: "Scope", complete: [...SCOPE_GAPS].every((item) => !missing.has(item)) },
    { label: "Hazards", complete: !missing.has("At least one hazard") },
    { label: "Controls", complete: ![...missing].some((item) => item.toLowerCase().includes("control")) },
    { label: "Permit Details", complete: ![...missing].some((item) => item.toLowerCase().includes("detail")) },
  ];
}

/** Local submit depends on the permit content. Plant Link is not an input. */
export function canSubmitForReview(draft: PermitDraft): boolean {
  return draft.lifecycleStatus !== "PENDING_REVIEW" && preparationGaps(draft).length === 0;
}

export function preparationGaps(draft: PermitDraft): string[] {
  const missing: string[] = [];
  if (!draft.area) missing.push("Area");
  if (draft.area === "Other" && !draft.otherAreaDescription.trim()) missing.push("Other Area Description");
  if (!draft.place.trim()) missing.push("Equipment / location");
  if (!draft.description.trim()) missing.push("Job description");
  if (!draft.workOrder.trim()) missing.push("Work order");
  if (draft.companyType === "LCY") {
    const code = (draft.fields.departmentCode ?? "").trim();
    if (!code || !["MECH", "CIVIL", "IE", "ENG"].includes(code)) missing.push("Department");
  } else {
    const contractor =
      (draft.fields.contractorCompany ?? "").trim() ||
      (draft.company.trim().startsWith("LCY") ? "" : draft.company.trim());
    if (!contractor) missing.push("Contractor Company");
  }
  const supervisorCode = (draft.fields.shiftSupervisorCode ?? "").trim();
  if (!supervisorCode || !draft.requester.trim()) missing.push("Shift Supervisor");
  if (!draft.craft.trim()) missing.push("Craft / Permit Receiver");
  if (!draft.plannedStart) missing.push("Planned start");
  if (!draft.plannedEnd) missing.push("Planned expiration");
  if (draft.hazards.length === 0) missing.push("At least one hazard");
  if (draft.controls.length === 0) missing.push("Controls");
  const ppe = `${draft.fields.ppe ?? ""} ${draft.fields.electricalPpe ?? ""}`.trim();
  if (!ppe) missing.push("PPE");
  return missing;
}

export function issueBlockers(draft: PermitDraft): string[] {
  const missing = preparationGaps(draft);
  for (const role of authorizationRoles(draft)) {
    if (role.required && !draft.signatures[role.id]) missing.push(`${role.label} sign-off`);
  }
  return missing;
}

export function titleCase(value: string): string {
  return value.replace(/(^|[\s/])([a-z])/g, (_, lead: string, char: string) => `${lead}${char.toUpperCase()}`);
}
