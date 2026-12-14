import { describe, expect, it } from "vitest";
import { catalogLabel } from "../src/services/catalogLabels";
import { APPROVED_HAZARDS } from "../src/services/plantSafetyCatalogs";
import { CONTROLS, HAZARDS } from "../src/workflow";

describe("catalog labels", () => {
  it("keeps legacy hazard labels for historical permits", () => {
    expect(catalogLabel("atmospheric")).toBe("Atmospheric");
    expect(catalogLabel("stored energy")).toBe("Stored Energy");
    expect(catalogLabel("chemical exposure")).toBe("Chemical Exposure");
    expect(catalogLabel("fire/hot work")).toBe("Fire / Hot Work");
    expect(catalogLabel("fall")).toBe("Working at Heights");
    expect(catalogLabel("FALL")).toBe("Working at Heights");
    expect(catalogLabel("JSA")).toBe("JSA");
    expect(catalogLabel("FIRE_EXTINGUISHER")).toBe("Fire Extinguisher");
    expect(catalogLabel("CO2")).toBe("CO₂");
  });

  it("covers every approved hazard and control code", () => {
    expect(HAZARDS).toEqual(APPROVED_HAZARDS.map((item) => item.code));
    expect(HAZARDS.map(catalogLabel)).toEqual(APPROVED_HAZARDS.map((item) => item.name));
    expect(CONTROLS.map(catalogLabel)).toEqual([
      "JSA",
      "SOP",
      "LOTO",
      "Barricades",
      "Ventilation",
      "Monitoring",
      "Fire Watch",
      "Rescue",
      "PPE",
      "Fire Extinguisher",
      "Fall Protection Harness",
      "Other Controls",
    ]);
  });
});
