import { describe, expect, it } from "vitest";
import { emptyDraft } from "../workflow";
import {
  encodeYesNo,
  evaluateRequirements,
  parseYesNo,
  retainHiddenAnswers,
  visibleFieldDefinitions,
} from "./conditionalForm";

describe("conditionalForm", () => {
  it("persists yes/no as true, false, and unanswered", () => {
    expect(parseYesNo(undefined)).toBeNull();
    expect(parseYesNo("")).toBeNull();
    expect(parseYesNo(encodeYesNo(true))).toBe(true);
    expect(parseYesNo(encodeYesNo(false))).toBe(false);
    expect(encodeYesNo(null)).toBe("");
  });

  it("activates working at heights from fall hazard without duplicate applicability field", () => {
    const draft = emptyDraft();
    draft.hazards = ["fall"];
    draft.controls = ["JSA"];
    draft.fields.ppe = "hard hat";
    const evaluation = evaluateRequirements(draft);
    expect(evaluation.requiredModules).toContain("WORKING_AT_HEIGHT");
    expect(evaluation.visibleFields).toContain("WAH_PLATFORM");
    expect(visibleFieldDefinitions(draft).some((item) => item.code === "WAH_PLATFORM")).toBe(true);
  });

  it("hides cleaning material on No and retains answers when re-enabled", () => {
    const draft = emptyDraft();
    draft.activities = ["HOT_WORK"];
    draft.hazards = ["fire/hot work"];
    draft.controls = ["JSA"];
    draft.fields.ppe = "hard hat";
    draft.fields.VESSEL_CLEANED = "true";
    draft.fields.CLEANING_MATERIAL = "Steam";
    const previous = evaluateRequirements(draft).visibleFields;
    expect(previous).toContain("CLEANING_MATERIAL");

    draft.fields.VESSEL_CLEANED = "false";
    const next = evaluateRequirements(draft).visibleFields;
    expect(next).not.toContain("CLEANING_MATERIAL");
    expect(evaluateRequirements(draft).readinessBlockers).not.toContain("Field:CLEANING_MATERIAL");

    const retained = retainHiddenAnswers(draft, previous, next);
    expect(retained.retainedModuleState.conditional?.CLEANING_MATERIAL).toBe("Steam");

    draft.fields = retained.fields;
    draft.retainedModuleState = retained.retainedModuleState;
    draft.fields.VESSEL_CLEANED = "true";
    const restoredVisible = evaluateRequirements(draft).visibleFields;
    const restored = retainHiddenAnswers(draft, next, restoredVisible);
    expect(restored.fields.CLEANING_MATERIAL).toBe("Steam");
  });

  it("blocks placeholder PPE from satisfying readiness", () => {
    const draft = emptyDraft();
    draft.hazards = ["atmospheric"];
    draft.controls = ["JSA"];
    draft.fields.selectedPpe = "RESPIRATORY";
    expect(evaluateRequirements(draft).readinessBlockers).toContain("PPE");
  });

  it("requires material description when Other is selected", () => {
    const draft = emptyDraft();
    draft.hazards = ["atmospheric"];
    draft.controls = ["JSA"];
    draft.fields.ppe = "hard hat";
    draft.fields.MATERIALS = "OTHER";
    expect(evaluateRequirements(draft).visibleFields).toContain("MATERIAL_OTHER");
    expect(evaluateRequirements(draft).readinessBlockers).toContain("Field:MATERIAL_OTHER");
  });
});
