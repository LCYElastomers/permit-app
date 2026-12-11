import { qualificationLabel } from "./permitDetailPresentation";
import { requiredModules } from "./lifecyclePrompt";
import { isOtherArea } from "./plantAreas";
import type { PermitDraft } from "../types";

export type ReadinessStatus = "COMPLETE" | "REQUIRED";
export type CorrectionMode = "scope" | "hazards" | "controls" | "ppe" | "atmosphere" | "person";
export type BlockingStage = "authorization" | "activation";

export interface ReadinessIssue {
  code: string;
  label: string;
  status: ReadinessStatus;
  detail: string;
  stage: BlockingStage;
  mode: CorrectionMode;
  targetSection: string;
  targetField?: string;
  qualification?: string;
  step: number;
}

interface ReadinessFacts {
  permitType: string;
  jobDescription: string;
  workOrder: string;
  areaName?: string;
  otherAreaDescription?: string;
  hazards: string[];
  controls: string[];
  ppe: string[];
  modules: string[];
  missing: string[];
  atmosphericRecorded?: boolean;
  atmosphereFacts?: { name: string; label: string; value: string }[];
  assignments: { qualification: string; displayName: string }[];
  status: string;
}

const PERSON_CODES = [
  "FIRE_WATCH",
  "GAS_TESTER",
  "ATTENDANT",
  "AUTHORIZED_ENTRANT",
  "COMPETENT_PERSON",
  "QUALIFIED_ELECTRICAL_WORKER",
  "SAFETY_WATCH",
] as const;

export function atmosphereFactsForType(permitType: string): { name: string; label: string }[] {
  if (permitType === "CONFINED_SPACE") {
    return [
      { name: "atmospheric", label: "Atmospheric testing" },
      { name: "continuous", label: "Continuous / periodic monitoring" },
    ];
  }
  if (permitType === "HOT_WORK") {
    return [
      { name: "initialTest", label: "Initial atmosphere test" },
      { name: "retests", label: "Periodic atmosphere retests" },
    ];
  }
  return [];
}

export function readinessTargetsForType(permitType: string): string[] {
  const codes = ["SCOPE", "WORK_ORDER", "HAZARDS", "CONTROLS", "PPE"];
  const modules = requiredModules(permitType);
  if (modules.includes("ATMOSPHERIC_MONITORING")) codes.push("ATMOSPHERIC_MONITORING");
  if (permitType === "HOT_WORK") codes.push("FIRE_WATCH");
  if (permitType === "HOT_WORK" || permitType === "CONFINED_SPACE") codes.push("GAS_TESTER");
  if (permitType === "CONFINED_SPACE") codes.push("ATTENDANT", "AUTHORIZED_ENTRANT");
  if (permitType === "EXCAVATION") codes.push("COMPETENT_PERSON");
  if (permitType === "LIVE_ELECTRICAL") codes.push("QUALIFIED_ELECTRICAL_WORKER");
  return codes;
}

export function buildReadinessIssues(facts: ReadinessFacts): ReadinessIssue[] {
  const modules = facts.modules.length > 0 ? facts.modules : requiredModules(facts.permitType);
  const atmosphereRequired = modules.includes("ATMOSPHERIC_MONITORING") || requiredModules(facts.permitType).includes("ATMOSPHERIC_MONITORING");
  const assigned = new Map(facts.assignments.map((item) => [item.qualification, item.displayName]));
  const missing = new Set(facts.missing);
  const otherAreaReady = !isOtherArea(facts.areaName) || Boolean((facts.otherAreaDescription ?? "").trim());
  const rows: ReadinessIssue[] = [
    issue("AREA", "Area", (facts.areaName ?? "").trim() ? "COMPLETE" : "REQUIRED", "authorization", "scope", "Area", "area", 0),
    issue("OTHER_AREA_DESCRIPTION", "Other Area Description", otherAreaReady ? "COMPLETE" : "REQUIRED", "authorization", "scope", "Specify Area", "specify-area", 0),
    issue("SCOPE", "Scope", facts.jobDescription.trim() ? "COMPLETE" : "REQUIRED", "authorization", "scope", "Scope", "description", 0),
    issue("WORK_ORDER", "Work order", facts.workOrder.trim() ? "COMPLETE" : "REQUIRED", "authorization", "scope", "Scope", "workOrder", 0),
    issue("HAZARDS", "Hazards", facts.hazards.length > 0 ? "COMPLETE" : "REQUIRED", "authorization", "hazards", "Hazards", undefined, 1),
    issue("CONTROLS", "Controls", facts.controls.length > 0 ? "COMPLETE" : "REQUIRED", "authorization", "controls", "Controls", undefined, 2),
    issue("PPE", "PPE", facts.ppe.length > 0 ? "COMPLETE" : "REQUIRED", "authorization", "ppe", "PPE", "ppe", 3),
  ];
  if (!isOtherArea(facts.areaName)) {
    const index = rows.findIndex((item) => item.code === "OTHER_AREA_DESCRIPTION");
    if (index >= 0) rows.splice(index, 1);
  }
  if (atmosphereRequired) {
    rows.push(atmosphereIssue(facts));
  }
  for (const code of readinessTargetsForType(facts.permitType).filter((item) => PERSON_CODES.includes(item as (typeof PERSON_CODES)[number]))) {
    const open = missing.has(code);
    const name = assigned.get(code)?.trim() ?? "";
    rows.push({
      ...issue(code, qualificationLabel(code), open ? "REQUIRED" : "COMPLETE", "activation", "person", qualificationLabel(code), undefined, 3),
      qualification: code,
      detail: open ? "REQUIRED" : name ? `${name} · COMPLETE` : "COMPLETE",
    });
  }
  for (const code of facts.missing) {
    if (rows.some((item) => item.code === code)) continue;
    if (!PERSON_CODES.includes(code as (typeof PERSON_CODES)[number])) continue;
    rows.push({
      ...issue(code, qualificationLabel(code), "REQUIRED", "activation", "person", qualificationLabel(code), undefined, 3),
      qualification: code,
      detail: "REQUIRED",
    });
  }
  return rows.filter((item) => facts.status !== "ACTIVE" || item.status === "REQUIRED" || item.status === "COMPLETE");
}

function atmosphereIssue(facts: ReadinessFacts): ReadinessIssue {
  const required = atmosphereFactsForType(facts.permitType);
  const recorded = facts.atmosphereFacts;
  if (!recorded) {
    const status = facts.atmosphericRecorded === false ? "REQUIRED" : "COMPLETE";
    return issue("ATMOSPHERIC_MONITORING", "Atmospheric Monitoring", status, "authorization", "atmosphere", "Atmospheric Monitoring", undefined, 3);
  }
  const missing = required.filter((item) => !recorded.some((fact) => fact.name === item.name && fact.value.trim().length > 0));
  const status = required.length > 0 && missing.length === 0 ? "COMPLETE" : "REQUIRED";
  const row = issue("ATMOSPHERIC_MONITORING", "Atmospheric Monitoring", status, "authorization", "atmosphere", "Atmospheric Monitoring", missing[0]?.name, 3);
  return { ...row, detail: status === "COMPLETE" ? "COMPLETE" : missing[0]?.label ?? "REQUIRED" };
}

function issue(
  code: string,
  label: string,
  status: ReadinessStatus,
  stage: BlockingStage,
  mode: CorrectionMode,
  section: string,
  field: string | undefined,
  step: number,
): ReadinessIssue {
  return {
    code,
    label,
    status,
    detail: status === "REQUIRED" ? "REQUIRED" : "COMPLETE",
    stage,
    mode,
    targetSection: section,
    targetField: field,
    step,
  };
}

export function readinessAttentionCount(issues: ReadinessIssue[]): number {
  return issues.filter((item) => item.status === "REQUIRED").length;
}

export function readinessAllowsAuthorization(issues: ReadinessIssue[]): boolean {
  return issues.filter((item) => item.stage === "authorization").every((item) => item.status === "COMPLETE");
}

export function readinessAllowsActivation(issues: ReadinessIssue[]): boolean {
  return issues.every((item) => item.status === "COMPLETE");
}

export function eligibleAssignees<T extends { enabled: boolean; qualifications: { qualificationType: string; enabled: boolean }[] }>(
  users: T[],
  qualification: string,
): T[] {
  return users.filter((user) => user.enabled && user.qualifications.some((item) => item.enabled && item.qualificationType === qualification));
}

export function readinessFromDraft(draft: PermitDraft): ReadinessIssue[] {
  const permitType = draft.kind === "hot-work"
    ? "HOT_WORK"
    : draft.kind === "confined-space"
      ? "CONFINED_SPACE"
      : draft.kind === "opening-blinding"
        ? "OPENING_BLINDING"
        : draft.kind === "live-electrical"
          ? "LIVE_ELECTRICAL"
          : draft.kind === "excavation"
            ? "EXCAVATION"
            : "GENERAL_WORK";
  const ppe = `${draft.fields.ppe ?? ""} ${draft.fields.electricalPpe ?? ""}`.trim();
  const atmosphereFacts = atmosphereFactsForType(permitType).map((item) => ({
    ...item,
    value: (draft.fields[item.name] ?? "").trim(),
  }));
  return buildReadinessIssues({
    permitType,
    jobDescription: draft.description,
    workOrder: draft.workOrder,
    areaName: draft.area,
    otherAreaDescription: draft.otherAreaDescription,
    hazards: draft.hazards,
    controls: draft.controls,
    ppe: ppe ? ppe.split(",").map((item) => item.trim()).filter(Boolean) : [],
    modules: requiredModules(permitType),
    missing: [],
    atmosphericRecorded: atmosphereFacts.length === 0 ? undefined : atmosphereFacts.every((item) => item.value.length > 0),
    atmosphereFacts,
    assignments: [],
    status: draft.lifecycleStatus || "DRAFT",
  });
}
