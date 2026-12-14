import { apiRequest } from "../lib/api/client";
import { ApiError } from "../lib/api/errors";
import { authHeaders } from "./plantDirectory";

export type ConfirmationMethod = "PIN" | "EXPLICIT_SESSION_CONFIRMATION" | "IN_PERSON_SIGNATURE";

export interface LifecycleConfirmBody {
  revision: number;
  pin?: string | null;
  confirmationMethod?: ConfirmationMethod | null;
  deviceId?: string | null;
}

let cachedRequirePin: boolean | null = null;

export async function fetchLifecycleRequiresPin(token: string): Promise<boolean> {
  try {
    const body = await apiRequest<{ requirePinForLifecycleSignOff?: boolean }>(
      "/api/v1/identity/lifecycle-sign-off-policy",
      { headers: authHeaders(token) },
    );
    cachedRequirePin = Boolean(body.requirePinForLifecycleSignOff);
    return cachedRequirePin;
  } catch {
    // Fail closed to PIN until policy is known.
    cachedRequirePin = true;
    return true;
  }
}

export function lifecycleRequiresPinCached(): boolean | null {
  return cachedRequirePin;
}

export function confirmationBody(revision: number, pin: string | null, requirePin: boolean): LifecycleConfirmBody {
  if (requirePin) {
    return { revision, pin: pin ?? "", confirmationMethod: "PIN", deviceId: null };
  }
  return {
    revision,
    pin: null,
    confirmationMethod: "EXPLICIT_SESSION_CONFIRMATION",
    deviceId: null,
  };
}

export const SIGN_OFF_ATTESTATIONS: Record<string, string> = {
  EQUIPMENT_OWNER:
    "I confirm that the affected equipment/process has been prepared for the work described in this Permit.",
  CRAFT_RECEIVER:
    "I have reviewed the Permit scope, hazards, controls, and applicable requirements.",
  SHIFT_SUPERVISOR:
    "I have reviewed the Permit scope, hazards, controls, and applicable requirements.",
  PERMIT_AUTHORIZER:
    "I authorize and issue this Permit. Work is authorized under the conditions recorded on this Permit.",
  FIRE_WATCH: "I acknowledge my Fire Watch responsibilities for this Permit.",
  ATTENDANT: "I acknowledge my Attendant responsibilities for this Permit.",
  AUTHORIZED_ENTRANT: "I acknowledge my Authorized Entrant responsibilities for this Permit.",
  GAS_TESTER: "I acknowledge my Gas Tester responsibilities for this Permit.",
  COMPETENT_PERSON: "I acknowledge my Competent Person responsibilities for this Permit.",
  QUALIFIED_ELECTRICAL_WORKER: "I acknowledge my Qualified Electrical Worker responsibilities for this Permit.",
  SAFETY_WATCH: "I acknowledge my Safety Watch responsibilities for this Permit.",
};

export function signOffMessage(error: unknown): string {
  const code = error instanceof ApiError ? error.code : "";
  switch (code) {
    case "equipment-owner-signoff-required":
      return "Equipment Owner sign-off required.";
    case "permit-receiver-signoff-required":
      return "Permit Receiver sign-off required.";
    case "specialty-signoff-required":
      return "Specialty personnel acknowledgement required.";
    case "specialty-incomplete":
      return "Specialty qualifications incomplete.";
    case "specialty-not-applicable":
      return "That specialty sign-off does not apply to this Permit.";
    case "specialty-assignee-required":
      return "Only the assigned specialty person can acknowledge.";
    case "equipment-owner-required":
      return "Only the assigned Equipment Owner can confirm that sign-off.";
    case "permit-receiver-required":
      return "Only the assigned Permit Receiver can accept this Permit.";
    case "craft-name-required":
      return "Craft / Permit Receiver name is required before acknowledgement.";
    case "shift-supervisor-required":
      return "Shift Supervisor selection is required.";
    case "shift-supervisor-invalid":
      return "Select a Shift Supervisor from the approved roster.";
    case "shift-supervisor-signoff-required":
      return "Shift Supervisor sign-off required.";
    case "signature-required":
      return "An in-person signature must be confirmed. Entering a name does not sign the Permit.";
    case "facilitator-is-not-the-signer":
      return "The facilitating user is not recorded as the signer.";
    case "use-authenticated-signoff":
      return "This person is signed in. Confirm the sign-off with that session.";
    case "signer-mismatch":
      return "The signed-in user cannot sign as another person.";
    case "pin-required":
      return "A Permit Control PIN is required for this action.";
    case "plant-connection-required":
      return "Plant connection required.";
    case "capability-required":
      return "Your Permit Control roles do not allow this action.";
    case "permit-not-ready":
      return "The Permit is missing required preparation.";
    default:
      return "";
  }
}
