import { afterEach, describe, expect, it } from "vitest";
import { catalogLabel } from "../src/services/catalogLabels";
import {
  applyPublishedFormCache,
  approvedCatalogSelection,
  isPublishedConfiguration,
  resetCatalogAuthorityForTests,
  selectableControls,
  selectableFireExtinguishers,
  selectableHazards,
  selectablePpe,
  selectableWorkActivities,
  selectableWorkPlatforms,
  getDepartmentsCatalog,
  type CatalogItem,
} from "../src/services/conditionalForm";
import { classificationsFromActivities, presentWorkActivities } from "../src/services/workActivities";

const hazard = (code: string, name: string, enabled = true, isPlaceholder = false): CatalogItem => ({
  code,
  name,
  classification: "HAZARD",
  enabled,
  isPlaceholder,
  displayOrder: 10,
});

afterEach(() => {
  resetCatalogAuthorityForTests();
});

describe("authoritative safety catalogs", () => {
  it("does not offer built-in selections before a published snapshot arrives", () => {
    expect(isPublishedConfiguration()).toBe(false);
    expect(selectableHazards()).toEqual([]);
    expect(selectableControls()).toEqual([]);
    expect(selectablePpe()).toEqual([]);
    expect(selectableFireExtinguishers()).toEqual([]);
    expect(selectableWorkPlatforms()).toEqual([]);
    expect(selectableWorkActivities()).toEqual([]);
    expect(getDepartmentsCatalog().map((item) => item.code)).toEqual(["MECH", "CIVIL", "IE", "ENG"]);
    expect(approvedCatalogSelection(hazard("CHEMICAL_EXPOSURE", "Potential chemical exposure"))).toBe(false);
  });

  it("uses the published snapshot for new selections and keeps a disabled label", () => {
    applyPublishedFormCache({
      configurationVersion: 4,
      configurationReady: false,
      fields: [],
      rules: [],
      catalogs: { hazards: [hazard("SHOULD_NOT_APPLY", "Draft")] },
    });
    expect(selectableHazards()).toEqual([]);

    applyPublishedFormCache({
      configurationVersion: 4,
      configurationReady: true,
      publishedAt: "2026-12-14T15:00:00Z",
      fields: [],
      rules: [{ conditionCode: "HAZARD", conditionValue: "FALL", action: "REQUIRE_MODULE", actionTarget: "WORKING_AT_HEIGHT", enabled: true }],
      catalogs: {
        hazards: [
          hazard("CHEMICAL_EXPOSURE", "Potential chemical exposure"),
          hazard("FALL", "Working at Heights"),
          hazard("RETIRED", "Retired hazard", false),
          hazard("PLACEHOLDER", "Placeholder hazard", true, true),
        ],
        controls: [hazard("JSA", "Job safety analysis")].map((item) => ({ ...item, classification: "CONTROL" })),
        ppe: [
          { code: "HARD_HAT", name: "Hard Hat", classification: "PLANT_STANDARD", enabled: true, isPlaceholder: false, displayOrder: 10 },
          { code: "RESPIRATORY", name: "Respiratory Protection", classification: "ADDITIONAL", enabled: true, isPlaceholder: false, displayOrder: 10 },
        ],
        fireExtinguishers: [{ code: "CO2", name: "CO₂", classification: "FIRE_EXTINGUISHER", enabled: true, isPlaceholder: false, displayOrder: 10 }],
        workPlatforms: [{ code: "JLG", name: "JLG", classification: "WORK_PLATFORM", enabled: true, isPlaceholder: false, displayOrder: 10 }],
        departments: [{ code: "MECH", name: "Mechanical", classification: "DEPARTMENT", enabled: true, isPlaceholder: false, displayOrder: 10 }],
        workActivities: [{ code: "HOT_WORK", name: "Hot Work", classification: "WORK_ACTIVITY", enabled: true, isPlaceholder: false, displayOrder: 20 }],
      },
    });

    expect(selectableHazards().map((item) => item.code)).toEqual(["CHEMICAL_EXPOSURE", "FALL"]);
    expect(selectableControls().map((item) => item.name)).toEqual(["Job safety analysis"]);
    expect(selectablePpe().map((item) => item.classification)).toEqual(["PLANT_STANDARD", "ADDITIONAL"]);
    expect(selectableFireExtinguishers()[0].name).toBe("CO₂");
    expect(selectableWorkPlatforms()[0].code).toBe("JLG");
    expect(getDepartmentsCatalog().map((item) => item.code)).toEqual(["MECH"]);
    expect(catalogLabel("RETIRED")).toBe("Retired hazard");
    expect(catalogLabel("fall")).toBe("Working at Heights");
    expect(approvedCatalogSelection(hazard("PLACEHOLDER", "Placeholder hazard", true, true))).toBe(false);
    expect(approvedCatalogSelection(hazard("CHEMICAL_EXPOSURE", "Potential chemical exposure"))).toBe(true);

    const activities = presentWorkActivities(selectableWorkActivities());
    expect(activities[0]).toMatchObject({ code: "HOT_WORK", classification: "HOT_WORK" });
    expect(classificationsFromActivities(["HOT_WORK"]).applicable.map((item) => item.code)).toContain("HOT_WORK");

    applyPublishedFormCache({
      configurationVersion: 5,
      configurationReady: true,
      fields: [],
      rules: [],
      catalogs: { hazards: [hazard("CHEMICAL_EXPOSURE", "Chemical exposure revised")] },
    });
    expect(selectableHazards()[0].name).toBe("Chemical exposure revised");
  });
});
