import { sortAreasByPlantOrder } from "./plantAreas";

const AREA_ID = /^[0-9a-f]{8}-[0-9a-f]{4}-[1-8][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;
const AREA_NAME_MAX = 120;

export interface AreaRecord {
  id: string;
  name: string;
}

export type AreaCatalog =
  | { status: "loading" }
  | { status: "ready"; areas: AreaRecord[] }
  | { status: "unsynchronized" }
  | { status: "storage-failed" };

export function parseAreaList(value: unknown): AreaRecord[] | null {
  if (!Array.isArray(value)) return null;
  const areas: AreaRecord[] = [];
  const ids = new Set<string>();
  const names = new Set<string>();
  for (const item of value) {
    if (!item || typeof item !== "object") return null;
    const record = item as Record<string, unknown>;
    if (typeof record.id !== "string" || !AREA_ID.test(record.id)) return null;
    if (typeof record.name !== "string") return null;
    const name = record.name.trim();
    if (!name || name.length > AREA_NAME_MAX) return null;
    const id = record.id.toLowerCase();
    if (ids.has(id) || names.has(name)) return null;
    ids.add(id);
    names.add(name);
    areas.push({ id: record.id, name });
  }
  return sortAreasByPlantOrder(areas);
}

export function presentAreaCatalog(
  store: "checking" | "available" | "failed",
  areas: AreaRecord[] | null,
  referenceAreasSyncedAt: string | null,
): AreaCatalog {
  if (store === "failed") return { status: "storage-failed" };
  if (store === "checking" || areas === null) return { status: "loading" };
  if (areas.length === 0 && referenceAreasSyncedAt === null) return { status: "unsynchronized" };
  return { status: "ready", areas: sortAreasByPlantOrder(areas) };
}

export const AREA_PICKER_EMPTY =
  "No Areas are available on this device yet. Connect to the plant network to synchronize reference data.";

export function areaPickerMessage(catalog: AreaCatalog): string {
  if (catalog.status === "loading") return "Loading areas.";
  if (catalog.status === "storage-failed") return "Local permit data is unavailable on this device.";
  return AREA_PICKER_EMPTY;
}

export function areaIdForName(areas: AreaRecord[], name: string): string {
  return areas.find((area) => area.name === name)?.id ?? "";
}

/** The picker stores the area id. The name is only what the field displays. */
export function areaSelection(areas: AreaRecord[], id: string): { areaId: string; area: string } {
  const area = areas.find((item) => item.id === id);
  return { areaId: area?.id ?? "", area: area?.name ?? "" };
}
