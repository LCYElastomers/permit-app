/**
 * SEC-TEST-003
 * Security objective: Session bearer material must not be written to durable localStorage.
 * Threat addressed: Longer-lived token retention on shared Getac tablets after browser storage inspection.
 * Limitation: Does not prove sessionStorage is inaccessible to malware in the same WebView process.
 */
import { describe, expect, it, beforeEach, afterEach, vi } from "vitest";

describe("security: session token storage boundary", () => {
  const memory = new Map<string, string>();

  beforeEach(() => {
    memory.clear();
    vi.stubGlobal("sessionStorage", {
      getItem: (key: string) => memory.get(key) ?? null,
      setItem: (key: string, value: string) => {
        memory.set(key, value);
      },
      removeItem: (key: string) => {
        memory.delete(key);
      },
    });
    vi.stubGlobal("localStorage", {
      getItem: () => {
        throw new Error("localStorage must not be used for session tokens");
      },
      setItem: () => {
        throw new Error("localStorage must not be used for session tokens");
      },
      removeItem: () => {
        throw new Error("localStorage must not be used for session tokens");
      },
    });
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    vi.resetModules();
  });

  it("SEC-TEST-003 stores and clears the bearer only in sessionStorage", async () => {
    const { storeSessionToken, readSessionToken } = await import("../../src/services/plantDirectory");
    storeSessionToken("test-token-redacted");
    expect(readSessionToken()).toBe("test-token-redacted");
    expect(memory.get("permit-control-session")).toBe("test-token-redacted");
    storeSessionToken(null);
    expect(readSessionToken()).toBeNull();
    expect(memory.has("permit-control-session")).toBe(false);
  });
});
