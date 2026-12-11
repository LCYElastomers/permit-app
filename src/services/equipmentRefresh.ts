import { apiRequest } from "../lib/api/client";
import { syncMayStart, type PlantLink } from "../lib/connectivity";
import { localStorageUnavailable, replaceReferenceCatalog } from "./localStore";
import { parseEquipmentList, toCatalogRows, type EquipmentRecord } from "./equipment";

export type EquipmentRefreshResult = "updated" | "kept" | "storage-failed";

export async function refreshEquipmentCatalog(input: {
  link: PlantLink;
  signal: AbortSignal;
  load?: (signal: AbortSignal) => Promise<unknown>;
  replace?: (rows: EquipmentRecord[]) => Promise<void>;
}): Promise<EquipmentRefreshResult> {
  if (!syncMayStart(input.link) || input.signal.aborted) return "kept";
  const load = input.load ?? loadEquipmentPayload;
  const replace = input.replace ?? replaceCachedEquipment;
  let body: unknown;
  try {
    body = await load(input.signal);
  } catch {
    return "kept";
  }
  if (input.signal.aborted) return "kept";
  const rows = parseEquipmentPage(body);
  if (!rows || input.signal.aborted) return "kept";
  try {
    await replace(rows);
  } catch (error) {
    if (!localStorageUnavailable(error)) return "kept";
    return "storage-failed";
  }
  return "updated";
}

function parseEquipmentPage(body: unknown): EquipmentRecord[] | null {
  if (!body || typeof body !== "object") return null;
  if ("items" in body) return parseEquipmentList(body);
  return parseEquipmentList(body);
}

async function loadEquipmentPayload(signal: AbortSignal): Promise<unknown> {
  const pageSize = 500;
  let page = 1;
  const items: unknown[] = [];
  for (;;) {
    const body = await apiRequest<{ items?: unknown[]; total?: number; page?: number; pageSize?: number }>(
      `/api/v1/equipment?page=${page}&pageSize=${pageSize}`,
      { signal },
    );
    const chunk = Array.isArray(body.items) ? body.items : [];
    items.push(...chunk);
    const total = typeof body.total === "number" ? body.total : items.length;
    if (chunk.length === 0 || items.length >= total || chunk.length < pageSize) break;
    page += 1;
    if (page > 200) break;
  }
  return { items };
}

async function replaceCachedEquipment(rows: EquipmentRecord[]): Promise<void> {
  await replaceReferenceCatalog("equipment", toCatalogRows(rows));
}
