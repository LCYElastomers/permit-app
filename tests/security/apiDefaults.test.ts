/**
 * SEC-TEST-001 / SEC-TEST-002
 * Security objective: Confirm the desktop client defaults to the plant HTTPS API base
 * and does not fall back to an empty or relative origin.
 * Threat addressed: Accidental cleartext or host confusion for Plant Link calls.
 * Related: OWASP DA7 / API8; defense-in-depth for plant-local HTTPS.
 */
import { describe, expect, it } from "vitest";
import { API_TIMEOUT_MS, PRODUCTION_API_URL, resolveApiBaseUrl } from "../../src/lib/api/config";

describe("security: API defaults", () => {
  it("SEC-TEST-001 defaults to https://permit-control.local when unset", () => {
    expect(PRODUCTION_API_URL).toBe("https://permit-control.local");
    expect(resolveApiBaseUrl(undefined)).toBe("https://permit-control.local");
    expect(resolveApiBaseUrl("")).toBe("https://permit-control.local");
    expect(resolveApiBaseUrl("   ")).toBe("https://permit-control.local");
  });

  it("SEC-TEST-002 keeps a bounded request timeout for Plant Link probes", () => {
    expect(API_TIMEOUT_MS).toBe(5_000);
  });
});
