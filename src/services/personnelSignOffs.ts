import type { PermitDraft } from "../types";
import { shiftSupervisorByCode } from "./shiftSupervisors";

export interface SignOffRequirement {
  role: string;
  label: string;
  assignedName: string;
  manual: boolean;
  authenticatedUserId?: string;
  decision: string;
  responsibility: string;
}

export interface CapturedSignature {
  name: string;
  time: string;
  strokes?: string;
  facilitator?: string;
  method?: string;
  revision?: number;
  responsibility?: string;
}

const SPECIALTY: { field: string; role: string; label: string; decision: string }[] = [
  { field: "fireWatch", role: "FIRE_WATCH", label: "Fire Watch", decision: "FIRE_WATCH_ACKNOWLEDGED" },
  { field: "attendant", role: "ATTENDANT", label: "Confined Space Attendant", decision: "ATTENDANT_ACKNOWLEDGED" },
  { field: "entrant", role: "AUTHORIZED_ENTRANT", label: "Authorized Entrant", decision: "AUTHORIZED_ENTRANT_ACKNOWLEDGED" },
  { field: "gasTester", role: "GAS_TESTER", label: "Gas Tester", decision: "GAS_TESTER_ACKNOWLEDGED" },
  { field: "competentPerson", role: "COMPETENT_PERSON", label: "Competent Person", decision: "COMPETENT_PERSON_ACKNOWLEDGED" },
  { field: "qualifiedWorker", role: "QUALIFIED_ELECTRICAL_WORKER", label: "Qualified Electrical Worker", decision: "QEW_ACKNOWLEDGED" },
  { field: "observer", role: "SAFETY_WATCH", label: "Safety Watch", decision: "SAFETY_WATCH_ACKNOWLEDGED" },
];

export const SIGNATURE_ATTESTATION =
  "I have reviewed the Permit scope, hazards, controls, and applicable requirements.";

/** Personnel named during preparation. Company and department are not sign-off roles. */
export function personnelSignOffPlan(form: PermitDraft): SignOffRequirement[] {
  const items: SignOffRequirement[] = [];
  const supervisorName = (form.names.shiftSupervisor || form.requester || "").trim();
  if (supervisorName) {
    const roster = shiftSupervisorByCode(form.fields.shiftSupervisorCode);
    items.push({
      role: "SHIFT_SUPERVISOR",
      label: "Shift Supervisor",
      assignedName: supervisorName,
      manual: !roster?.userId,
      authenticatedUserId: roster?.userId ?? undefined,
      decision: "SHIFT_SUPERVISOR_ACKNOWLEDGED",
      responsibility: "Shift Supervisor",
    });
  }
  const craft = form.craft.trim();
  if (craft) {
    items.push({
      role: "CRAFT_RECEIVER",
      label: "Craft / Permit Receiver",
      assignedName: craft,
      manual: true,
      decision: "ACCEPTED",
      responsibility: "Craft / Permit Receiver",
    });
  }
  const owner = (form.names.equipmentOwner || "").trim();
  items.push({
    role: "EQUIPMENT_OWNER",
    label: "Equipment Owner",
    assignedName: owner || "Assigned person",
    manual: !form.fields.equipmentOwnerUserId,
    authenticatedUserId: form.fields.equipmentOwnerUserId || undefined,
    decision: "EQUIPMENT_READY",
    responsibility: "Equipment Owner",
  });
  for (const specialty of SPECIALTY) {
    const name = (form.fields[specialty.field] || "").trim();
    if (!name) continue;
    items.push({
      role: specialty.role,
      label: specialty.label,
      assignedName: name,
      manual: true,
      decision: specialty.decision,
      responsibility: specialty.label,
    });
  }
  return items;
}

export function informationalFieldRequiresSignature(field: string): boolean {
  const key = field.trim().toLowerCase();
  return key === "company" || key === "department" || key === "departmentcode" ? false : false;
}

export function hasStroke(strokes: string | undefined | null): boolean {
  return Boolean(strokes && strokes.trim().length >= 8 && strokes.includes(","));
}

export function pointerCaptured(type: string): boolean {
  const normalized = type === "stylus" ? "pen" : type === "finger" ? "touch" : type;
  return normalized === "mouse" || normalized === "pen" || normalized === "touch";
}

/** A typed name is not a signature. Manual roles need an explicitly confirmed stroke. */
export function signOffCaptured(signature: CapturedSignature | undefined, manual: boolean): boolean {
  if (!signature?.name?.trim() || !signature.time) return false;
  if (manual || signature.method === "IN_PERSON_SIGNATURE") {
    return signature.method === "IN_PERSON_SIGNATURE" && hasStroke(signature.strokes);
  }
  return signature.method === "EXPLICIT_SESSION_CONFIRMATION";
}

export function usesAuthenticatedSession(item: SignOffRequirement, sessionUserId: string | null | undefined): boolean {
  if (item.role === "CRAFT_RECEIVER") return false;
  return Boolean(item.authenticatedUserId && sessionUserId && item.authenticatedUserId === sessionUserId);
}

/** Keep the captured signature on the draft. Do not mark the permit ACTIVE. */
export function applyLocalSignature(form: PermitDraft, role: string, signature: CapturedSignature): PermitDraft {
  const alias = workflowSignatureKey(role);
  return {
    ...form,
    signatures: {
      ...form.signatures,
      [role]: signature,
      ...(alias ? { [alias]: signature } : {}),
    },
  };
}

export function workflowSignatureKey(role: string): string | null {
  switch (role) {
    case "SHIFT_SUPERVISOR":
      return "supervisor";
    case "CRAFT_RECEIVER":
      return "craft";
    case "EQUIPMENT_OWNER":
      return "equipmentOwner";
    case "FIRE_WATCH":
      return "firewatch";
    default:
      return null;
  }
}

export function mayIssueWithoutServerAcknowledgement(): boolean {
  return false;
}
