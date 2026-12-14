import { apiRequest } from "../lib/api/client";
import { ApiError } from "../lib/api/errors";
import { kindFromServerPermitType } from "./generalWorkDraft";
import { formatAreaLabel } from "./plantAreas";
import type { Permit, PermitStatus } from "../types";

export interface PlantUser {
  id: string;
  permitUserCode: string;
  displayName: string;
  windowsUsername: string;
  windowsDomain: string | null;
  personnelReference: string;
  personnelCode: string;
  jobTitle: string;
  department: string | null;
  enabled: boolean;
  pinState: string;
  pinChangedAt: string | null;
  failedAttempts: number | null;
  lockedUntil: string | null;
  roles: string[];
  qualifications: { id: string; qualificationType: string; effectiveDate: string | null; expirationDate: string | null; enabled: boolean; notes: string | null }[];
  email?: string | null;
  mobilePhone?: string | null;
  mobileVerifiedAt?: string | null;
  alternatePhone?: string | null;
  notificationPreferences?: { channel: string; topic: string; enabled: boolean }[];
}

export interface PlantSession {
  token: string;
  user: PlantUser;
}

export interface PlantChoice {
  id: string;
  permitUserCode: string;
  displayName: string;
  jobTitle: string;
}

export interface PlantApproval {
  actingRole: string;
  displayName: string;
  permitUserCode: string;
  jobTitle: string | null;
  at: string | null;
  decision?: string | null;
  revision?: number | null;
  userId?: string | null;
}

export interface PlantAuthorizationHistory {
  revision: number;
  action: string;
  displayName: string;
  at: string | null;
  permitUserCode: string | null;
  userId: string | null;
  reason?: string | null;
}

export interface PlantPermit {
  id: string;
  permitNumber: string;
  permitType: string;
  status: string;
  revision: number;
  jobDescription: string;
  workOrder: string;
  areaName: string | null;
  equipmentTag?: string | null;
  createdBy?: string | null;
  allowSelfAuthorization?: boolean;
  hazards: string[];
  controls: string[];
  ppe: string[];
  modules: string[];
  approvals: PlantApproval[];
  missing: string[];
  authorizationHistory?: PlantAuthorizationHistory[];
  atmosphericRecorded?: boolean;
  adminReviewState?: string | null;
  equipmentOwner?: string | null;
  permitReceiver?: string | null;
  otherAreaDescription?: string | null;
  assignments?: { qualification: string; displayName: string }[];
  atmosphereFacts?: { name: string; label: string; value: string }[] | null;
}

const TOKEN = "permit-control-session";

export function readSessionToken(): string | null {
  try {
    return sessionStorage.getItem(TOKEN);
  } catch {
    return null;
  }
}

export function storeSessionToken(token: string | null) {
  try {
    if (token) sessionStorage.setItem(TOKEN, token);
    else sessionStorage.removeItem(TOKEN);
  } catch {
    /* the browser session is unavailable; the acting user is forgotten on reload */
  }
}

export function authHeaders(token: string): HeadersInit {
  return { Authorization: `Bearer ${token}` };
}

export async function openWindowsSession(domain: string | null, username: string) {
  return apiRequest<{ kind: "mapped" | "select"; session: PlantSession | null; choices: PlantChoice[] }>("/api/v1/identity/sessions", {
    method: "POST",
    body: JSON.stringify({ windowsDomain: domain, windowsUsername: username }),
  });
}

export async function confirmPlantUser(userId: string, pin: string) {
  return apiRequest<PlantSession>("/api/v1/identity/sessions/confirm", {
    method: "POST",
    body: JSON.stringify({ userId, pin, deviceId: null }),
  });
}

export async function currentPlantUser(token: string) {
  return apiRequest<PlantUser>("/api/v1/identity/session", { headers: authHeaders(token) });
}

export async function updateOwnProfile(token: string, profile: {
  email: string;
  mobilePhone: string;
  alternatePhone: string;
  preferences: { channel: string; topic: string; enabled: boolean }[];
}) {
  return apiRequest<PlantUser>("/api/v1/identity/profile", {
    method: "PUT",
    headers: authHeaders(token),
    body: JSON.stringify(profile),
  });
}

export async function enrollPin(token: string, pin: string, confirmPin: string) {
  await apiRequest<unknown>("/api/v1/identity/pin", {
    method: "POST",
    headers: authHeaders(token),
    body: JSON.stringify({ pin, confirmPin, deviceId: null }),
  });
}

export function needsPinEnrollment(pinState: string | null | undefined): boolean {
  return pinState === "NOT_ENROLLED" || pinState === "ENROLLMENT_REQUIRED";
}

export function showCreatePinForm(pinState: string | null | undefined, enrollmentSaved: boolean): boolean {
  return !enrollmentSaved && needsPinEnrollment(pinState);
}

export type PinEnrollmentFinish =
  | { kind: "active"; user: PlantUser }
  | { kind: "saved" }
  | { kind: "failed"; message: string };

export async function completePinEnrollment(
  token: string,
  pin: string,
  confirmPin: string,
  current: (sessionToken: string) => Promise<PlantUser> = currentPlantUser,
): Promise<PinEnrollmentFinish> {
  let saved = false;
  try {
    await enrollPin(token, pin, confirmPin);
    saved = true;
  } catch (error) {
    if (error instanceof ApiError && error.code === "pin-already-enrolled") saved = true;
    else return { kind: "failed", message: pinMessage(error) };
  }

  try {
    return { kind: "active", user: await current(token) };
  } catch {
    return saved ? { kind: "saved" } : { kind: "failed", message: pinMessage(new ApiError(0)) };
  }
}

export async function changePin(token: string, currentPin: string, newPin: string, confirmPin: string) {
  await apiRequest<unknown>("/api/v1/identity/pin/change", {
    method: "POST",
    headers: authHeaders(token),
    body: JSON.stringify({ currentPin, newPin, confirmPin, deviceId: null }),
  });
}

export async function eligibleAssignees(token: string, qualification: string) {
  const query = new URLSearchParams({ qualification });
  return apiRequest<{ id: string; displayName: string; jobTitle: string; qualification: string; status: string }[]>(
    `/api/v1/users/eligible?${query}`,
    { headers: authHeaders(token) },
  );
}

export async function correctPlantReadiness(
  token: string,
  permitId: string,
  body: { code: string; value?: string; assigneeId?: string; acknowledgeAuthorization: boolean; fields?: { name: string; value: string }[] },
) {
  return apiRequest<PlantPermit>(`/api/v1/permits/${permitId}/readiness`, {
    method: "POST",
    headers: authHeaders(token),
    body: JSON.stringify({ ...body, deviceId: null }),
  });
}

export async function listPlantUsers(token: string, search: string, enabled: "all" | "enabled" | "disabled") {
  const query = new URLSearchParams();
  if (search.trim()) query.set("search", search.trim());
  if (enabled !== "all") query.set("enabled", enabled === "enabled" ? "true" : "false");
  const suffix = query.size ? `?${query}` : "";
  return apiRequest<PlantUser[]>(`/api/v1/users${suffix}`, { headers: authHeaders(token) });
}

export async function savePlantUser(token: string, user: PlantUser) {
  await apiRequest<unknown>(`/api/v1/users/${user.id}`, {
    method: "PUT",
    headers: authHeaders(token),
    body: JSON.stringify(editBody(user)),
  });
}

export async function createPlantUser(token: string, user: PlantUser) {
  return apiRequest<PlantUser>("/api/v1/users", {
    method: "POST",
    headers: authHeaders(token),
    body: JSON.stringify(editBody(user)),
  });
}

export async function setPlantRoles(token: string, userId: string, roles: string[], pin: string) {
  await apiRequest<unknown>(`/api/v1/users/${userId}/roles`, {
    method: "PUT",
    headers: authHeaders(token),
    body: JSON.stringify({ roles, pin, deviceId: null }),
  });
}

export async function addPlantQualification(token: string, userId: string, qualification: string) {
  await apiRequest<unknown>(`/api/v1/users/${userId}/qualifications`, {
    method: "POST",
    headers: authHeaders(token),
    body: JSON.stringify({ qualification }),
  });
}

export async function plantPinAction(token: string, userId: string, action: "require-change" | "reset-enrollment" | "unlock", pin: string) {
  await apiRequest<unknown>(`/api/v1/users/${userId}/pin/${action}`, {
    method: "POST",
    headers: authHeaders(token),
    body: JSON.stringify({ pin, deviceId: null, reason: action }),
  });
}

export async function setPlantEnabled(token: string, userId: string, enabled: boolean, pin: string) {
  await apiRequest<unknown>(`/api/v1/users/${userId}/enabled`, {
    method: "POST",
    headers: authHeaders(token),
    body: JSON.stringify({ enabled, pin, deviceId: null }),
  });
}

export async function listPlantPermits(status?: string) {
  const suffix = status ? `?status=${encodeURIComponent(status)}` : "";
  return apiRequest<PlantPermit[]>(`/api/v1/permits${suffix}`);
}

export async function getPlantPermit(id: string) {
  return apiRequest<PlantPermit>(`/api/v1/permits/${id}`);
}

export async function submitPlantPermit(token: string, id: string) {
  await apiRequest<unknown>(`/api/v1/permits/${id}/submit`, {
    method: "POST",
    headers: authHeaders(token),
    body: JSON.stringify({ deviceId: null }),
  });
}

export async function returnPlantPermitForCorrection(token: string, id: string, revision: number) {
  await apiRequest<unknown>(`/api/v1/permits/${id}/return-for-correction`, {
    method: "POST",
    headers: authHeaders(token),
    body: JSON.stringify({ revision, deviceId: null }),
  });
}

export async function withdrawPlantAuthorization(token: string, id: string, pin: string, revision: number, reason: string, comments: string) {
  await apiRequest<unknown>(`/api/v1/permits/${id}/withdraw-authorization`, {
    method: "POST",
    headers: authHeaders(token),
    body: JSON.stringify({ pin, revision, reason, comments: comments.trim() || null, deviceId: null }),
  });
}

export async function assignEquipmentOwner(token: string, id: string, assigneeId: string) {
  await apiRequest<unknown>(`/api/v1/permits/${id}/equipment-owner`, {
    method: "POST",
    headers: authHeaders(token),
    body: JSON.stringify({ assigneeId }),
  });
}

export async function acknowledgeShiftSupervisor(
  token: string,
  id: string,
  revision: number,
  options: { pin?: string | null; confirmationMethod?: string | null; claimedSignerUserId?: string | null } = {},
) {
  await apiRequest<unknown>(`/api/v1/permits/${id}/shift-supervisor/acknowledge`, {
    method: "POST",
    headers: authHeaders(token),
    body: JSON.stringify({
      pin: options.pin ?? null,
      confirmationMethod: options.confirmationMethod ?? null,
      claimedSignerUserId: options.claimedSignerUserId ?? null,
      revision,
      deviceId: null,
    }),
  });
}

export async function recordManualSignOff(
  token: string,
  id: string,
  revision: number,
  role: string,
  signatureStrokes: string,
  claimedSignerUserId?: string | null,
) {
  await apiRequest<unknown>(`/api/v1/permits/${id}/sign-off`, {
    method: "POST",
    headers: authHeaders(token),
    body: JSON.stringify({
      role,
      signatureStrokes,
      claimedSignerUserId: claimedSignerUserId ?? null,
      revision,
      deviceId: null,
    }),
  });
}

export async function acknowledgeEquipment(
  token: string,
  id: string,
  revision: number,
  options: { pin?: string | null; confirmationMethod?: string | null } = {},
) {
  await apiRequest<unknown>(`/api/v1/permits/${id}/equipment-owner/acknowledge`, {
    method: "POST",
    headers: authHeaders(token),
    body: JSON.stringify({
      pin: options.pin ?? null,
      confirmationMethod: options.confirmationMethod ?? null,
      revision,
      deviceId: null,
    }),
  });
}

export async function assignPermitReceiver(token: string, id: string, assigneeId: string) {
  await apiRequest<unknown>(`/api/v1/permits/${id}/permit-receiver`, {
    method: "POST",
    headers: authHeaders(token),
    body: JSON.stringify({ assigneeId }),
  });
}

export async function assignSupervisorOnDuty(token: string, id: string, assigneeId: string) {
  await apiRequest<unknown>(`/api/v1/permits/${id}/supervisor-on-duty`, {
    method: "POST",
    headers: authHeaders(token),
    body: JSON.stringify({ assigneeId }),
  });
}

export async function acknowledgeSpecialty(
  token: string,
  id: string,
  qualification: string,
  revision: number,
  options: { pin?: string | null; confirmationMethod?: string | null } = {},
) {
  await apiRequest<unknown>(`/api/v1/permits/${id}/specialty/acknowledge`, {
    method: "POST",
    headers: authHeaders(token),
    body: JSON.stringify({
      qualification,
      pin: options.pin ?? null,
      confirmationMethod: options.confirmationMethod ?? null,
      revision,
      deviceId: null,
    }),
  });
}

export async function signPlantCloseout(
  token: string,
  id: string,
  role: string,
  revision: number,
  options: { pin?: string | null; confirmationMethod?: string | null } = {},
) {
  await apiRequest<unknown>(`/api/v1/permits/${id}/closeout/sign`, {
    method: "POST",
    headers: authHeaders(token),
    body: JSON.stringify({
      role,
      pin: options.pin ?? null,
      confirmationMethod: options.confirmationMethod ?? null,
      revision,
      deviceId: null,
    }),
  });
}

export async function copyPlantPermit(token: string, id: string) {
  return apiRequest<{ permitId: string }>(`/api/v1/permits/${id}/copy`, {
    method: "POST",
    headers: authHeaders(token),
    body: JSON.stringify({}),
  });
}

export async function closePlantPermit(
  token: string,
  id: string,
  checklist: { code: string; completed: boolean; notApplicable: boolean }[],
  notes: string,
  revision: number,
  options: { pin?: string | null; confirmationMethod?: string | null } = {},
) {
  await apiRequest<unknown>(`/api/v1/permits/${id}/close`, {
    method: "POST",
    headers: authHeaders(token),
    body: JSON.stringify({
      checklist,
      notes,
      pin: options.pin ?? null,
      confirmationMethod: options.confirmationMethod ?? null,
      revision,
      deviceId: null,
    }),
  });
}

export async function actOnPlantPermit(
  token: string,
  id: string,
  action: "authorize" | "accept" | "activate" | "issue" | "suspend" | "review" | "reauthorize",
  revision: number,
  options: {
    pin?: string | null;
    confirmationMethod?: string | null;
    actingRole?: string;
    reason?: string;
  } = {},
) {
  const pin = options.pin ?? null;
  const confirmationMethod = options.confirmationMethod ?? null;
  await apiRequest<unknown>(`/api/v1/permits/${id}/${action}`, {
    method: "POST",
    headers: authHeaders(token),
    body: JSON.stringify(
      action === "suspend"
        ? { reason: options.reason ?? "", pin, confirmationMethod, revision, deviceId: null }
        : action === "activate" || action === "authorize"
          ? { pin: pin ?? "", revision, actingRole: options.actingRole ?? null, deviceId: null }
          : { pin, confirmationMethod, revision, actingRole: options.actingRole ?? null, deviceId: null },
    ),
  });
}

export function pinMessage(error: unknown): string {
  const code = error instanceof ApiError ? error.code : "";
  switch (code) {
    case "pin-minimum-age":
      return "Your Permit Control PIN cannot be changed again yet.";
    case "pin-locked":
      return "PIN verification is temporarily locked. Try again later or contact a Permit Control administrator.";
    case "pin-not-accepted":
      return "The PIN was not accepted.";
    case "pin-too-weak":
      return "That PIN is not allowed.";
    case "pin-format-invalid":
      return "A Permit Control PIN is exactly 6 digits.";
    case "pin-confirmation-mismatch":
      return "The PIN confirmation does not match.";
    case "pin-reuse-not-allowed":
      return "That PIN was used recently. Choose a different PIN.";
    case "pin-change-required":
      return "Change your Permit Control PIN before this action.";
    case "pin-not-enrolled":
      return "Create your Permit Control PIN before this action.";
    case "self-authorization-denied":
      return "You cannot authorize a permit you created or submitted.";
    case "specialty-incomplete":
      return "A required qualification is still missing.";
    case "capability-required":
      return "Your Permit Control roles do not allow this action.";
    case "classification-activity-protected":
      return "This work activity drives permit classification. Disable it only through a reviewed configuration change that keeps the required modules available.";
    case "catalog-duplicate-code":
      return "That catalog already contains this code.";
    case "rule-catalog-missing":
      return "A rule references a catalog code that is not in the published catalogs.";
    case "rule-catalog-disabled":
      return "A required rule references a disabled or placeholder catalog value.";
    case "rule-cycle":
      return "These rules depend on each other in a circle.";
    case "rule-module-missing":
      return "A rule requires a module that is not available.";
    case "rule-field-missing":
    case "rule-target-disabled":
      return "A rule targets a field that is missing or disabled.";
    case "permit-incomplete":
    case "permit-not-ready":
      return "The permit is missing required preparation.";
    case "closeout-incomplete":
      return "Complete the closeout checklist before closing this Permit.";
    case "closeout-signoff-required":
      return "Equipment owner and permit receiver closeout sign-off are still required.";
    case "equipment-owner-required":
      return "Only the assigned equipment owner can confirm that sign-off.";
    case "equipment-owner-signoff-required":
      return "Equipment Owner sign-off required.";
    case "permit-receiver-signoff-required":
      return "Permit Receiver sign-off required.";
    case "specialty-signoff-required":
      return "Specialty personnel acknowledgement required.";
    case "permit-receiver-required":
      return "Only the assigned Permit Receiver can accept this Permit.";
    case "signer-mismatch":
      return "Sign-off must use the authenticated acting user.";
    case "pin-required":
      return "A Permit Control PIN is required for this action.";
    case "suspension-reason-required":
      return "Choose the abnormal condition. Overnight reuse is not a suspension reason.";
    case "review-not-waiting":
      return "This closed Permit is not waiting for administrative review.";
    case "lifecycle-conflict":
      return "This permit is not in the right status for that action.";
    case "reason-required":
      return "Select a reason for withdrawing authorization.";
    case "comments-required":
      return "Comments are required when the reason is Other.";
    case "comments-invalid":
      return "Comments are too long.";
    case "area-history-preserved":
      return "This area is already used by a permit. Its name stays with that history. You can disable it.";
    case "equipment-history-preserved":
    case "contractor-history-preserved":
      return "This catalog item is already used by a permit. Disable it instead of renaming the historical identity.";
    case "executable-content-rejected":
      return "That value cannot be stored. Administration accepts labels and controlled choices only.";
    case "form-version-locked":
      return "That field belongs to a published form version. Save it as the next version.";
    case "email-invalid":
      return "Enter a valid work email.";
    case "phone-invalid":
      return "Enter a valid phone number.";
    case "mobile-required":
      return "Add a mobile phone before choosing SMS.";
    case "email-required":
      return "Add a work email before choosing email notices.";
    case "preference-invalid":
      return "That notification choice is not available.";
    case "atmosphere-field-required":
      return "Enter the atmospheric monitoring statement for this Permit.";
    case "atmosphere-field-invalid":
      return "That atmospheric monitoring field is not part of this Permit.";
    case "atmosphere-value-invalid":
      return "Atmospheric monitoring text is too long.";
    default:
      return "Permit Control could not complete that action.";
  }
}

export function notifyPlantPermitsChanged() {
  window.dispatchEvent(new Event("plant-permits-changed"));
}

export function onPlantPermitsChanged(listener: () => void): () => void {
  window.addEventListener("plant-permits-changed", listener);
  return () => window.removeEventListener("plant-permits-changed", listener);
}

export function canPerform(user: PlantUser | null, role: string): boolean {
  if (!user) return false;
  if (user.roles.includes("SUPER_ADMIN")) return true;
  if (role === "CLOSED_PERMIT_REVIEWER" && user.roles.includes("SAFETY")) return true;
  return user.roles.includes(role);
}

export function permitFromPlant(record: PlantPermit): Permit {
  const status: PermitStatus = record.status === "ACTIVE" ? "active" : record.status === "SUSPENDED" ? "suspended" : record.status === "CLOSED" || record.status === "CANCELLED" ? "closed" : "pending";
  return {
    id: record.permitNumber || record.id,
    kind: kindFromServerPermitType(record.permitType),
    classifications: [record.permitType],
    status,
    sample: false,
    authority: "authoritative",
    serverPermitId: record.id,
    revision: String(record.revision).padStart(2, "0"),
    area: formatAreaLabel(record.areaName, record.otherAreaDescription) || record.areaName || "",
    equipment: record.equipmentTag ?? "",
    location: "",
    work: record.jobDescription,
    jobDescription: record.jobDescription,
    workOrder: record.workOrder,
    company: "",
    companyType: "",
    requester: record.approvals.find((item) => item.actingRole === "REQUESTER")?.displayName ?? "",
    requesterGroup: "",
    craft: record.approvals.find((item) => item.actingRole === "CRAFT_RECEIVER")?.displayName ?? "",
    shiftSupervisor: "",
    attendant: "",
    entrants: [],
    fireWatch: "",
    started: "",
    expires: "",
    issued: "",
    closed: "",
    issuedKey: "",
    year: 2026,
    isolation: { required: "—", plan: "—", lockBox: "—", zeroEnergy: "—", blinds: "—" },
    readings: [],
    hazards: record.hazards,
    ppe: record.ppe,
    precautions: record.controls,
    attachments: [],
    history: record.approvals.map((item) => ({ time: item.at ?? "", label: `${item.actingRole} ${item.displayName} ${item.permitUserCode}`, tone: "neutral" as const })),
    suspension: null,
    signoffs: [],
    conditions: record.modules.map((module) => ({ label: "Module", value: module.replaceAll("_", " ") })),
    plantRecord: {
      status: record.status,
      revision: record.revision,
      missing: record.missing,
      createdBy: record.createdBy ?? null,
      allowSelfAuthorization: record.allowSelfAuthorization ?? false,
      approvals: record.approvals,
      authorizationHistory: record.authorizationHistory ?? [],
      atmosphericRecorded: record.atmosphericRecorded === true,
      adminReviewState: record.adminReviewState ?? undefined,
      equipmentOwner: record.equipmentOwner ?? null,
      permitReceiver: record.permitReceiver ?? null,
      otherAreaDescription: record.otherAreaDescription ?? null,
      areaName: record.areaName ?? null,
      assignments: record.assignments ?? [],
      atmosphereFacts: record.atmosphereFacts ?? undefined,
    },
  };
}

function editBody(user: PlantUser) {
  return {
    displayName: user.displayName,
    windowsDomain: user.windowsDomain,
    windowsUsername: user.windowsUsername,
    personnelReference: user.personnelReference,
    personnelCode: user.personnelCode,
    jobTitle: user.jobTitle,
    department: user.department,
    enabled: user.enabled,
    roles: user.roles,
    email: user.email ?? "",
    mobilePhone: user.mobilePhone ?? "",
    alternatePhone: user.alternatePhone ?? "",
    updateContact: true,
  };
}
