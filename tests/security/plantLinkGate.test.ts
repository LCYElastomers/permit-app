/**
 * SEC-TEST-004
 * Security objective: Synchronization may start only when Plant Link is READY.
 * Threat addressed: Sync against unverified hosts / internet-only connectivity.
 * Related: docs/ARCHITECTURE.md connectivity rules; OWASP API Top 10 defense in depth.
 */
import { describe, expect, it } from "vitest";
import { syncMayStart } from "../../src/lib/connectivity";

describe("security: Plant Link sync gate", () => {
  it("SEC-TEST-004 allows sync only for ready", () => {
    expect(syncMayStart("ready")).toBe(true);
    expect(syncMayStart("checking")).toBe(false);
    expect(syncMayStart("unreachable")).toBe(false);
    expect(syncMayStart("api-online")).toBe(false);
  });
});
