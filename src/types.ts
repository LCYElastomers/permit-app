export type PermitKind =
  | "general"
  | "hot-work"
  | "confined-space"
  | "opening-blinding"
  | "excavation"
  | "live-electrical";

export type PermitAuthority = "authoritative" | "sample";

export type PermitStatus =
  | "active"
  | "pending"
  | "suspended"
  | "closed"
  | "expired";

export type Screen =
  | "command"
  | "active"
  | "pending"
  | "suspended"
  | "new"
  | "drafts"
  | "archive"
  | "templates"
  | "contractors"
  | "equipment"
  | "users"
  | "administration"
  | "profile"
  | "detail";

export type ListScreen = Exclude<Screen, "detail">;

export interface GasReading {
  time: string;
  o2: string;
  lel: string;
  co: string;
  result: "PASS" | "FAIL";
}

export interface TimelineEvent {
  time: string;
  label: string;
  tone: "neutral" | "alert" | "ok";
}

export interface Signoff {
  role: string;
  name: string;
  state: "signed" | "outstanding";
  time: string;
}

export interface Attachment {
  name: string;
  note: string;
}

export interface Condition {
  label: string;
  value: string;
}

export interface Permit {
  id: string;
  kind: PermitKind;
  /** Classification codes for archive MATCH_ANY / MATCH_ALL (legacy falls back to kind). */
  classifications?: string[];
  status: PermitStatus;
  revision: string;
  area: string;
  areaId?: string;
  equipment: string;
  location: string;
  work: string;
  jobDescription: string;
  workOrder: string;
  company: string;
  companyType: string;
  requester: string;
  requesterGroup: string;
  craft: string;
  shiftSupervisor: string;
  attendant: string;
  entrants: string[];
  fireWatch: string;
  started: string;
  expires: string;
  issued: string;
  closed: string;
  issuedKey: string;
  year: number;
  isolation: {
    required: string;
    plan: string;
    lockBox: string;
    zeroEnergy: string;
    blinds: string;
  };
  readings: GasReading[];
  hazards: string[];
  ppe: string[];
  precautions: string[];
  attachments: Attachment[];
  history: TimelineEvent[];
  suspension: {
    time: string;
    reason: string;
    by: string;
    previous: string;
  } | null;
  signoffs: Signoff[];
  conditions: Condition[];
  serverPermitId?: string | null;
  authority?: PermitAuthority;
  lifecycleStatus?: string;
  sample?: boolean;
  plantRecord?: {
    status: string;
    revision: number;
    missing: string[];
    createdBy?: string | null;
    allowSelfAuthorization?: boolean;
    approvals: { actingRole: string; displayName: string; permitUserCode: string; jobTitle: string | null; at: string | null; decision?: string | null; revision?: number | null; userId?: string | null }[];
    authorizationHistory?: { revision: number; action: string; displayName: string; at: string | null; permitUserCode: string | null; userId: string | null; reason?: string | null }[];
    adminReviewState?: string;
    equipmentOwner?: string | null;
    permitReceiver?: string | null;
    otherAreaDescription?: string | null;
    areaName?: string | null;
    atmosphericRecorded?: boolean;
    assignments?: { qualification: string; displayName: string }[];
    atmosphereFacts?: { name: string; label: string; value: string }[];
  };
}

export interface PermitDraft {
  id: string;
  code: string;
  kind: PermitKind;
  /** Stable work activity codes driving classification (working_state v3). */
  activities: string[];
  step: number;
  area: string;
  areaId: string;
  otherAreaDescription: string;
  place: string;
  workOrder: string;
  description: string;
  companyType: "LCY" | "Contractor";
  company: string;
  requester: string;
  craft: string;
  plannedStart: string;
  plannedEnd: string;
  hazards: string[];
  controls: string[];
  fields: Record<string, string>;
  names: Record<string, string>;
  signatures: Record<string, { name: string; time: string; strokes?: string; facilitator?: string; method?: string; revision?: number; responsibility?: string }>;
  /** Specialty answers retained when a classification becomes inactive. */
  retainedModuleState: Record<string, Record<string, string>>;
  updated: string;
  permitNumber: string | null;
  outboxStatus: string;
  lifecycleStatus?: string;
  currentRevision?: number;
  sourceWorkingState?: {
    version: number;
    [key: string]: unknown;
  };
  preserveWorkingState?: boolean;
}

export interface PermitTemplate {
  id: string;
  name: string;
  kind: PermitKind;
  revision: string;
  owner: string;
  updated: string;
  summary: string;
  hazards: string[];
  controls: string[];
}

export interface Contractor {
  id: string;
  name: string;
  service: string;
  contact: string;
  phone: string;
  insurance: string;
  orientation: string;
  status: "approved" | "hold";
}

export interface Asset {
  id: string;
  name: string;
  area: string;
  service: string;
  isolation: string;
  status: "in-service" | "isolated" | "out-of-service";
}
