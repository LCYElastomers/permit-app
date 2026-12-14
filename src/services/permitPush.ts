import { ApiError, ApiTransportError, permitApiBaseUrl } from "../lib/api/client";
import { API_TIMEOUT_MS } from "../lib/api/config";
import { syncMayStart, type PlantLink } from "../lib/connectivity";
import {
  restoredModuleState,
  type AnyPermitWorkingState,
  type GeneralWorkWorkingState,
  type PermitWorkingState,
} from "./generalWorkDraft";
import { notifyPlantPermitsChanged } from "./plantDirectory";
import { invokeCommand, localStorageUnavailable, notifyLocalStoreChanged } from "./localStore";

export interface PushableDraft {
  id: string;
  areaId: string | null;
  areaName: string;
  equipmentTag: string;
  workOrder: string;
  jobDescription: string;
  companyType: string;
  companyName: string;
  requester: string;
  craft: string;
  plannedStart: string | null;
  expiresAt: string | null;
  permitType?: string;
  workingState: AnyPermitWorkingState | GeneralWorkWorkingState | PermitWorkingState;
}

export interface PushablePermitCreate {
  outboxId: string;
  eventId: string;
  occurredAt: string;
  permitRevision: number;
  draft: PushableDraft;
}

export interface PushablePermitSubmission {
  outboxId: string;
  eventId: string;
  permitId: string;
  occurredAt: string;
  permitRevision: number;
  userId: string | null;
  deviceId: string | null;
}

export type PushStep = "idle" | "synced" | "deferred" | "attention" | "stopped" | "storage-failed";

const RETRYABLE_REJECTION = new Set(["permit-not-ready"]);

const PERMIT_NUMBER = /^PTW-\d{4}-\d{5,}$/;
const ERROR_CODE = /^[a-z0-9-]{1,40}$/;

const FIELD_MODULES: Record<string, string> = {
  heightControls: "WORKING_AT_HEIGHT",
  loto: "LOTO_ISOLATION",
  lockBox: "LOTO_ISOLATION",
  energyIsolation: "LOTO_ISOLATION",
  zeroEnergy: "LOTO_ISOLATION",
  blinds: "LOTO_ISOLATION",
  initialTest: "ATMOSPHERIC_MONITORING",
  retests: "ATMOSPHERIC_MONITORING",
  atmospheric: "ATMOSPHERIC_MONITORING",
  continuous: "ATMOSPHERIC_MONITORING",
  hotWorkEquipment: "HOT_WORK",
  areaPrep: "HOT_WORK",
  combustibleClearance: "HOT_WORK",
  ignitionControls: "HOT_WORK",
  extinguishing: "HOT_WORK",
  fireWatch: "FIRE_WATCH",
  postFireWatch: "FIRE_WATCH",
  vesselId: "CONFINED_SPACE",
  entrant: "CONFINED_SPACE",
  attendant: "CONFINED_SPACE",
  rescue: "RESCUE",
  hotWorkInside: "HOT_WORK",
  depth: "EXCAVATION",
  digLocation: "EXCAVATION",
  competentPerson: "EXCAVATION",
  soil: "EXCAVATION",
  previousService: "OPENING_BLINDING",
  blinded: "OPENING_BLINDING",
  voltage: "LIVE_ELECTRICAL",
  ppe: "PPE",
};

export function generalWorkPushBody(item: PushablePermitCreate, eventType = "PERMIT_CREATED") {
  const restored = restoredModuleState(item.draft.workingState);
  const fields = restored.fields ?? {};
  const working = item.draft.workingState;
  const permitType = item.draft.permitType
    ?? (working.version === 3
      ? working.primaryClassification ?? working.permitType ?? "GENERAL_WORK"
      : working.version === 2
        ? working.permitType
        : "GENERAL_WORK");
  const exclusions: Record<string, string> = {};
  for (const key of ["excludeOpening", "excludeContainment", "excludeEntry", "excludeIsolation", "excludeHotWork"]) {
    if (fields[key]) exclusions[key] = fields[key];
  }
  const ppe = [fields.ppe, fields.electricalPpe].flatMap((item) => {
    const label = item?.trim();
    return label ? [label] : [];
  });
  const otherAreaDescription = working.version === 2 || working.version === 3
    ? working.otherAreaDescription ?? ""
    : "";
  const classifications = working.version === 3
    ? working.classifications.map((row) => ({
      code: row.code,
      displayOrder: row.displayOrder,
    }))
    : [{ code: permitType, displayOrder: 0 }];
  const activities = working.version === 3 && Array.isArray(working.activities)
    ? working.activities.filter((value): value is string => typeof value === "string")
    : [];
  return {
    events: [
      {
        id: item.eventId,
        permitId: item.draft.id,
        permitRevision: item.permitRevision,
        eventType,
        occurredAt: item.occurredAt,
        userId: null,
        deviceId: null,
        permit: {
          permitType,
          classifications,
          activities,
          areaId: item.draft.areaId,
          areaName: item.draft.areaName,
          otherAreaDescription,
          equipmentTag: item.draft.equipmentTag,
          workOrder: item.draft.workOrder,
          jobDescription: item.draft.jobDescription,
          companyType: item.draft.companyType === "LCY" ? "LCY" : "CONTRACTOR",
          companyName: item.draft.companyName,
          requester: item.draft.requester,
          craft: item.draft.craft,
          plannedStartClock: item.draft.plannedStart,
          plannedExpirationClock: item.draft.expiresAt,
          hazards: restored.hazards,
          controls: restored.controls,
          ppe,
          taskType: fields.taskType ?? "",
          equipmentSystem: fields.equipmentSystem ?? "",
          serviceProcess: fields.serviceProcess ?? "",
          materialInService: fields.materialInService ?? "",
          materialsBeingUsed: fields.MATERIALS ?? fields.materialsBeingUsed ?? "",
          coordination: fields.coordination ?? "",
          heightControls: fields.heightControls ?? "",
          exclusions,
          moduleFacts: Object.entries(fields)
            .filter(([, value]) => value.trim().length > 0)
            .map(([name, value]) => ({ module: FIELD_MODULES[name] ?? "CORE", name, value })),
        },
      },
    ],
  };
}

export function readAcknowledgement(
  body: unknown,
  expected: { eventId: string; permitId: string },
): { permitNumber: string; result: "accepted" | "duplicate" } | null {
  if (!body || typeof body !== "object" || !("acknowledgements" in body)) return null;
  const rows = (body as { acknowledgements: unknown }).acknowledgements;
  if (!Array.isArray(rows) || rows.length !== 1) return null;
  const row = rows[0];
  if (!row || typeof row !== "object") return null;
  const ack = row as { eventId?: unknown; permitId?: unknown; permitNumber?: unknown; result?: unknown };
  if (ack.eventId !== expected.eventId || ack.permitId !== expected.permitId) return null;
  if (ack.result !== "accepted" && ack.result !== "duplicate") return null;
  if (typeof ack.permitNumber !== "string" || !PERMIT_NUMBER.test(ack.permitNumber)) return null;
  return { permitNumber: ack.permitNumber, result: ack.result };
}

export function rejectionCode(body: unknown): string {
  if (!body || typeof body !== "object" || !("error" in body)) return "rejected";
  const value = (body as { error: unknown }).error;
  return typeof value === "string" && ERROR_CODE.test(value) ? value : "rejected";
}

export function permitSubmissionBody(item: PushablePermitSubmission) {
  return {
    events: [
      {
        id: item.eventId,
        permitId: item.permitId,
        permitRevision: item.permitRevision,
        eventType: "PERMIT_SUBMITTED",
        occurredAt: item.occurredAt,
        userId: item.userId,
        deviceId: item.deviceId,
      },
    ],
  };
}

export async function pushGeneralWorkCreates(input: {
  link: () => PlantLink;
  signal: AbortSignal;
  list?: () => Promise<PushablePermitCreate[]>;
  send?: (body: unknown, signal: AbortSignal) => Promise<{ status: number; body: unknown }>;
  acknowledge?: (item: PushablePermitCreate, permitNumber: string) => Promise<void>;
  attention?: (outboxId: string, code: string) => Promise<void>;
  defer?: (outboxId: string) => Promise<void>;
  onProgress?: (index: number, total: number) => void;
}): Promise<PushStep> {
  if (!syncMayStart(input.link()) || input.signal.aborted) return "stopped";
  const list = input.list ?? listPushablePermitCreates;
  const send = input.send ?? postPermitPush;
  const acknowledge = input.acknowledge ?? acknowledgePermitCreated;
  const attention = input.attention ?? markOutboxAttention;
  const defer = input.defer ?? notePushDeferred;
  let items: PushablePermitCreate[];
  try {
    items = await list();
  } catch (error) {
    return pushStorage(error);
  }
  if (items.length === 0) return "idle";
  let synced = false;
  let needsAttention = false;
  for (const [index, item] of items.entries()) {
    input.onProgress?.(index + 1, items.length);
    if (!syncMayStart(input.link()) || input.signal.aborted) return synced ? "synced" : "stopped";
    let response: { status: number; body: unknown };
    try {
      response = await send(generalWorkPushBody(item), input.signal);
    } catch (error) {
      if (input.signal.aborted) return synced ? "synced" : "stopped";
      if (isTransient(error)) {
        try {
          await defer(item.outboxId);
        } catch (error) {
          return pushStorage(error);
        }
        return "deferred";
      }
      return pushStorage(error);
    }
    if (response.status === 400 || response.status === 409) {
      try {
        await attention(item.outboxId, rejectionCode(response.body));
      } catch (error) {
        return pushStorage(error);
      }
      needsAttention = true;
      continue;
    }
    if (response.status === 502 || response.status === 503 || response.status === 504) {
      try {
        await defer(item.outboxId);
      } catch (error) {
        return pushStorage(error);
      }
      return "deferred";
    }
    const ack = response.status === 200 ? readAcknowledgement(response.body, { eventId: item.eventId, permitId: item.draft.id }) : null;
    if (!ack) {
      try {
        await defer(item.outboxId);
      } catch (error) {
        return pushStorage(error);
      }
      return "deferred";
    }
    try {
      await acknowledge(item, ack.permitNumber);
      synced = true;
    } catch (error) {
      return pushStorage(error);
    }
  }
  if (synced) return "synced";
  if (needsAttention) return "attention";
  return "idle";
}

export async function pushPermitSubmissions(input: {
  link: () => PlantLink;
  signal: AbortSignal;
  list?: () => Promise<PushablePermitSubmission[]>;
  send?: (body: unknown, signal: AbortSignal) => Promise<{ status: number; body: unknown }>;
  acknowledge?: (item: PushablePermitSubmission, permitNumber: string) => Promise<void>;
  attention?: (outboxId: string, code: string) => Promise<void>;
  defer?: (outboxId: string) => Promise<void>;
  onProgress?: (index: number, total: number) => void;
}): Promise<PushStep> {
  if (!syncMayStart(input.link()) || input.signal.aborted) return "stopped";
  const list = input.list ?? listPushablePermitSubmissions;
  const send = input.send ?? postPermitPush;
  const acknowledge = input.acknowledge ?? acknowledgePermitSubmitted;
  const attention = input.attention ?? markOutboxAttention;
  const defer = input.defer ?? notePushDeferred;
  let items: PushablePermitSubmission[];
  try {
    items = await list();
  } catch (error) {
    return pushStorage(error);
  }
  if (items.length === 0) return "idle";
  let synced = false;
  let needsAttention = false;
  for (const [index, item] of items.entries()) {
    input.onProgress?.(index + 1, items.length);
    if (!syncMayStart(input.link()) || input.signal.aborted) return synced ? "synced" : "stopped";
    let response: { status: number; body: unknown };
    try {
      response = await send(permitSubmissionBody(item), input.signal);
    } catch (error) {
      if (input.signal.aborted || !syncMayStart(input.link())) return synced ? "synced" : "stopped";
      if (isTransient(error)) {
        try {
          await defer(item.outboxId);
        } catch (error) {
          return pushStorage(error);
        }
        return "deferred";
      }
      return pushStorage(error);
    }
    if (!syncMayStart(input.link()) || input.signal.aborted) return synced ? "synced" : "stopped";
    const code = rejectionCode(response.body);
    if ((response.status === 400 || response.status === 409) && RETRYABLE_REJECTION.has(code)) {
      try {
        await defer(item.outboxId);
      } catch (error) {
        return pushStorage(error);
      }
      return "deferred";
    }
    if (response.status === 400 || response.status === 409) {
      try {
        await attention(item.outboxId, code);
      } catch (error) {
        return pushStorage(error);
      }
      needsAttention = true;
      continue;
    }
    if (response.status === 502 || response.status === 503 || response.status === 504) {
      try {
        await defer(item.outboxId);
      } catch (error) {
        return pushStorage(error);
      }
      return "deferred";
    }
    const ack = response.status === 200 ? readAcknowledgement(response.body, { eventId: item.eventId, permitId: item.permitId }) : null;
    if (!ack) {
      try {
        await defer(item.outboxId);
      } catch (error) {
        return pushStorage(error);
      }
      return "deferred";
    }
    try {
      await acknowledge(item, ack.permitNumber);
      synced = true;
    } catch (error) {
      return pushStorage(error);
    }
  }
  if (synced) return "synced";
  if (needsAttention) return "attention";
  return "idle";
}

export async function pushPermitRevisions(input: {
  link: () => PlantLink;
  signal: AbortSignal;
  list?: () => Promise<PushablePermitCreate[]>;
  send?: (body: unknown, signal: AbortSignal) => Promise<{ status: number; body: unknown }>;
  acknowledge?: (item: PushablePermitCreate, permitNumber: string) => Promise<void>;
  attention?: (outboxId: string, code: string) => Promise<void>;
  defer?: (outboxId: string) => Promise<void>;
  onProgress?: (index: number, total: number) => void;
}): Promise<PushStep> {
  if (!syncMayStart(input.link()) || input.signal.aborted) return "stopped";
  const list = input.list ?? listPushablePermitRevisions;
  const send = input.send ?? postPermitPush;
  const acknowledge = input.acknowledge ?? acknowledgePermitRevised;
  const attention = input.attention ?? markOutboxAttention;
  const defer = input.defer ?? notePushDeferred;
  let items: PushablePermitCreate[];
  try {
    items = await list();
  } catch (error) {
    return pushStorage(error);
  }
  if (items.length === 0) return "idle";
  let synced = false;
  let needsAttention = false;
  for (const [index, item] of items.entries()) {
    input.onProgress?.(index + 1, items.length);
    if (!syncMayStart(input.link()) || input.signal.aborted) return synced ? "synced" : "stopped";
    let response: { status: number; body: unknown };
    try {
      response = await send(generalWorkPushBody(item, "PERMIT_REVISED"), input.signal);
    } catch (error) {
      if (input.signal.aborted || !syncMayStart(input.link())) return synced ? "synced" : "stopped";
      if (isTransient(error)) {
        try {
          await defer(item.outboxId);
        } catch (error) {
          return pushStorage(error);
        }
        return "deferred";
      }
      return pushStorage(error);
    }
    if (!syncMayStart(input.link()) || input.signal.aborted) return synced ? "synced" : "stopped";
    const code = rejectionCode(response.body);
    if ((response.status === 400 || response.status === 409) && RETRYABLE_REJECTION.has(code)) {
      try {
        await defer(item.outboxId);
      } catch (error) {
        return pushStorage(error);
      }
      return "deferred";
    }
    if (response.status === 400 || response.status === 409) {
      try {
        await attention(item.outboxId, code);
      } catch (error) {
        return pushStorage(error);
      }
      needsAttention = true;
      continue;
    }
    if (response.status === 502 || response.status === 503 || response.status === 504) {
      try {
        await defer(item.outboxId);
      } catch (error) {
        return pushStorage(error);
      }
      return "deferred";
    }
    if (!response.status.toString().startsWith("2")) {
      try {
        await defer(item.outboxId);
      } catch (error) {
        return pushStorage(error);
      }
      return "deferred";
    }
    const ack = readAcknowledgement(response.body, { eventId: item.eventId, permitId: item.draft.id });
    if (!ack) {
      try {
        await attention(item.outboxId, "rejected");
      } catch (error) {
        return pushStorage(error);
      }
      needsAttention = true;
      continue;
    }
    try {
      await acknowledge(item, ack.permitNumber);
      synced = true;
    } catch (error) {
      return pushStorage(error);
    }
  }
  if (synced) return "synced";
  if (needsAttention) return "attention";
  return "idle";
}

function pushStorage(error: unknown): PushStep {
  return localStorageUnavailable(error) ? "storage-failed" : "deferred";
}

function isTransient(error: unknown): boolean {
  return error instanceof ApiTransportError || (error instanceof ApiError && [502, 503, 504].includes(error.status));
}

async function listPushablePermitCreates(): Promise<PushablePermitCreate[]> {
  return invokeCommand<PushablePermitCreate[]>("list_pushable_permit_creates");
}

async function listPushablePermitSubmissions(): Promise<PushablePermitSubmission[]> {
  return invokeCommand<PushablePermitSubmission[]>("list_pushable_permit_submissions");
}

async function listPushablePermitRevisions(): Promise<PushablePermitCreate[]> {
  return invokeCommand<PushablePermitCreate[]>("list_pushable_permit_revisions");
}

async function postPermitPush(body: unknown, signal: AbortSignal): Promise<{ status: number; body: unknown }> {
  const timeout = AbortSignal.timeout(API_TIMEOUT_MS);
  const combined = AbortSignal.any([signal, timeout]);
  let response: Response;
  try {
    response = await fetch(`${permitApiBaseUrl}/api/v1/sync/push`, {
      method: "POST",
      body: JSON.stringify(body),
      signal: combined,
      headers: { Accept: "application/json", "Content-Type": "application/json" },
    });
  } catch (error) {
    if (signal.aborted) throw error;
    if (error instanceof DOMException && (error.name === "TimeoutError" || error.name === "AbortError")) {
      throw new ApiTransportError("timeout");
    }
    throw new ApiTransportError("offline");
  }
  const payload = await response.json().catch(() => ({}));
  if (response.ok || response.status === 400 || response.status === 409 || response.status === 502 || response.status === 503 || response.status === 504) {
    return { status: response.status, body: payload };
  }
  throw new ApiError(response.status);
}

async function acknowledgePermitCreated(item: PushablePermitCreate, permitNumber: string): Promise<void> {
  await invokeCommand("acknowledge_permit_created", {
    outboxId: item.outboxId,
    eventId: item.eventId,
    permitId: item.draft.id,
    permitNumber,
  });
  notifyLocalStoreChanged();
  notifyPlantPermitsChanged();
}

async function acknowledgePermitRevised(item: PushablePermitCreate, permitNumber: string): Promise<void> {
  await invokeCommand("acknowledge_permit_revised", {
    outboxId: item.outboxId,
    eventId: item.eventId,
    permitId: item.draft.id,
    permitNumber,
  });
  notifyLocalStoreChanged();
  notifyPlantPermitsChanged();
}

async function acknowledgePermitSubmitted(item: PushablePermitSubmission, permitNumber: string): Promise<void> {
  await invokeCommand("acknowledge_permit_submitted", {
    outboxId: item.outboxId,
    eventId: item.eventId,
    permitId: item.permitId,
    permitNumber,
  });
  notifyLocalStoreChanged();
  notifyPlantPermitsChanged();
}

async function markOutboxAttention(outboxId: string, errorCode: string): Promise<void> {
  await invokeCommand("mark_outbox_attention", { outboxId, errorCode });
  notifyLocalStoreChanged();
}

async function notePushDeferred(outboxId: string): Promise<void> {
  await invokeCommand("note_push_deferred", { outboxId });
  notifyLocalStoreChanged();
}
