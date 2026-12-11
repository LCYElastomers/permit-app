import { readFileSync } from "node:fs";
import { describe, expect, it } from "vitest";
import { buildReadinessIssues, eligibleAssignees, readinessAllowsActivation, readinessAllowsAuthorization, readinessFromDraft, readinessTargetsForType } from "../src/services/readinessIssues";
import { emptyDraft } from "../src/workflow";

const source = (path: string) => readFileSync(new URL(path, import.meta.url), "utf8");

describe("actionable readiness", () => {
  it("routes every blocker to one correction target", () => {
    const issues = buildReadinessIssues({
      permitType: "CONFINED_SPACE",
      jobDescription: "",
      workOrder: "WO-1",
      hazards: ["fall"],
      controls: ["barricade"],
      ppe: [],
      modules: [],
      missing: ["ATTENDANT", "GAS_TESTER"],
      atmosphericRecorded: false,
      assignments: [{ qualification: "AUTHORIZED_ENTRANT", displayName: "Chris Jones" }],
      status: "AUTHORIZED",
    });
    expect(issues.find((item) => item.code === "PPE")).toMatchObject({ mode: "ppe", targetSection: "PPE", status: "REQUIRED" });
    expect(issues.find((item) => item.code === "SCOPE")).toMatchObject({ mode: "scope", targetField: "description", status: "REQUIRED" });
    expect(issues.find((item) => item.code === "ATTENDANT")).toMatchObject({ mode: "person", qualification: "ATTENDANT", status: "REQUIRED" });
    expect(issues.find((item) => item.code === "GAS_TESTER")).toMatchObject({ mode: "person", status: "REQUIRED" });
    expect(issues.find((item) => item.code === "AUTHORIZED_ENTRANT")?.detail).toBe("Chris Jones · COMPLETE");
    expect(readinessAllowsAuthorization(issues)).toBe(false);
    expect(readinessAllowsActivation(issues)).toBe(false);
  });

  it("filters assignees by qualification and refuses an empty directory", () => {
    const users = [
      { enabled: true, qualifications: [{ qualificationType: "GAS_TESTER", enabled: true }] },
      { enabled: true, qualifications: [{ qualificationType: "ATTENDANT", enabled: true }] },
      { enabled: false, qualifications: [{ qualificationType: "GAS_TESTER", enabled: true }] },
      { enabled: true, qualifications: [{ qualificationType: "GAS_TESTER", enabled: false }] },
    ];
    expect(eligibleAssignees(users, "GAS_TESTER")).toHaveLength(1);
    expect(eligibleAssignees(users, "SAFETY_WATCH")).toEqual([]);
  });

  it("shares one model across the six permit types, review, and detail", () => {
    for (const type of ["GENERAL_WORK", "HOT_WORK", "CONFINED_SPACE", "OPENING_BLINDING", "EXCAVATION", "LIVE_ELECTRICAL"]) {
      expect(readinessTargetsForType(type)).toContain("PPE");
      expect(readinessTargetsForType(type)).toContain("SCOPE");
    }
    expect(readinessTargetsForType("CONFINED_SPACE")).toEqual(expect.arrayContaining(["ATTENDANT", "GAS_TESTER", "ATMOSPHERIC_MONITORING"]));
    expect(readinessTargetsForType("EXCAVATION")).toContain("COMPETENT_PERSON");
    expect(readinessTargetsForType("LIVE_ELECTRICAL")).toContain("QUALIFIED_ELECTRICAL_WORKER");
    expect(readinessTargetsForType("HOT_WORK")).toContain("FIRE_WATCH");
    expect(readinessTargetsForType("GENERAL_WORK")).not.toContain("ATTENDANT");
    const draft = emptyDraft("confined-space");
    expect(readinessFromDraft(draft).some((item) => item.code === "PPE" && item.step === 3)).toBe(true);
    const detail = source("../src/components/AuthorizationPanel.tsx");
    const review = source("../src/screens/NewPermit.tsx");
    expect(detail).toContain("buildReadinessIssues");
    expect(review).toContain("readinessFromDraft");
    expect(detail).toContain("Save & return to permit");
    expect(detail).toContain("CORRECT AUTHORIZED PERMIT");
    expect(detail).toContain("NO ELIGIBLE USERS AVAILABLE");
    expect(detail).toContain("Suspend this Permit before correcting it");
    expect(detail).toContain("Return permit for correction");
    expect(detail).toContain("WITHDRAW AUTHORIZATION");
    expect(detail).toContain("CHANGE NOT SAVED");
    expect(detail).toContain("PERMIT READY FOR AUTHORIZATION");
    const ready = buildReadinessIssues({
      permitType: "GENERAL_WORK",
      jobDescription: "Inspect",
      workOrder: "WO-1",
      areaName: "100",
      hazards: ["fall"],
      controls: ["barricade"],
      ppe: ["Gloves"],
      modules: [],
      missing: [],
      atmosphericRecorded: false,
      assignments: [],
      status: "PENDING_REVIEW",
    });
    expect(readinessAllowsAuthorization(ready)).toBe(true);
    const after = buildReadinessIssues({
      permitType: "CONFINED_SPACE",
      jobDescription: "Entry",
      workOrder: "WO-1",
      hazards: ["atmospheric"],
      controls: ["monitoring"],
      ppe: ["Gloves"],
      modules: [],
      missing: ["GAS_TESTER"],
      atmosphericRecorded: true,
      assignments: [{ qualification: "ATTENDANT", displayName: "Jamie Smith" }],
      status: "AUTHORIZED",
    });
    expect(after.find((item) => item.code === "ATTENDANT")?.detail).toBe("Jamie Smith · COMPLETE");
    expect(after.find((item) => item.code === "GAS_TESTER")?.status).toBe("REQUIRED");
    expect(readinessAllowsActivation(after)).toBe(false);
  });

  it("treats 24/7 as continuous monitoring and keeps the remaining atmospheric statement", () => {
    const partial = buildReadinessIssues({
      permitType: "CONFINED_SPACE",
      jobDescription: "Entry",
      workOrder: "WO-3",
      hazards: ["atmospheric"],
      controls: ["monitoring"],
      ppe: ["Gloves"],
      modules: [],
      missing: [],
      atmosphericRecorded: false,
      atmosphereFacts: [
        { name: "atmospheric", label: "Atmospheric testing", value: "" },
        { name: "continuous", label: "Continuous / periodic monitoring", value: "24/7" },
      ],
      assignments: [],
      status: "PENDING_REVIEW",
    });
    expect(partial.find((item) => item.code === "ATMOSPHERIC_MONITORING")).toMatchObject({
      status: "REQUIRED",
      detail: "Atmospheric testing",
      mode: "atmosphere",
    });
    expect(readinessAllowsAuthorization(partial)).toBe(false);
    const recorded = buildReadinessIssues({
      permitType: "CONFINED_SPACE",
      jobDescription: "Entry",
      workOrder: "WO-3",
      hazards: ["atmospheric"],
      controls: ["monitoring"],
      ppe: ["Gloves"],
      modules: [],
      missing: [],
      atmosphericRecorded: true,
      atmosphereFacts: [
        { name: "atmospheric", label: "Atmospheric testing", value: "Test before entry" },
        { name: "continuous", label: "Continuous / periodic monitoring", value: "24/7" },
      ],
      assignments: [],
      status: "PENDING_REVIEW",
    });
    expect(recorded.find((item) => item.code === "ATMOSPHERIC_MONITORING")).toMatchObject({ status: "COMPLETE", detail: "COMPLETE" });
    const detail = source("../src/components/AuthorizationPanel.tsx");
    const model = source("../src/services/readinessIssues.ts");
    expect(model).toContain("Continuous / periodic monitoring");
    expect(detail).toContain("atmosphereFactsForType");
    expect(detail).toContain("fields:");
  });
});
