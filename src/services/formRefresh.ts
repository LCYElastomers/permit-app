import { apiRequest } from "../lib/api/client";
import { syncMayStart, type PlantLink } from "../lib/connectivity";
import {
  applyPublishedFormCache,
  type CatalogItem,
  type PublishedFieldDefinition,
  type PublishedRule,
} from "./conditionalForm";
import { listReferenceCatalog, localStorageUnavailable, replaceReferenceCatalog, tauriAvailable, type CatalogCacheRow } from "./localStore";

export type FormRefreshResult = "updated" | "kept" | "storage-failed";

interface PublishedFormResponse {
  configurationVersion?: number;
  configurationReady?: boolean;
  publishedAt?: string | null;
  fields?: PublishedFieldDefinition[];
  rules?: PublishedRule[];
  catalogs?: {
    materials?: CatalogItem[];
    departments?: CatalogItem[];
    fireExtinguishers?: CatalogItem[];
    workPlatforms?: CatalogItem[];
    hazards?: CatalogItem[];
    controls?: CatalogItem[];
    workActivities?: CatalogItem[];
    ppe?: CatalogItem[];
  };
}

/** Last published snapshot already stored on this workstation. A failed refresh does not clear it. */
export async function hydratePublishedForms(): Promise<boolean> {
  if (!tauriAvailable()) return false;
  try {
    const rows = await listReferenceCatalog("forms");
    const published = rows.find((row) => row.code === "PUBLISHED");
    if (!published?.payload) return false;
    const payload = JSON.parse(published.payload) as PublishedFormResponse & { fields: PublishedFieldDefinition[]; rules: PublishedRule[] };
    const ready = payload.configurationReady === true || catalogsPresent(payload.catalogs);
    if (!ready || !(payload.configurationVersion && payload.configurationVersion > 0)) return false;
    applyPublishedFormCache({
      configurationVersion: payload.configurationVersion,
      configurationReady: true,
      publishedAt: payload.publishedAt ?? null,
      fields: payload.fields ?? [],
      rules: payload.rules ?? [],
      catalogs: payload.catalogs,
    });
    return true;
  } catch {
    return false;
  }
}

export async function refreshPublishedForms(input: {
  link: PlantLink;
  signal: AbortSignal;
}): Promise<FormRefreshResult> {
  if (!syncMayStart(input.link) || input.signal.aborted) return "kept";
  let body: PublishedFormResponse;
  try {
    body = await apiRequest<PublishedFormResponse>("/api/v1/forms/published", { signal: input.signal });
  } catch {
    return "kept";
  }
  if (input.signal.aborted || body?.configurationReady !== true || !(body.configurationVersion && body.configurationVersion > 0)) return "kept";
  try {
    applyPublishedFormCache({
      configurationVersion: body.configurationVersion,
      configurationReady: true,
      publishedAt: body.publishedAt ?? null,
      fields: body.fields ?? [],
      rules: body.rules ?? [],
      catalogs: body.catalogs,
    });
    await replaceReferenceCatalog("forms", [
      {
        id: "published",
        code: "PUBLISHED",
        name: `Form configuration v${body.configurationVersion ?? 1}`,
        enabled: true,
        payload: JSON.stringify({
          configurationVersion: body.configurationVersion ?? 1,
          configurationReady: true,
          publishedAt: body.publishedAt ?? null,
          fields: body.fields ?? [],
          rules: body.rules ?? [],
          catalogs: body.catalogs ?? {},
        }),
      },
    ]);
    if (body.catalogs?.ppe?.length) {
      await replaceReferenceCatalog("ppe", catalogRows(body.catalogs.ppe));
    }
    if (body.catalogs?.materials?.length) {
      await replaceReferenceCatalog("materials", catalogRows(body.catalogs.materials));
    }
    if (body.catalogs?.departments?.length) {
      await replaceReferenceCatalog("departments", catalogRows(body.catalogs.departments));
    }
    if (body.catalogs?.fireExtinguishers?.length) {
      await replaceReferenceCatalog("fire-extinguishers", catalogRows(body.catalogs.fireExtinguishers));
    }
    if (body.catalogs?.workPlatforms?.length) {
      await replaceReferenceCatalog("work-platforms", catalogRows(body.catalogs.workPlatforms));
    }
    if (body.catalogs?.hazards) {
      await replaceReferenceCatalog("hazards", catalogRows(body.catalogs.hazards));
    }
    if (body.catalogs?.controls) {
      await replaceReferenceCatalog("controls", catalogRows(body.catalogs.controls));
    }
    if (body.catalogs?.workActivities) {
      await replaceReferenceCatalog("work-types", catalogRows(body.catalogs.workActivities));
    }
  } catch (error) {
    if (!localStorageUnavailable(error)) return "kept";
    return "storage-failed";
  }
  return "updated";
}

function catalogsPresent(catalogs: PublishedFormResponse["catalogs"]): boolean {
  if (!catalogs) return false;
  return Object.values(catalogs).some((items) => Array.isArray(items) && items.length > 0);
}

function catalogRows(items: CatalogItem[]): CatalogCacheRow[] {
  return items.map((item) => ({
    id: item.code,
    code: item.code,
    name: item.name,
    enabled: item.enabled,
    payload: JSON.stringify({
      classification: item.classification,
      isPlaceholder: item.isPlaceholder,
      displayOrder: item.displayOrder,
    }),
  }));
}
