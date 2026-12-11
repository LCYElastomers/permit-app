import { describe, expect, it } from "vitest";
import {
  DEFAULT_ARCHIVE_MATCH,
  displayPermitTitle,
  fromLegacyPermitType,
  matchesArchiveFilter,
  resolveClassifications,
} from "../src/services/permitClassification";

describe("permit classification foundation", () => {
  it("defaults to GENERAL WORK and never emits COMBINED WORK", () => {
    const set = resolveClassifications([]);
    expect(set.primary).toBe("GENERAL_WORK");
    expect(displayPermitTitle(set)).toBe("GENERAL WORK PERMIT");
    expect(displayPermitTitle(set)).not.toContain("COMBINED");
  });

  it("orders specialties by catalog rank, not selection order", () => {
    const set = resolveClassifications(["LIVE_ELECTRICAL", "HOT_WORK", "CONFINED_SPACE"]);
    expect(set.primary).toBe("HOT_WORK");
    expect(displayPermitTitle(set)).toBe("HOT WORK / CONFINED SPACE / LIVE ELECTRICAL PERMIT");
    expect(displayPermitTitle(set)).not.toContain("GENERAL WORK");
  });

  it("supports MATCH_ANY and MATCH_ALL archive filters", () => {
    const held = ["HOT_WORK", "CONFINED_SPACE"] as const;
    expect(matchesArchiveFilter([...held], ["HOT_WORK"], DEFAULT_ARCHIVE_MATCH)).toBe(true);
    expect(matchesArchiveFilter([...held], ["EXCAVATION"], "MATCH_ANY")).toBe(false);
    expect(matchesArchiveFilter([...held], ["HOT_WORK", "CONFINED_SPACE"], "MATCH_ALL")).toBe(true);
    expect(matchesArchiveFilter([...held], ["HOT_WORK", "EXCAVATION"], "MATCH_ALL")).toBe(false);
  });

  it("backfills legacy single PermitType without reinterpretation", () => {
    const set = fromLegacyPermitType("EXCAVATION");
    expect(set.primary).toBe("EXCAVATION");
    expect(displayPermitTitle(set)).toBe("EXCAVATION PERMIT");
  });
});
