import { describe, expect, it } from "vitest";
import { emptyDraft } from "../workflow";
import {
  DEFAULT_FORM_PACK,
  DEFAULT_MATERIALS,
  encodeYesNo,
  evaluateRequirements,
  parseYesNo,
  retainHiddenAnswers,
  visibleFieldDefinitions,
} from "./conditionalForm";
import { PLANT_STANDARD_PPE } from "./plantSafetyCatalogs";

describe("conditionalForm", () => {
  it("persists yes/no as true, false, and unanswered", () => {
    expect(parseYesNo(undefined)).toBeNull();
    expect(parseYesNo("")).toBeNull();
    expect(parseYesNo(encodeYesNo(true))).toBe(true);
    expect(parseYesNo(encodeYesNo(false))).toBe(false);
    expect(encodeYesNo(null)).toBe("");
  });

  it("activates working at heights from FALL hazard without duplicate applicability field", () => {
    const draft = emptyDraft();
    draft.hazards = ["FALL"];
    draft.controls = ["JSA"];
    const evaluation = evaluateRequirements(draft);
    expect(evaluation.requiredModules).toContain("WORKING_AT_HEIGHT");
    expect(evaluation.visibleFields).toContain("WAH_PLATFORM");
    expect(visibleFieldDefinitions(draft).some((item) => item.code === "WAH_PLATFORM")).toBe(true);
    expect(visibleFieldDefinitions(draft).find((item) => item.code === "WAH_PLATFORM")?.choices.some((choice) => choice.code === "OPTION_A")).toBe(false);
  });

  it("hides cleaning material on No and retains answers when re-enabled", () => {
    const draft = emptyDraft();
    draft.activities = ["HOT_WORK"];
    draft.hazards = ["FLAMMABLE_ATMOSPHERE"];
    draft.controls = ["JSA"];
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

  it("applies plant standard PPE on new drafts", () => {
    const draft = emptyDraft();
    expect(draft.fields.plantStandardPpe?.split(",")).toEqual(PLANT_STANDARD_PPE.map((item) => item.code));
    draft.hazards = ["CHEMICAL_EXPOSURE"];
    draft.controls = ["JSA"];
    expect(evaluateRequirements(draft).readinessBlockers).not.toContain("PPE");
  });

  it("shows materials as free-text and does not require material Other", () => {
    const draft = emptyDraft();
    draft.hazards = ["CHEMICAL_EXPOSURE"];
    draft.controls = ["JSA"];
    draft.fields.MATERIALS = "Solvent A\nGasket compound";
    const evaluation = evaluateRequirements(draft);
    expect(evaluation.visibleFields).toContain("MATERIALS");
    expect(evaluation.visibleFields).not.toContain("MATERIAL_OTHER");
    expect(evaluation.readinessBlockers).not.toContain("Field:MATERIAL_OTHER");
    expect(evaluation.readinessBlockers).not.toContain("Field:MATERIALS");
    expect(DEFAULT_FORM_PACK.fields.find((item) => item.code === "MATERIALS")?.fieldType).toBe("MULTILINE_TEXT");
    expect(DEFAULT_MATERIALS).toEqual([]);
  });

  it("reveals respiratory type when respiratory PPE is selected", () => {
    const draft = emptyDraft();
    draft.hazards = ["CHEMICAL_EXPOSURE"];
    draft.controls = ["JSA"];
    draft.fields.selectedPpe = "RESPIRATORY";
    expect(evaluateRequirements(draft).visibleFields).toContain("RESPIRATORY_TYPE");
    expect(evaluateRequirements(draft).readinessBlockers).toContain("Field:RESPIRATORY_TYPE");
  });
});
