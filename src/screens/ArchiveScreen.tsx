import { useMemo } from "react";
import { usePermits } from "../state/PermitStore";
import { bySort } from "../services/navigationContext";
import {
  DEFAULT_ARCHIVE_MATCH,
  DEFAULT_CLASSIFICATION_CATALOG,
  fromLegacyPermitType,
  isClassificationCode,
  matchesArchiveFilter,
  type ClassificationCode,
  type ClassificationMatchMode,
} from "../services/permitClassification";
import { kindFromServerPermitType } from "../services/generalWorkDraft";
import { kindShort } from "../workflow";
import { ScreenHead, StateMark } from "../components/ui";
import type { Permit } from "../types";

function heldClassifications(permit: Permit): ClassificationCode[] {
  if (permit.classifications?.length) {
    return permit.classifications.filter(isClassificationCode);
  }
  return fromLegacyPermitType(
    permit.kind === "hot-work"
      ? "HOT_WORK"
      : permit.kind === "confined-space"
        ? "CONFINED_SPACE"
        : permit.kind === "opening-blinding"
          ? "OPENING_BLINDING"
          : permit.kind === "excavation"
            ? "EXCAVATION"
            : permit.kind === "live-electrical"
              ? "LIVE_ELECTRICAL"
              : "GENERAL_WORK",
  ).applicable.map((item) => item.code);
}

export function ArchiveScreen() {
  const { permits, openPermit, listMemory, patchListMemory } = usePermits();
  const memory = listMemory("archive");
  const query = memory.query;
  const classifications = memory.classifications ?? [];
  const matchMode: ClassificationMatchMode = memory.classificationMatch ?? DEFAULT_ARCHIVE_MATCH;
  const area = memory.area;
  const year = memory.year;
  const status = memory.status;
  const company = memory.company;

  const archived = useMemo(
    () => permits.filter((permit) => permit.status === "closed" || permit.status === "expired"),
    [permits],
  );

  const areas = unique(archived.map((permit) => permit.area));
  const years = unique(archived.map((permit) => String(permit.year))).sort((a, b) => b.localeCompare(a));
  const companies = unique(archived.map((permit) => permit.company));
  const statuses = unique(archived.map((permit) => permit.status));

  const filtered = archived
    .filter((permit) => {
      if (!matchesArchiveFilter(heldClassifications(permit), classifications.filter(isClassificationCode), matchMode)) {
        return false;
      }
      if (area && permit.area !== area) return false;
      if (year && String(permit.year) !== year) return false;
      if (status && permit.status !== status) return false;
      if (company && permit.company !== company) return false;
      const q = query.trim().toLowerCase();
      if (!q) return true;
      const hay = [
        permit.id,
        permit.equipment,
        permit.location,
        permit.workOrder,
        permit.work,
        permit.jobDescription,
        permit.company,
        permit.area,
        ...heldClassifications(permit),
      ]
        .join(" ")
        .toLowerCase();
      return hay.includes(q);
    })
    .slice()
    .sort((a, b) => bySort(memory.sort, a, b));

  const toggleClassification = (code: ClassificationCode) => {
    const next = classifications.includes(code)
      ? classifications.filter((item) => item !== code)
      : [...classifications, code];
    patchListMemory("archive", { classifications: next, kind: "" });
  };

  return (
    <div className="screen fill">
      <ScreenHead kicker="PERMITS" title="Archive" meta={`${filtered.length} OF ${archived.length}`} />
      <div className="filters">
        <label className="filter search">
          <span>Search</span>
          <input
            value={query}
            onChange={(event) => patchListMemory("archive", { query: event.target.value })}
            placeholder="Search permit ID, equipment, work order, scope..."
          />
        </label>
        <label className="filter">
          <span>Match mode</span>
          <select
            value={matchMode}
            onChange={(event) => patchListMemory("archive", { classificationMatch: event.target.value as ClassificationMatchMode })}
          >
            <option value="MATCH_ANY">Match any classification</option>
            <option value="MATCH_ALL">Match all classifications</option>
          </select>
        </label>
        <div className="filter classification-filter">
          <span>Classifications</span>
          <div className="choice-grid compact">
            {DEFAULT_CLASSIFICATION_CATALOG.filter((item) => item.enabled).map((item) => {
              const selected = classifications.includes(item.code);
              return (
                <button
                  key={item.code}
                  type="button"
                  className={selected ? "toggle on" : "toggle"}
                  aria-pressed={selected}
                  onClick={() => toggleClassification(item.code)}
                >
                  <span className="toggle-mark" aria-hidden="true" />
                  <span className="toggle-label">{item.name}</span>
                </button>
              );
            })}
          </div>
        </div>
        <label className="filter">
          <span>Area</span>
          <select value={area} onChange={(event) => patchListMemory("archive", { area: event.target.value })}>
            <option value="">All</option>
            {areas.map((item) => (
              <option key={item}>{item}</option>
            ))}
          </select>
        </label>
        <label className="filter">
          <span>Year</span>
          <select value={year} onChange={(event) => patchListMemory("archive", { year: event.target.value })}>
            <option value="">All</option>
            {years.map((item) => (
              <option key={item}>{item}</option>
            ))}
          </select>
        </label>
        <label className="filter">
          <span>Status</span>
          <select value={status} onChange={(event) => patchListMemory("archive", { status: event.target.value })}>
            <option value="">All</option>
            {statuses.map((item) => (
              <option key={item} value={item}>
                {item === "closed" ? "Closed" : "Expired"}
              </option>
            ))}
          </select>
        </label>
        <label className="filter">
          <span>Company</span>
          <select value={company} onChange={(event) => patchListMemory("archive", { company: event.target.value })}>
            <option value="">All</option>
            {companies.map((item) => (
              <option key={item}>{item}</option>
            ))}
          </select>
        </label>
      </div>
      <div className="table-scroll">
        <table className="reg">
          <thead>
            <tr>
              <th>Permit</th>
              <th>Type</th>
              <th>Area / Equipment</th>
              <th>Work Order</th>
              <th>Scope</th>
              <th>Company</th>
              <th>Issued</th>
              <th>Closed</th>
              <th>Status</th>
            </tr>
          </thead>
          <tbody>
            {filtered.length === 0 ? (
              <tr>
                <td colSpan={9} className="empty-cell">
                  No archive records match.
                </td>
              </tr>
            ) : (
              filtered.map((permit) => (
                <tr
                  key={permit.id}
                  tabIndex={0}
                  onClick={() => openPermit(permit.id, "archive", true)}
                  onKeyDown={(event) => {
                    if (event.key === "Enter" || event.key === " ") {
                      event.preventDefault();
                      openPermit(permit.id, "archive", true);
                    }
                  }}
                >
                  <td className="mono">{permit.id}</td>
                  <td>{archiveTypeLabel(permit)}</td>
                  <td>
                    {permit.area}
                    <div className="mono muted">{permit.equipment || permit.location}</div>
                  </td>
                  <td className="mono">{permit.workOrder}</td>
                  <td>{permit.work || permit.jobDescription}</td>
                  <td>{permit.company}</td>
                  <td>{permit.issued}</td>
                  <td>{permit.closed}</td>
                  <td>
                    <StateMark status={permit.status} />
                  </td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </div>
    </div>
  );
}

function archiveTypeLabel(permit: Permit): string {
  const held = heldClassifications(permit);
  if (held.length <= 1) return kindShort(permit.kind);
  return held.map((code) => kindShort(kindFromServerPermitType(code))).join(" / ");
}

function unique(values: string[]): string[] {
  return [...new Set(values.filter(Boolean))];
}
