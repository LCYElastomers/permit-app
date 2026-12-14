import { readFileSync } from "node:fs";
import { describe, expect, it } from "vitest";
import {
  activeCompanyDisplay,
  CONFIRMED_DEPARTMENT_CODES,
  DEFAULT_DEPARTMENTS,
  getDepartmentsCatalog,
  lcyCompanyLabel,
} from "../src/services/conditionalForm";
import { emptyDraft, preparationGaps } from "../src/workflow";
import { readinessFromDraft } from "../src/services/readinessIssues";

describe("company type and confirmed departments", () => {
  it("exposes exactly four confirmed LCY departments", () => {
    expect(DEFAULT_DEPARTMENTS.map((item) => item.name)).toEqual([
      "Mechanical",
      "Civil",
      "I&E",
      "Engineering",
    ]);
    expect(getDepartmentsCatalog()).toHaveLength(4);
    expect(CONFIRMED_DEPARTMENT_CODES).toEqual(new Set(["MECH", "CIVIL", "IE", "ENG"]));
  });

  it("lets each confirmed department produce an LCY company label", () => {
    expect(lcyCompanyLabel("MECH")).toBe("LCY - Mechanical");
    expect(lcyCompanyLabel("CIVIL")).toBe("LCY - Civil");
    expect(lcyCompanyLabel("IE")).toBe("LCY - I&E");
    expect(lcyCompanyLabel("ENG")).toBe("LCY - Engineering");
  });

  it("requires Department for LCY and Contractor Company for contractors", () => {
    const lcy = {
      ...emptyDraft(),
      companyType: "LCY" as const,
      company: "LCY",
      area: "Unit 2",
      place: "P-210",
      description: "Inspect",
      workOrder: "WO-1",
      requester: "A",
      craft: "B",
      plannedStart: "15:00",
      plannedEnd: "19:00",
      hazards: ["heat"],
      controls: ["PPE"],
      fields: { ppe: "Hard hat" },
    };
    expect(preparationGaps(lcy)).toContain("Department");
    expect(preparationGaps({ ...lcy, fields: { ...lcy.fields, departmentCode: "MECH" }, company: "LCY - Mechanical" })).not.toContain("Department");

    const contractor = {
      ...emptyDraft(),
      companyType: "Contractor" as const,
      company: "",
      area: "Unit 2",
      place: "P-210",
      description: "Inspect",
      workOrder: "WO-1",
      requester: "A",
      craft: "B",
      plannedStart: "15:00",
      plannedEnd: "19:00",
      hazards: ["heat"],
      controls: ["PPE"],
      fields: { ppe: "Hard hat" },
    };
    expect(preparationGaps(contractor)).toContain("Contractor Company");
    expect(
      preparationGaps({
        ...contractor,
        company: "Gulf Mechanical",
        fields: { ...contractor.fields, contractorCompany: "Gulf Mechanical" },
      }),
    ).not.toContain("Contractor Company");
  });

  it("preserves inactive company values when switching type for readiness", () => {
    const draft = {
      ...emptyDraft(),
      companyType: "Contractor" as const,
      company: "Baytown Fab",
      fields: {
        ppe: "Hard hat",
        departmentCode: "CIVIL",
        contractorCompany: "Baytown Fab",
      },
    };
    expect(activeCompanyDisplay(draft)).toBe("Baytown Fab");
    const asLcy = { ...draft, companyType: "LCY" as const, company: lcyCompanyLabel("CIVIL") };
    expect(activeCompanyDisplay(asLcy)).toBe("LCY - Civil");
    expect(asLcy.fields.contractorCompany).toBe("Baytown Fab");
    expect(activeCompanyDisplay({ ...asLcy, companyType: "Contractor" as const })).toBe("Baytown Fab");
  });

  it("routes Final Permit Check company gaps to step 0", () => {
    const missingDept = readinessFromDraft({
      ...emptyDraft(),
      companyType: "LCY",
      company: "",
    });
    expect(missingDept.find((item) => item.code === "DEPARTMENT")).toMatchObject({
      label: "Department",
      status: "REQUIRED",
      step: 0,
    });

    const missingContractor = readinessFromDraft(emptyDraft());
    expect(missingContractor.find((item) => item.code === "CONTRACTOR_COMPANY")).toMatchObject({
      label: "Contractor Company",
      status: "REQUIRED",
      step: 0,
    });
  });

  it("uses Department picker for LCY and free-text contractor company in New Permit", () => {
    const screen = readFileSync("src/screens/NewPermit.tsx", "utf8");
    expect(screen).toContain('label="Department"');
    expect(screen).toContain("Enter contractor company name");
    expect(screen).toContain("contractorCompany");
    expect(screen).not.toContain('from "../data/mock"');
    expect(screen).not.toContain("Or enter contractor manually");
    expect(screen).not.toContain("COMPANIES");
  });
});
