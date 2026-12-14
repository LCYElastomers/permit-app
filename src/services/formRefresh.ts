import { apiRequest } from "../lib/api/client";
import { syncMayStart, type PlantLink } from "../lib/connectivity";
import {
  applyPublishedFormCache,
  type CatalogItem,
  type PublishedFieldDefinition,
  type PublishedRule,
} from "./conditionalForm";
import { localStorageUnavailable, replaceReferenceCatalog, type CatalogCacheRow } from "./localStore";

export type FormRefreshResult = "updated" | "kept" | "storage-failed";

interface PublishedFormResponse {
  configurationVersion?: number;
  fields?: PublishedFieldDefinition[];
  rules?: PublishedRule[];
  catalogs?: {
    materials?: CatalogItem[];
    departments?: CatalogItem[];
    fireExtinguishers?: CatalogItem[];
    workPlatforms?: CatalogItem[];
    hazards?: CatalogItem[];
    ppe?: CatalogItem[];
  };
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
  if (input.signal.aborted || !body?.fields?.length) return "kept";
  try {
    applyPublishedFormCache({
      configurationVersion: body.configurationVersion ?? 1,
      fields: body.fields,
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
          fields: body.fields,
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
    if (body.catalogs?.hazards?.length) {
      await replaceReferenceCatalog("hazards", catalogRows(body.catalogs.hazards));
    }
  } catch (error) {
    if (!localStorageUnavailable(error)) return "kept";
    return "storage-failed";
  }
  return "updated";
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
