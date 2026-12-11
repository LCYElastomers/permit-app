import { encodeYesNo, parseYesNo } from "../services/conditionalForm";

interface YesNoControlProps {
  label: string;
  value: string | undefined;
  onChange: (value: string) => void;
  required?: boolean;
  help?: string;
}

/** Explicit Yes/No — unanswered stays distinct from No (null vs false). */
export function YesNoControl({ label, value, onChange, required, help }: YesNoControlProps) {
  const parsed = parseYesNo(value);
  return (
    <div className="form-field span-2 yes-no-field">
      <span>
        {label}
        {required ? " *" : ""}
      </span>
      <div className="yes-no-switch" role="group" aria-label={label}>
        <button
          type="button"
          className={parsed === true ? "on" : ""}
          aria-pressed={parsed === true}
          onClick={() => onChange(encodeYesNo(true))}
        >
          YES
        </button>
        <button
          type="button"
          className={parsed === false ? "on" : ""}
          aria-pressed={parsed === false}
          onClick={() => onChange(encodeYesNo(false))}
        >
          NO
        </button>
      </div>
      <div className="yes-no-state mono">
        {parsed === null ? "UNANSWERED" : parsed ? "YES" : "NO"}
      </div>
      {help ? <p className="field-help">{help}</p> : null}
    </div>
  );
}
