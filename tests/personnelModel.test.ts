import { readFileSync } from "node:fs";
import { describe, expect, it } from "vitest";
import {
  SHIFT_SUPERVISOR_ROSTER,
  SHIFT_SUPERVISORS_MISSING_DIRECTORY,
  shiftSupervisorPickerOptions,
} from "../src/services/shiftSupervisors";
import { emptyDraft, preparationGaps } from "../src/workflow";

describe("personnel model foundation", () => {
  it("auto-populates Permit Authorizer from session in New Permit", () => {
    const screen = readFileSync("src/screens/NewPermit.tsx", "utf8");
    expect(screen).toContain("names: { ...current.names, authorizer: user.displayName }");
    expect(screen).toContain("Populated from the authenticated Permit Control session");
    expect(screen).not.toContain("<span>Requester</span>");
  });

  it("exposes eight grouped Shift Supervisor roster entries", () => {
    expect(SHIFT_SUPERVISOR_ROSTER).toHaveLength(8);
    const options = shiftSupervisorPickerOptions();
    expect(options.map((item) => item.label)).toEqual([
      "Mike Distefano",
      "Brian Schroeder",
      "John Fugere",
      "Tommy Pantoja",
      "Angie Balderaz",
      "Myral Niemtschk",
      "Cody Stanfill",
      "Manuel Morales",
    ]);
    expect(options.filter((item) => item.group === "SHIFT SUPERVISORS")).toHaveLength(4);
    expect(options.filter((item) => item.group === "STEP-UPS")).toHaveLength(4);
    expect(SHIFT_SUPERVISORS_MISSING_DIRECTORY).toEqual(["Brian Schroeder", "Manuel Morales"]);
  });

  it("requires Shift Supervisor and Craft for readiness", () => {
    const base = {
      ...emptyDraft(),
      area: "Unit 2",
      place: "P-1",
      description: "Work",
      workOrder: "WO-1",
      companyType: "Contractor" as const,
      company: "Gulf",
      fields: { ppe: "Hard hat", contractorCompany: "Gulf" },
      plannedStart: "08:00",
      plannedEnd: "16:00",
      hazards: ["heat"],
      controls: ["PPE"],
    };
    expect(preparationGaps(base)).toEqual(expect.arrayContaining(["Shift Supervisor", "Craft / Permit Receiver"]));
    expect(
      preparationGaps({
        ...base,
        requester: "Mike Distefano",
        craft: "Jordan Peck",
        fields: { ...base.fields, shiftSupervisorCode: "MIKE" },
      }),
    ).not.toEqual(expect.arrayContaining(["Shift Supervisor", "Craft / Permit Receiver"]));
  });

  it("keeps Craft as free-text and Shift Supervisor as grouped picker", () => {
    const screen = readFileSync("src/screens/NewPermit.tsx", "utf8");
    expect(screen).toContain('label="Shift supervisor"');
    expect(screen).toContain("shiftSupervisorPickerOptions()");
    expect(screen).toContain("Enter craft / permit receiver name");
    expect(screen).toContain("PERMIT SIGN-OFFS");
    expect(screen).toContain("SIGN OFF");
    expect(screen).not.toContain("RECORD ACKNOWLEDGEMENT");
  });
});
