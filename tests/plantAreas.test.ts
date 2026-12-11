import { describe, expect, it } from "vitest";
import { parseAreaList, presentAreaCatalog } from "../src/services/areas";
import { refreshAreaCatalog } from "../src/services/areaRefresh";
import {
  CONFIRMED_AREA_NAMES,
  formatAreaLabel,
  isConfirmedArea,
  isOtherArea,
  sortAreasByPlantOrder,
} from "../src/services/plantAreas";
import { buildReadinessIssues } from "../src/services/readinessIssues";
import { preparationGaps, emptyDraft } from "../src/workflow";

describe("plant areas", () => {
  it("keeps the confirmed display order", () => {
    expect(CONFIRMED_AREA_NAMES).toHaveLength(15);
    const shuffled = CONFIRMED_AREA_NAMES.map((name, index) => ({
      id: `aaaaaaaa-bbbb-4ccc-8ddd-${String(index).padStart(12, "0")}`,
      name,
    })).reverse();
    expect(sortAreasByPlantOrder(shuffled).map((area) => area.name)).toEqual([...CONFIRMED_AREA_NAMES]);
    expect(isConfirmedArea("Plant Admin")).toBe(true);
    expect(isConfirmedArea("Reaction Lab")).toBe(true);
    expect(isConfirmedArea("QC Lab")).toBe(true);
    expect(isConfirmedArea("West Admin")).toBe(true);
    expect(isConfirmedArea("Product Warehouse")).toBe(true);
    expect(isConfirmedArea("Other")).toBe(true);
    expect(isConfirmedArea("Tank Farm")).toBe(false);
    expect(isConfirmedArea("Unit 1")).toBe(false);
  });

  it("formats Other with the permit location and keeps historical names", () => {
    expect(formatAreaLabel("Reaction Lab")).toBe("Reaction Lab");
    expect(formatAreaLabel("Other")).toBe("Other");
    expect(formatAreaLabel("Other", "North Tank Pad")).toBe("Other · North Tank Pad");
    expect(formatAreaLabel("Tank Farm")).toBe("Tank Farm");
    expect(isOtherArea("Other")).toBe(true);
  });

  it("blocks readiness when Other has no description", () => {
    const draft = { ...emptyDraft(), area: "Other", areaId: "aa000a06-0000-4000-8000-000000000a06", place: "P-1", description: "Work", workOrder: "WO-1", company: "LCY", requester: "A", craft: "B", plannedStart: "08:00", plannedEnd: "17:00", hazards: ["heat"], controls: ["barricade"], fields: { ppe: "gloves" } };
    expect(preparationGaps(draft)).toContain("Other Area Description");
    const blocked = buildReadinessIssues({
      permitType: "GENERAL_WORK",
      jobDescription: draft.description,
      workOrder: draft.workOrder,
      areaName: "Other",
      otherAreaDescription: "",
      hazards: draft.hazards,
      controls: draft.controls,
      ppe: ["gloves"],
      modules: ["CORE"],
      missing: [],
      assignments: [],
      status: "DRAFT",
    });
    expect(blocked.find((item) => item.code === "OTHER_AREA_DESCRIPTION")?.status).toBe("REQUIRED");
    draft.otherAreaDescription = "North Tank Pad";
    expect(preparationGaps(draft)).not.toContain("Other Area Description");
  });

  it("preserves API order when caching areas", () => {
    const areas = parseAreaList(
      CONFIRMED_AREA_NAMES.map((name, index) => ({
        id: `aaaaaaaa-bbbb-4ccc-8ddd-${String(index + 1).padStart(12, "0")}`,
        name,
      })).reverse(),
    );
    expect(areas?.map((area) => area.name)).toEqual([...CONFIRMED_AREA_NAMES]);
    const catalog = presentAreaCatalog("available", areas, "2026-11-02T00:00:00Z");
    expect(catalog.status).toBe("ready");
    if (catalog.status === "ready") expect(catalog.areas.map((area) => area.name)).toEqual([...CONFIRMED_AREA_NAMES]);
  });

  it("reference refresh replaces obsolete selectable Areas with the active fifteen", async () => {
    const stored: { name: string }[][] = [];
    const result = await refreshAreaCatalog({
      link: "ready",
      signal: new AbortController().signal,
      load: async () =>
        CONFIRMED_AREA_NAMES.map((name, index) => ({
          id: `aaaaaaaa-bbbb-4ccc-8ddd-${String(index + 1).padStart(12, "0")}`,
          name,
        })),
      replace: async (areas) => {
        stored.push(areas);
      },
    });
    expect(result).toBe("updated");
    expect(stored[0]?.map((area) => area.name)).toEqual([...CONFIRMED_AREA_NAMES]);
    expect(stored[0]?.some((area) => area.name === "Tank Farm" || area.name === "Unit 1")).toBe(false);
  });
});
