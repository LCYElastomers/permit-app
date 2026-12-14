import { readFileSync } from "node:fs";
import { describe, expect, it } from "vitest";

const screen = readFileSync("src/screens/AdministrationScreen.tsx", "utf8");
const css = readFileSync("src/index.css", "utf8");

function catalogPanelSource(): string {
  const start = screen.indexOf("function CatalogPanel");
  const end = screen.indexOf("function CatalogEditor");
  return screen.slice(start, end);
}

function catalogEditorSource(): string {
  const start = screen.indexOf("function CatalogEditor");
  const end = screen.indexOf("function PermitTypeList");
  return screen.slice(start, end);
}

describe("administration catalog list presentation", () => {
  it("shows the display name once and keeps the internal code off the row title", () => {
    const panel = catalogPanelSource();
    const titles = panel.match(/<strong>\{row\.name\}<\/strong>/g) ?? [];
    expect(titles).toEqual(["<strong>{row.name}</strong>"]);
    expect(panel).not.toContain("<span>{row.code}</span>");
    expect(panel).not.toContain("{row.name}{row.code}");
    expect(panel).toContain("{row.detail ? <p>{row.detail}</p> : null}");
    expect(panel).toContain("catalogStatusLabel(catalog, row.enabled)");
  });

  it("uses one catalog row for every administration catalog", () => {
    expect(screen.match(/<CatalogPanel /g)).toHaveLength(1);
    for (const title of ["Work Activities", "Hazards", "Controls", "PPE", "Fire Extinguishers", "Work Platforms", "Departments", "Areas", "Equipment", "Contractors", "Templates"]) {
      expect(screen).toContain(`title: "${title}"`);
    }
  });

  it("lets long names wrap in the shared row", () => {
    expect(css).toContain(".admin-row { grid-template-columns: minmax(0, 1fr) auto; }");
    expect(css).toContain(".admin-row-copy { min-width: 0; }");
    expect(css).toContain("overflow-wrap: anywhere;");
    expect(css).toMatch(/button\.admin-row[\s\S]*white-space: normal;/);
    expect(css).toContain(".composition-portrait .admin-row,\n.composition-landscape .admin-row");
    expect(css).toContain(".admin-row-copy strong");
    expect(css).toMatch(/\.admin-row-copy strong \{[\s\S]*font-weight: 600;/);
    expect(css).toMatch(/\.admin-row-copy strong \{[\s\S]*font-family: var\(--sans\);/);
  });

  it("keeps an existing catalog code read-only and still saves the original code", () => {
    const editor = catalogEditorSource();
    expect(editor).toContain('<summary>Technical</summary>');
    const technical = editor.slice(editor.indexOf('<summary>Technical</summary>'), editor.indexOf("</details>"));
    expect(technical).toContain('<p className="admin-technical-code">{row.code}</p>');
    expect(technical).not.toContain("onChange");
    expect(technical).not.toContain("<input");
    expect(editor).toContain("code: code || name");
    expect(editor).toContain('label="Enabled"');
    expect(editor).toContain("<option value=\"yes\">Yes</option>");
    expect(editor).toContain("<option value=\"no\">No</option>");
    expect(editor).toContain('label="Display order"');
  });
});
