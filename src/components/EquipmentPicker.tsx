import { useDeferredValue, useEffect, useState } from "react";
import { listCachedEquipment, searchEquipment, type EquipmentRecord } from "../services/equipment";

type Mode = "search" | "manual";

export function EquipmentPicker({
  value,
  onChange,
}: {
  value: string;
  onChange: (equipmentTag: string, selected?: EquipmentRecord | null) => void;
}) {
  const [mode, setMode] = useState<Mode>("search");
  const [query, setQuery] = useState(value);
  const [catalog, setCatalog] = useState<EquipmentRecord[]>([]);
  const [loaded, setLoaded] = useState(false);
  const deferred = useDeferredValue(query.trim());

  useEffect(() => {
    let active = true;
    void listCachedEquipment()
      .then((rows) => {
        if (!active) return;
        setCatalog(rows);
        setLoaded(true);
      })
      .catch(() => {
        if (!active) return;
        setCatalog([]);
        setLoaded(true);
      });
    return () => {
      active = false;
    };
  }, []);

  useEffect(() => {
    if (mode === "manual") setQuery(value);
  }, [mode, value]);

  const matches = searchEquipment(catalog, deferred);
  const emptyCatalog = loaded && catalog.length === 0;

  if (mode === "manual") {
    return (
      <label className="form-field">
        <span>Equipment / tag</span>
        <input
          type="text"
          className="mono-input"
          value={value}
          onChange={(event) => onChange(event.target.value, null)}
        />
        <button type="button" className="linkish" onClick={() => setMode("search")}>
          Search plant equipment catalog
        </button>
      </label>
    );
  }

  return (
    <div className="form-field equipment-picker">
      <span>Equipment / tag</span>
      <input
        type="text"
        className="mono-input"
        value={query}
        placeholder={emptyCatalog ? "Catalog not synchronized — type a tag" : "Search equipment number or description"}
        onChange={(event) => {
          const next = event.target.value;
          setQuery(next);
          onChange(next, null);
        }}
      />
      {emptyCatalog ? (
        <p className="field-help">Plant equipment has not been cached on this device yet. Manual entry remains available.</p>
      ) : matches.length > 0 && deferred ? (
        <ul className="equipment-picker-results" role="listbox">
          {matches.map((row) => (
            <li key={row.id}>
              <button
                type="button"
                className="equipment-picker-option"
                onClick={() => {
                  setQuery(row.equipmentNumber);
                  onChange(row.equipmentNumber, row);
                }}
              >
                <strong className="mono">{row.equipmentNumber}</strong>
                <span>{row.description || "No description"}</span>
                {row.functLocation ? <em>{row.functLocation}</em> : null}
              </button>
            </li>
          ))}
        </ul>
      ) : null}
      <button
        type="button"
        className="linkish"
        onClick={() => {
          setMode("manual");
          onChange(value || query, null);
        }}
      >
        Not in list — enter tag manually
      </button>
    </div>
  );
}
