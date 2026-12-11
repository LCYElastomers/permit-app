import { invokeCommand, type CatalogCacheRow } from "./localStore";

export interface EquipmentRecord {
  id: string;
  equipmentNumber: string;
  description: string | null;
  functLocation: string | null;
  active: boolean;
  syncedAt: string | null;
}

export interface EquipmentListResponse {
  items: EquipmentRecord[];
  total: number;
  page: number;
  pageSize: number;
  catalogState: string;
  lastSuccessfulRefreshAt: string | null;
}

export interface EquipmentIntegrationStatus {
  sqlServerConnection: string;
  equipmentCatalogStatus: string;
  lastSuccessfulRefresh: string | null;
  equipmentCount: number;
  lastError: string | null;
  lastCheckAt: string | null;
  lastAttemptAt: string | null;
  connectorConfigured: boolean;
}

export interface EquipmentCommandAccepted {
  commandId: string;
  kind: string;
  status: string;
}

export interface EquipmentCommandView {
  commandId: string;
  kind: string;
  status: string;
  resultCode: string | null;
  resultSummary: string | null;
  requestedAt: string;
  completedAt: string | null;
}

export function parseEquipmentList(body: unknown): EquipmentRecord[] | null {
  if (!body || typeof body !== "object") return null;
  const items = "items" in body ? (body as { items: unknown }).items : body;
  if (!Array.isArray(items)) return null;
  const rows: EquipmentRecord[] = [];
  for (const item of items) {
    if (!item || typeof item !== "object") return null;
    const row = item as Record<string, unknown>;
    const id = typeof row.id === "string" ? row.id.trim() : "";
    const equipmentNumber = typeof row.equipmentNumber === "string"
      ? row.equipmentNumber.trim()
      : typeof row.code === "string"
        ? row.code.trim()
        : "";
    if (!id || !equipmentNumber) return null;
    const description = typeof row.description === "string"
      ? row.description
      : typeof row.name === "string"
        ? row.name
        : null;
    let functLocation: string | null = null;
    let syncedAt: string | null = null;
    let active = row.active !== false && row.enabled !== false;
    if (typeof row.functLocation === "string") functLocation = row.functLocation;
    if (typeof row.syncedAt === "string") syncedAt = row.syncedAt;
    if (typeof row.payload === "string" && row.payload.trim()) {
      try {
        const payload = JSON.parse(row.payload) as Record<string, unknown>;
        if (typeof payload.functLocation === "string") functLocation = payload.functLocation;
        if (typeof payload.syncedAt === "string") syncedAt = payload.syncedAt;
      } catch {
        return null;
      }
    }
    rows.push({
      id,
      equipmentNumber,
      description: description?.trim() ? description.trim() : null,
      functLocation: functLocation?.trim() ? functLocation.trim() : null,
      active,
      syncedAt,
    });
  }
  return rows;
}

export function toCatalogRows(rows: EquipmentRecord[]): CatalogCacheRow[] {
  return rows.map((row) => ({
    id: row.id,
    code: row.equipmentNumber,
    name: row.description?.trim() || row.equipmentNumber,
    enabled: row.active,
    payload: JSON.stringify({
      functLocation: row.functLocation,
      syncedAt: row.syncedAt,
      equipmentNumber: row.equipmentNumber,
    }),
  }));
}

export async function listCachedEquipment(): Promise<EquipmentRecord[]> {
  const rows = await invokeCommand<CatalogCacheRow[]>("list_reference_catalog", { catalog: "equipment" });
  return parseEquipmentList(rows) ?? [];
}

export function searchEquipment(rows: EquipmentRecord[], query: string, limit = 40): EquipmentRecord[] {
  const term = query.trim().toLowerCase();
  const active = rows.filter((row) => row.active);
  if (!term) return active.slice(0, limit);
  return active
    .filter((row) =>
      row.equipmentNumber.toLowerCase().includes(term)
      || (row.description?.toLowerCase().includes(term) ?? false)
      || (row.functLocation?.toLowerCase().includes(term) ?? false))
    .slice(0, limit);
}
