import { readFileSync } from "node:fs";
import { describe, expect, it } from "vitest";
import { screenLabel } from "../src/workflow";

const source = (path: string) => readFileSync(new URL(path, import.meta.url), "utf8");

describe("navigation shell", () => {
  it("keeps one operations list and leaves permit status routes in place", () => {
    const shell = source("../src/components/Shell.tsx");
    expect(shell).toContain('label: "Permits"');
    expect(shell).toContain('label: "Command Center"');
    expect(shell).toContain('label: "Drafts"');
    expect(shell).toContain('label: "Archive"');
    expect(shell).not.toContain('label: "Active Permits"');
    expect(shell).not.toContain('label: "Pending Review"');
    expect(shell).not.toContain('label: "Users"');
    expect(shell).toContain('screen === "pending"');
    expect(shell).toContain('screen === "suspended"');
    expect(shell).toContain('label: "DRAFTS"');
    expect(shell).toContain("IdentityMenu");
    expect(screenLabel("pending")).toBe("Permits");
    expect(screenLabel("active")).toBe("Permits");
  });

  it("opens the unified permit workflow without a six-type chooser", () => {
    const workflow = source("../src/screens/NewPermit.tsx");
    expect(workflow).not.toContain("Select Permit Type");
    expect(workflow).not.toContain("Change permit type");
    expect(workflow).not.toContain("TypeChooser");
    expect(workflow).toContain("WORK ACTIVITIES");
    expect(workflow).toContain("draftDisplayTitle");
    expect(workflow).toContain("PERMIT READINESS");
    const detail = source("../src/screens/PermitDetail.tsx");
    const authorization = source("../src/components/AuthorizationPanel.tsx");
    expect(detail).toContain("<AuthorizationPanel");
    expect(authorization).toContain("Next action");
  });
});
