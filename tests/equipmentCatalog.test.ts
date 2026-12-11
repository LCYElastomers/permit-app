import { describe, expect, it } from "vitest";
import { parseEquipmentList, searchEquipment, toCatalogRows, type EquipmentRecord } from "../src/services/equipment";
import { refreshEquipmentCatalog } from "../src/services/equipmentRefresh";

const sample: EquipmentRecord[] = [
  {
    id: "11111111-1111-4111-8111-111111111111",
    equipmentNumber: "P-7301/B",
    description: "Pump B",
    functLocation: "UNIT-7",
    active: true,
    syncedAt: "2026-12-11T00:00:00Z",
  },
  {
    id: "22222222-2222-4222-8222-222222222222",
    equipmentNumber: "V-110",
    description: "Vessel 110",
    functLocation: "UNIT-1",
    active: true,
    syncedAt: "2026-12-11T00:00:00Z",
  },
];

describe("equipment catalog", () => {
  it("parses API catalog pages and catalog cache rows", () => {
    const fromApi = parseEquipmentList({
      items: [
        {
          id: sample[0].id,
          equipmentNumber: sample[0].equipmentNumber,
          description: sample[0].description,
          functLocation: sample[0].functLocation,
          active: true,
          syncedAt: sample[0].syncedAt,
        },
      ],
    });
    expect(fromApi).toEqual([sample[0]]);
    const cache = toCatalogRows(sample);
    expect(cache[0].code).toBe("P-7301/B");
    expect(parseEquipmentList(cache)?.[0].functLocation).toBe("UNIT-7");
  });

  it("searches equipment numbers and descriptions locally", () => {
    expect(searchEquipment(sample, "7301").map((row) => row.equipmentNumber)).toEqual(["P-7301/B"]);
    expect(searchEquipment(sample, "vessel").map((row) => row.equipmentNumber)).toEqual(["V-110"]);
    expect(searchEquipment(sample, "unit-1").map((row) => row.equipmentNumber)).toEqual(["V-110"]);
  });

  it("keeps the previous cache when Plant Link is not ready", async () => {
    const stored: EquipmentRecord[][] = [];
    const result = await refreshEquipmentCatalog({
      link: "api-online",
      signal: new AbortController().signal,
      load: async () => ({ items: sample }),
      replace: async (rows) => {
        stored.push(rows);
      },
    });
    expect(result).toBe("kept");
    expect(stored).toHaveLength(0);
  });

  it("replaces the SQLite equipment catalog when Plant Link is ready", async () => {
    const stored: EquipmentRecord[][] = [];
    const result = await refreshEquipmentCatalog({
      link: "ready",
      signal: new AbortController().signal,
      load: async () => ({ items: sample }),
      replace: async (rows) => {
        stored.push(rows);
      },
    });
    expect(result).toBe("updated");
    expect(stored[0]?.map((row) => row.equipmentNumber)).toEqual(["P-7301/B", "V-110"]);
  });
});
