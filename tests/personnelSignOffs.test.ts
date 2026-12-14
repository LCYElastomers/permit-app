import { describe, expect, it } from "vitest";
import { emptyDraft } from "../src/workflow";
import {
  applyLocalSignature,
  hasStroke,
  informationalFieldRequiresSignature,
  mayIssueWithoutServerAcknowledgement,
  personnelSignOffPlan,
  pointerCaptured,
  signOffCaptured,
  usesAuthenticatedSession,
} from "../src/services/personnelSignOffs";

function prepared() {
  const form = emptyDraft();
  form.requester = "Mike Distefano";
  form.names.shiftSupervisor = "Mike Distefano";
  form.fields.shiftSupervisorCode = "MIKE";
  form.craft = "Joe Smith";
  form.names.equipmentOwner = "Jamie Smith";
  form.company = "LCY";
  form.fields.departmentCode = "MECH";
  form.fields.fireWatch = "Pat Lee";
  return form;
}

describe("personnel sign-offs", () => {
  it("maps preparation personnel onto required sign-offs", () => {
    const roles = personnelSignOffPlan(prepared()).map((item) => item.role);
    expect(roles).toContain("SHIFT_SUPERVISOR");
    expect(roles).toContain("CRAFT_RECEIVER");
    expect(roles).toContain("EQUIPMENT_OWNER");
    expect(roles).toContain("FIRE_WATCH");
    expect(roles).not.toContain("PERMIT_AUTHORIZER");
    expect(roles).not.toContain("COMPANY");
    expect(roles).not.toContain("DEPARTMENT");
  });

  it("keeps equipment owner on the sign-off list and omits specialty people who were not named", () => {
    const form = emptyDraft();
    form.requester = "Brian Schroeder";
    form.names.shiftSupervisor = "Brian Schroeder";
    form.fields.shiftSupervisorCode = "BRIAN";
    form.craft = "Joe Smith";
    const roles = personnelSignOffPlan(form).map((item) => item.role);
    expect(roles).toContain("EQUIPMENT_OWNER");
    expect(roles).not.toContain("FIRE_WATCH");
    expect(roles).not.toContain("COMPETENT_PERSON");
  });

  it("does not require signatures for company or department", () => {
    expect(informationalFieldRequiresSignature("company")).toBe(false);
    expect(informationalFieldRequiresSignature("department")).toBe(false);
    expect(informationalFieldRequiresSignature("departmentCode")).toBe(false);
  });

  it("does not treat a typed craft name as a signature", () => {
    const craft = personnelSignOffPlan(prepared()).find((item) => item.role === "CRAFT_RECEIVER");
    expect(craft?.assignedName).toBe("Joe Smith");
    expect(craft?.manual).toBe(true);
    expect(signOffCaptured(undefined, true)).toBe(false);
    expect(signOffCaptured({ name: "Joe Smith", time: "2026-12-14T12:00:00Z" }, true)).toBe(false);
  });

  it("accepts stylus, finger, and mouse strokes only after explicit confirmation data is stored", () => {
    expect(pointerCaptured("pen")).toBe(true);
    expect(pointerCaptured("stylus")).toBe(true);
    expect(pointerCaptured("touch")).toBe(true);
    expect(pointerCaptured("finger")).toBe(true);
    expect(pointerCaptured("mouse")).toBe(true);
    expect(pointerCaptured("keyboard")).toBe(false);
    const strokes = "12,40 18,42 24,48";
    expect(hasStroke(strokes)).toBe(true);
    expect(signOffCaptured({
      name: "Joe Smith",
      time: "2026-12-14T12:00:00Z",
      method: "IN_PERSON_SIGNATURE",
      strokes,
    }, true)).toBe(true);
  });

  it("keeps an offline signature on the draft and does not mark the permit active", () => {
    const form = prepared();
    form.lifecycleStatus = "DRAFT";
    const next = applyLocalSignature(form, "CRAFT_RECEIVER", {
      name: "Joe Smith",
      time: "2026-12-14T12:00:00Z",
      method: "IN_PERSON_SIGNATURE",
      strokes: "12,40 18,42",
      facilitator: "Bobby Fitzgerald",
      revision: 1,
      responsibility: "Craft / Permit Receiver",
    });
    expect(next.signatures.CRAFT_RECEIVER?.strokes).toContain("12,40");
    expect(next.signatures.craft?.name).toBe("Joe Smith");
    expect(next.lifecycleStatus).toBe("DRAFT");
    expect(mayIssueWithoutServerAcknowledgement()).toBe(false);
  });

  it("uses the authenticated session only for that person", () => {
    const supervisor = personnelSignOffPlan(prepared()).find((item) => item.role === "SHIFT_SUPERVISOR");
    expect(supervisor?.authenticatedUserId).toBeTruthy();
    expect(usesAuthenticatedSession(supervisor!, supervisor?.authenticatedUserId)).toBe(true);
    expect(usesAuthenticatedSession(supervisor!, "someone-else")).toBe(false);
    const craft = personnelSignOffPlan(prepared()).find((item) => item.role === "CRAFT_RECEIVER")!;
    expect(usesAuthenticatedSession(craft, supervisor?.authenticatedUserId)).toBe(false);
  });
});
