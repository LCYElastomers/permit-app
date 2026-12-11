import { describe, expect, it } from "vitest";
import { emptyDraft } from "../src/workflow";
import {
  applyActivityChange,
  applicableDetailFields,
  classificationsFromActivities,
  draftDisplayTitle,
  draftPrimaryKind,
  unresolvedActivities,
} from "../src/services/workActivities";
import { matchesArchiveFilter } from "../src/services/permitClassification";
import { generalWorkSaveRequest } from "../src/services/generalWorkDraft";

describe("Phase 2A unified permit creation", () => {
  it("starts as GENERAL WORK PERMIT without type chooser state", () => {
    const draft = emptyDraft();
    expect(draft.kind).toBe("general");
    expect(draft.activities).toEqual([]);
    expect(draftDisplayTitle(draft)).toBe("GENERAL WORK PERMIT");
  });

  it("maps Hot Work and Confined Space independently of selection order", () => {
    const forward = classificationsFromActivities(["HOT_WORK", "CONFINED_SPACE"]);
    const reverse = classificationsFromActivities(["CONFINED_SPACE", "HOT_WORK"]);
    expect(draftDisplayTitle({ activities: ["HOT_WORK", "CONFINED_SPACE"] })).toBe("HOT WORK / CONFINED SPACE PERMIT");
    expect(draftDisplayTitle({ activities: ["CONFINED_SPACE", "HOT_WORK"] })).toBe("HOT WORK / CONFINED SPACE PERMIT");
    expect(forward.primary).toBe("HOT_WORK");
    expect(reverse.primary).toBe("HOT_WORK");
    expect(draftPrimaryKind({ activities: ["HOT_WORK", "CONFINED_SPACE"] })).toBe("hot-work");
  });

  it("keeps Entry and Line Break unresolved without inventing classifications", () => {
    expect(classificationsFromActivities(["ENTRY", "LINE_BREAK"]).primary).toBe("GENERAL_WORK");
    expect(unresolvedActivities(["ENTRY", "LINE_BREAK"]).map((item) => item.code)).toEqual(["ENTRY", "LINE_BREAK"]);
  });

  it("retains inactive specialty answers when Hot Work is removed and restores on re-add", () => {
    let draft = {
      ...emptyDraft(),
      activities: ["HOT_WORK"],
      kind: "hot-work" as const,
      fields: { hotWorkEquipment: "Torch", ppe: "gloves" },
      retainedModuleState: {},
    };
    draft = { ...draft, ...applyActivityChange(draft, []) };
    expect(draft.kind).toBe("general");
    expect(draft.fields.hotWorkEquipment).toBeUndefined();
    expect(draft.retainedModuleState["hot-work"]?.hotWorkEquipment).toBe("Torch");
    draft = { ...draft, ...applyActivityChange(draft, ["HOT_WORK"]) };
    expect(draft.kind).toBe("hot-work");
    expect(draft.fields.hotWorkEquipment).toBe("Torch");
    expect(draft.retainedModuleState["hot-work"]).toBeUndefined();
  });

  it("hides unrelated specialty fields until the activity is selected", () => {
    const general = applicableDetailFields(emptyDraft());
    expect(general.some((field) => field.key === "hotWorkEquipment")).toBe(false);
    const hot = applicableDetailFields({
      ...emptyDraft(),
      activities: ["HOT_WORK"],
      kind: "hot-work",
    });
    expect(hot.some((field) => field.key === "hotWorkEquipment")).toBe(true);
    expect(hot.some((field) => field.key === "vesselId")).toBe(false);
  });

  it("archive MATCH_ANY and MATCH_ALL use classification codes", () => {
    const held = ["HOT_WORK", "CONFINED_SPACE"] as const;
    expect(matchesArchiveFilter([...held], ["HOT_WORK"], "MATCH_ANY")).toBe(true);
    expect(matchesArchiveFilter([...held], ["EXCAVATION"], "MATCH_ANY")).toBe(false);
    expect(matchesArchiveFilter([...held], ["HOT_WORK", "CONFINED_SPACE"], "MATCH_ALL")).toBe(true);
    expect(matchesArchiveFilter([...held], ["HOT_WORK", "EXCAVATION"], "MATCH_ALL")).toBe(false);
  });

  it("save request persists activities and primary classification", () => {
    const draft = {
      ...emptyDraft(),
      activities: ["HOT_WORK", "EXCAVATION"],
      kind: "excavation" as const,
      description: "Cut and dig",
      area: "Reaction Lab",
      place: "P-1",
      workOrder: "WO-1",
      company: "LCY",
      companyType: "LCY" as const,
      requester: "A",
      craft: "B",
      plannedStart: "08:00",
      plannedEnd: "17:00",
    };
    const request = generalWorkSaveRequest(draft, {
      id: "11111111-1111-4111-8111-111111111111",
      eventId: "22222222-2222-4222-8222-222222222222",
      outboxId: "33333333-3333-4333-8333-333333333333",
    });
    expect(request.permitType).toBe("EXCAVATION");
    expect(request.workingState.activities).toEqual(["HOT_WORK", "EXCAVATION"]);
    expect(request.workingState.primaryClassification).toBe("EXCAVATION");
    expect(request.workingState.classifications.map((item) => item.code)).toEqual(["EXCAVATION", "HOT_WORK"]);
  });
});
