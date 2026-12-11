import { apiRequest } from "../lib/api/client";
import { readSessionToken } from "./plantDirectory";
import type {
  EquipmentCommandAccepted,
  EquipmentCommandView,
  EquipmentIntegrationStatus,
} from "./equipment";

function authHeaders(): HeadersInit {
  const token = readSessionToken();
  return token ? { Authorization: `Bearer ${token}` } : {};
}

export async function loadEquipmentIntegrationStatus(signal?: AbortSignal): Promise<EquipmentIntegrationStatus> {
  return apiRequest<EquipmentIntegrationStatus>("/api/v1/equipment/status", { signal });
}

export async function requestEquipmentCheck(): Promise<EquipmentCommandAccepted> {
  return apiRequest<EquipmentCommandAccepted>("/api/v1/equipment/check", {
    method: "POST",
    headers: authHeaders(),
  });
}

export async function requestEquipmentRefresh(): Promise<EquipmentCommandAccepted> {
  return apiRequest<EquipmentCommandAccepted>("/api/v1/equipment/refresh", {
    method: "POST",
    headers: authHeaders(),
  });
}

export async function loadEquipmentCommand(commandId: string): Promise<EquipmentCommandView> {
  return apiRequest<EquipmentCommandView>(`/api/v1/equipment/commands/${commandId}`, {
    headers: authHeaders(),
  });
}

export async function awaitEquipmentCommand(
  commandId: string,
  options?: { timeoutMs?: number; intervalMs?: number },
): Promise<EquipmentCommandView> {
  const timeoutMs = options?.timeoutMs ?? 60_000;
  const intervalMs = options?.intervalMs ?? 1_000;
  const deadline = Date.now() + timeoutMs;
  for (;;) {
    const view = await loadEquipmentCommand(commandId);
    if (view.status === "SUCCEEDED" || view.status === "FAILED") return view;
    if (Date.now() >= deadline) return view;
    await new Promise((resolve) => setTimeout(resolve, intervalMs));
  }
}
