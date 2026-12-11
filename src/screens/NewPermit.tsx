import { useEffect, useRef, useState } from "react";
import { contractors } from "../data/mock";
import { plantClock } from "../plantClock";
import { areaIdForName, areaPickerMessage, areaSelection } from "../services/areas";
import { focusSpecifyAreaField, formatAreaLabel, isOtherArea, OTHER_AREA_DESCRIPTION_MAX } from "../services/plantAreas";
import { PICKER_SEARCH_MINIMUM } from "../services/picker";
import { catalogLabel } from "../services/catalogLabels";
import { useAreaCatalog } from "../services/useAreaCatalog";
import { useDevice } from "../services/device";
import { localDraftLabel, submitLocalPermit } from "../services/generalWorkDraft";
import { useIdentity } from "../services/identity";
import { describePermitSave } from "../services/syncStatus";
import { draftDocumentTarget, documentActionPlacement } from "../services/permitDocumentActions";
import { localFailureMessage, logLocalSaveFailure } from "../services/localStore";
import { readinessFromDraft } from "../services/readinessIssues";
import {
  applicableDetailFields,
  applyActivityChange,
  draftDisplayTitle,
  unresolvedActivities,
  WORK_ACTIVITIES,
} from "../services/workActivities";
import {
  DEFAULT_ADDITIONAL_PPE,
  DEFAULT_DEPARTMENTS,
  DEFAULT_FIRE_EXTINGUISHERS,
  DEFAULT_MATERIALS,
  DEFAULT_PLANT_STANDARD_PPE,
  evaluateRequirements,
  getDepartmentsCatalog,
  getFireExtinguisherCatalog,
  getMaterialsCatalog,
  getPpeCatalog,
  multiSelectValues,
  retainHiddenAnswers,
  toggleMultiSelect,
  visibleFieldDefinitions,
  type PublishedFieldDefinition,
} from "../services/conditionalForm";
import { usePermits } from "../state/PermitStore";
import type { PermitDraft } from "../types";
import {
  CONTROLS,
  HAZARDS,
  STEPS,
  authorizationRoles,
  canSubmitForReview,
  issueBlockers,
  preparationGaps,
  toggleItem,
} from "../workflow";
import { useComposition } from "../components/Composition";
import { PermitDocumentActions } from "../components/PermitDocumentActions";
import { EquipmentPicker } from "../components/EquipmentPicker";
import { YesNoControl } from "../components/YesNoControl";
import { Field, Section, TouchSelect } from "../components/ui";
import { ContextualBack } from "../components/ContextualBack";
const COMPANIES = contractors.filter((item) => item.name !== "LCY").map((item) => item.name);

export function NewPermit() {
  const { form, updateForm, saveDraft, resetForm, originSnapshot } = usePermits();
  const catalog = useAreaCatalog();
  const composition = useComposition();
  const { link } = useDevice();
  const identity = useIdentity();
  const [saveError, setSaveError] = useState("");
  const [saving, setSaving] = useState(false);
  const savingRef = useRef(false);
  const [signError, setSignError] = useState("");
  const blockers = issueBlockers(form);
  const step = STEPS[form.step] ?? STEPS[0];
  const saveLine = saveError || describePermitSave(form, link.link);
  const title = draftDisplayTitle(form);

  const patch = (partial: Partial<PermitDraft>) => {
    updateForm((current) => ({ ...current, ...partial }));
  };

  useEffect(() => {
    if (catalog.status !== "ready" || form.areaId || !form.area) return;
    const areaId = areaIdForName(catalog.areas, form.area);
    if (!areaId) return;
    updateForm((current) => (current.areaId ? current : { ...current, areaId }));
  }, [catalog, form.area, form.areaId, updateForm]);

  useEffect(() => {
    const user = identity.user;
    if (!user || form.id) return;
    if (form.names.authorizer?.trim()) return;
    updateForm((current) => {
      if (current.id || current.names.authorizer?.trim()) return current;
      return {
        ...current,
        names: { ...current.names, authorizer: user.displayName },
      };
    });
  }, [identity.user, form.id, form.names.authorizer, updateForm]);

  const setField = (key: string, value: string) => {
    updateForm((current) => ({ ...current, fields: { ...current.fields, [key]: value } }));
  };

  return (
    <div className="screen fill workflow">
      <>
      {originSnapshot?.captured ? <ContextualBack permitNumber={form.permitNumber ?? undefined} /> : null}
      <div className="steps">
        {STEPS.map((item, index) => (
          <button
            key={item.num}
            type="button"
            className={form.step === index ? "step current" : index < form.step ? "step done" : "step"}
            onClick={() => patch({ step: index })}
          >
            <span className="step-num">{item.num}</span>
            <span className="step-label">{item.label === "PERMIT DETAILS" ? "DETAILS" : item.label}</span>
          </button>
        ))}
      </div>
      <div className="field-progress">
        <div className="field-progress-count">
          {form.step + 1} OF {STEPS.length}
        </div>
        <div className="field-progress-name">{step.label}</div>
        <div className="field-progress-marks" aria-hidden="true">
          {STEPS.map((item, index) => (
            <span key={item.num} className={index === form.step ? "current" : index < form.step ? "done" : ""} />
          ))}
        </div>
      </div>

      <div className="kind-bar">
        <div className="kind-meta mono">
          {title}
          {" · "}
          {form.permitNumber ? form.permitNumber : form.id ? `LOCAL DRAFT ${localDraftLabel(form.id)}` : "UNSAVED"}
        </div>
        <button type="button" className="btn btn-ghost" onClick={() => { resetForm(); setSaveError(""); }}>
          Clear
        </button>
        {documentActionPlacement(composition) === "toolbar" ? (
          <PermitDocumentActions target={draftDocumentTarget(form)} placement="toolbar" />
        ) : null}
      </div>

      {form.id ? (
        <section className="document-actions" aria-label="Permit document">
          <div className="stop-mark">
            <strong>DRAFT</strong>
            <span>NOT AUTHORIZED FOR WORK</span>
          </div>
          <p>A printed copy of this draft does not authorize work.</p>
          {form.permitNumber ? null : <p>Print and export are available after the plant record assigns a permit number.</p>}
        </section>
      ) : null}
      {documentActionPlacement(composition) === "documents" && form.id ? (
        <PermitDocumentActions target={draftDocumentTarget(form)} placement="documents" />
      ) : null}

      {form.preserveWorkingState ? (
        <p className="field-note">This permit uses a saved format this version cannot edit. The original record was not changed.</p>
      ) : null}
      <div className="workflow-stage">
        <div className="workflow-main">
          <p className="step-purpose">{STEP_PURPOSE[form.step]}</p>
          {form.step === 0 && <ScopeStep form={form} patch={patch} catalog={catalog} />}
          {form.step === 1 && (
            <ChoiceStep
              index="02"
              title="HAZARDS"
              options={HAZARDS}
              selected={form.hazards}
              onToggle={(value) => {
                const hazards = toggleItem(form.hazards, value);
                const previous = evaluateRequirements(form).visibleFields;
                const nextDraft = { ...form, hazards };
                const next = evaluateRequirements(nextDraft).visibleFields;
                patch({ hazards, ...retainHiddenAnswers(form, previous, next) });
              }}
              otherKey="other"
              otherLabel="Other hazard"
              otherValue={form.fields.otherHazard ?? ""}
              onOther={(value) => setField("otherHazard", value)}
            />
          )}
          {form.step === 2 && (
            <ChoiceStep
              index="03"
              title="CONTROLS"
              options={CONTROLS}
              selected={form.controls}
              onToggle={(value) => patch({ controls: toggleItem(form.controls, value) })}
              otherKey="other controls"
              otherLabel="Other controls"
              otherValue={form.fields.otherControl ?? ""}
              onOther={(value) => setField("otherControl", value)}
            />
          )}
          {form.step === 3 && <DetailStep form={form} setField={setField} patch={patch} />}
          {form.step === 4 && <FinalPermitCheck form={form} onOpen={(index) => patch({ step: index })} />}
          {form.step === 5 && (
            <AuthorizationStep form={form} link={link.link} signError={signError} setSignError={setSignError} onOpen={(index) => patch({ step: index })} />
          )}
        </div>
        <aside className="workflow-context">
          <div className="kicker">THIS DRAFT</div>
          <div className="context-id mono">
            {form.permitNumber ? form.permitNumber : form.id ? `LOCAL DRAFT ${localDraftLabel(form.id)}` : "UNSAVED"}
          </div>
          <p>{title}</p>
          <p>{formatAreaLabel(form.area, form.otherAreaDescription) || "Area not selected"}</p>
          <p className="mono">{form.place || "No equipment tag"}</p>
          <p>
            {form.hazards.length} hazards · {form.controls.length} controls
          </p>
          {form.step >= 4 && blockers.length > 0 ? (
            <p>{blockers.length} items outstanding before issue</p>
          ) : null}
        </aside>
      </div>

      <footer className="workflow-foot">
        <button
          type="button"
          className="btn btn-ghost btn-back"
          disabled={form.step === 0}
          onClick={() => patch({ step: Math.max(0, form.step - 1) })}
        >
          Back
        </button>
        {saveLine ? (
          <p className={saveError ? "save-status foot-save is-failed" : "save-status foot-save"}>{saveLine}</p>
        ) : (
          <span className="foot-save" />
        )}
        <div className="foot-actions">
          <button
            type="button"
            className="btn btn-save"
            disabled={saving}
            onClick={() => {
              if (savingRef.current) return;
              savingRef.current = true;
              setSaving(true);
              setSaveError("");
              void saveDraft()
                .catch((error: unknown) => {
                  logLocalSaveFailure("save_draft", form, error);
                  setSaveError(localFailureMessage(error));
                })
                .finally(() => {
                  savingRef.current = false;
                  setSaving(false);
                });
            }}
          >
            {form.id ? "Save Changes" : "Save Draft"}
          </button>
          {form.step < 5 ? (
            <button type="button" className="btn btn-next" onClick={() => patch({ step: form.step + 1 })}>
              Continue
            </button>
          ) : form.lifecycleStatus === "PENDING_REVIEW" ? null : (
            <button
              type="button"
              className="btn btn-next"
              disabled={!canSubmitForReview(form) || saving}
              onClick={() => {
                if (savingRef.current) return;
                if (!canSubmitForReview(form)) {
                  const gaps = preparationGaps(form);
                  setSaveError(gaps.length > 0 ? `PERMIT NOT READY. Complete: ${gaps.join(", ")}.` : "PERMIT NOT READY.");
                  return;
                }
                savingRef.current = true;
                setSaving(true);
                setSaveError("");
                void saveDraft()
                  .then((saved) => submitLocalPermit(saved.id, identity.user?.id))
                  .then((saved) => {
                    updateForm(() => saved);
                    setSaveError("");
                  })
                  .catch((error: unknown) => {
                    logLocalSaveFailure("submit_for_review", form, error);
                    setSaveError(localFailureMessage(error));
                  })
                  .finally(() => {
                    savingRef.current = false;
                    setSaving(false);
                  });
              }}
            >
              Send prepared Permit
            </button>
          )}
        </div>
      </footer>
      </>
    </div>
  );
}

function AreaNote({ form, catalog }: { form: PermitDraft; catalog: ReturnType<typeof useAreaCatalog> }) {
  if (catalog.status === "loading") return <p className="field-note">Loading areas.</p>;
  if (catalog.status === "storage-failed") {
    return <p className="field-note">Local permit data is unavailable on this device.</p>;
  }
  if (catalog.status === "unsynchronized") {
    return <p className="field-note">Area reference data has not been synchronized.</p>;
  }
  if (catalog.areas.length === 0) return <p className="field-note">No areas are configured.</p>;
  const known = catalog.areas.some((area) => area.id === form.areaId || area.name === form.area);
  if (form.area && !known) return <p className="field-note">Saved area is not in the current reference list.</p>;
  return null;
}

function ScopeStep({
  form,
  patch,
  catalog,
}: {
  form: PermitDraft;
  patch: (partial: Partial<PermitDraft>) => void;
  catalog: ReturnType<typeof useAreaCatalog>;
}) {
  const areas = catalog.status === "ready" ? catalog.areas : [];
  const selected = areas.some((area) => area.id === form.areaId) ? form.areaId : "";
  const unresolved = unresolvedActivities(form.activities ?? []);
  return (
    <Section index="01" title="SCOPE">
      <div className="form-grid">
        <div className="form-field">
          <span>Permit title</span>
          <div className="readonly-value">{draftDisplayTitle(form)}</div>
        </div>
        <TouchSelect
          label="Area"
          value={selected}
          placeholder="Select area"
          searchable={areas.length >= PICKER_SEARCH_MINIMUM}
          emptyMessage={areaPickerMessage(catalog)}
          options={areas.map((area) => ({ id: area.id, label: area.name }))}
          onChange={(id) => {
            const next = areaSelection(areas, id);
            patch({
              ...next,
              otherAreaDescription: isOtherArea(next.area) ? form.otherAreaDescription : "",
            });
          }}
        />
        <AreaNote form={form} catalog={catalog} />
        {isOtherArea(form.area) ? (
          <label className="form-field" htmlFor="specify-area">
            <span>Specify Area</span>
            <input
              id="specify-area"
              type="text"
              value={form.otherAreaDescription}
              maxLength={OTHER_AREA_DESCRIPTION_MAX}
              onChange={(event) => patch({ otherAreaDescription: event.target.value })}
              required
            />
          </label>
        ) : null}
        <EquipmentPicker
          value={form.place}
          onChange={(equipmentTag) => patch({ place: equipmentTag })}
        />
        <label className="form-field">
          <span>Work order</span>
          <input type="text" className="mono-input" value={form.workOrder} onChange={(event) => patch({ workOrder: event.target.value })} />
        </label>
        <label className="form-field span-2">
          <span>Describe the work</span>
          <textarea value={form.description} onChange={(event) => patch({ description: event.target.value })} />
        </label>
        <div className="form-field">
          <span>Company type</span>
          <div className="kind-switch compact">
            <button
              type="button"
              className={form.companyType === "LCY" ? "on" : ""}
              onClick={() => patch({ companyType: "LCY", company: "LCY" })}
            >
              LCY
            </button>
            <button
              type="button"
              className={form.companyType === "Contractor" ? "on" : ""}
              onClick={() =>
                patch({
                  companyType: "Contractor",
                  company: form.company === "LCY" ? "" : form.company,
                })
              }
            >
              Contractor
            </button>
          </div>
        </div>
        {form.companyType === "LCY" ? (
          <>
            <TouchSelect
              label="Department"
              value={form.fields.departmentCode ?? ""}
              placeholder="Select department"
              options={(getDepartmentsCatalog().length ? getDepartmentsCatalog() : DEFAULT_DEPARTMENTS).map((item) => ({
                id: item.code,
                label: item.isPlaceholder ? `${item.name} · UNCONFIRMED` : item.name,
              }))}
              onChange={(id) => {
                const dept = (getDepartmentsCatalog().length ? getDepartmentsCatalog() : DEFAULT_DEPARTMENTS).find((item) => item.code === id);
                patch({
                  company: dept ? `LCY - ${dept.name}` : "LCY",
                  fields: {
                    ...form.fields,
                    departmentCode: id,
                    departmentOther: id === "OTHER" ? form.fields.departmentOther ?? "" : "",
                  },
                });
              }}
            />
            {(form.fields.departmentCode ?? "") === "OTHER" ? (
              <label className="form-field">
                <span>Specify department</span>
                <input
                  type="text"
                  value={form.fields.departmentOther ?? ""}
                  onChange={(event) =>
                    patch({
                      company: event.target.value.trim() ? `LCY - ${event.target.value.trim()}` : "LCY",
                      fields: { ...form.fields, departmentOther: event.target.value },
                    })
                  }
                />
              </label>
            ) : null}
          </>
        ) : (
          <>
            <TouchSelect
              label="Contractor company"
              value={COMPANIES.includes(form.company) ? form.company : ""}
              placeholder="Select company"
              options={COMPANIES.map((company) => ({ id: company, label: company }))}
              onChange={(id) => patch({ company: id, fields: { ...form.fields, contractorManual: "" } })}
            />
            <label className="form-field">
              <span>Or enter contractor manually</span>
              <input
                type="text"
                value={form.fields.contractorManual ?? (COMPANIES.includes(form.company) ? "" : form.company)}
                onChange={(event) =>
                  patch({
                    company: event.target.value,
                    fields: { ...form.fields, contractorManual: event.target.value },
                  })
                }
              />
            </label>
          </>
        )}
        <label className="form-field">
          <span>Requester</span>
          <input type="text" value={form.requester} onChange={(event) => patch({ requester: event.target.value })} />
        </label>
        <label className="form-field">
          <span>Craft / permit receiver</span>
          <input type="text" value={form.craft} onChange={(event) => patch({ craft: event.target.value })} />
        </label>
        {form.names.authorizer ? (
          <div className="form-field">
            <span>Permit authorizer</span>
            <div className="readonly-value">{form.names.authorizer}</div>
          </div>
        ) : null}
        <div className="form-pair">
          <label className="form-field">
            <span>Planned start</span>
            <input className="mono-input" type="time" value={form.plannedStart} onChange={(event) => patch({ plannedStart: event.target.value })} />
          </label>
          <label className="form-field">
            <span>Planned expiration</span>
            <input className="mono-input" type="time" value={form.plannedEnd} onChange={(event) => patch({ plannedEnd: event.target.value })} />
          </label>
        </div>
      </div>
      <div className="exclusion-block">
        <div className="subhead">WORK ACTIVITIES</div>
        <p className="field-help">Does the work involve any of the following?</p>
        <div className="choice-grid">
          {WORK_ACTIVITIES.map((activity) => {
            const selected = (form.activities ?? []).includes(activity.code);
            return (
              <button
                key={activity.code}
                type="button"
                className={selected ? "toggle on" : "toggle"}
                aria-pressed={selected}
                onClick={() => patch(applyActivityChange(form, toggleItem(form.activities ?? [], activity.code)))}
              >
                <span className="toggle-mark" aria-hidden="true" />
                <span className="toggle-label">{activity.label}</span>
                <span className="toggle-state">{selected ? "SELECTED" : "OPEN"}</span>
              </button>
            );
          })}
        </div>
        {unresolved.length > 0 ? (
          <p className="field-note">
            {unresolved.map((item) => item.label).join(" and ")}
            {" "}
            {unresolved.length === 1 ? "is" : "are"} recorded for review. Final specialty mapping requires confirmed plant policy.
          </p>
        ) : null}
      </div>
    </Section>
  );
}

function DetailStep({
  form,
  setField,
  patch,
}: {
  form: PermitDraft;
  setField: (key: string, value: string) => void;
  patch: (partial: Partial<PermitDraft>) => void;
}) {
  const published = visibleFieldDefinitions(form);
  const legacy = applicableDetailFields(form).filter((item) => {
    if (item.key === "heightControls") return false; // WaH comes from hazards via published pack
    if (item.key === "ppe" || item.key === "electricalPpe") return false;
    return !published.some((field) => field.code.toLowerCase() === item.key.toLowerCase());
  });
  const plantStandard = (getPpeCatalog().length ? getPpeCatalog() : [...DEFAULT_PLANT_STANDARD_PPE, ...DEFAULT_ADDITIONAL_PPE])
    .filter((item) => item.classification === "PLANT_STANDARD");
  const additional = (getPpeCatalog().length ? getPpeCatalog() : [...DEFAULT_PLANT_STANDARD_PPE, ...DEFAULT_ADDITIONAL_PPE])
    .filter((item) => item.classification === "ADDITIONAL");
  const materials = getMaterialsCatalog().length ? getMaterialsCatalog() : DEFAULT_MATERIALS;
  const extinguishers = getFireExtinguisherCatalog().length ? getFireExtinguisherCatalog() : DEFAULT_FIRE_EXTINGUISHERS;

  const setAnswer = (key: string, value: string) => {
    const previous = evaluateRequirements(form).visibleFields;
    const nextDraft = { ...form, fields: { ...form.fields, [key]: value } };
    const next = evaluateRequirements(nextDraft).visibleFields;
    const retained = retainHiddenAnswers({ ...form, fields: { ...form.fields, [key]: value } }, previous, next);
    patch({ fields: retained.fields, retainedModuleState: retained.retainedModuleState });
  };

  return (
    <Section index="04" title="PERMIT DETAILS">
      {published.length === 0 && legacy.length === 0 ? (
        <p className="empty tight">No specialty requirements apply yet. Select work activities or hazards that activate modules.</p>
      ) : null}

      {form.hazards.includes("fall") ? (
        <p className="field-note">Working at Heights is active from Hazards. Details below — applicability is not asked again here.</p>
      ) : null}

      <div className="form-grid">
        {published.map((item) => (
          <ConditionalField
            key={item.code}
            field={item}
            form={form}
            materials={materials}
            extinguishers={extinguishers}
            onChange={setAnswer}
          />
        ))}
        {legacy.map((item) => (
          <label key={item.key} className={item.wide ? "form-field span-2" : "form-field"}>
            <span>{item.label}</span>
            {item.wide ? (
              <textarea value={form.fields[item.key] ?? ""} onChange={(event) => setField(item.key, event.target.value)} />
            ) : (
              <input type="text" value={form.fields[item.key] ?? ""} onChange={(event) => setField(item.key, event.target.value)} />
            )}
          </label>
        ))}
      </div>

      <div className="exclusion-block">
        <div className="subhead">PLANT STANDARD PPE</div>
        <p className="field-help">Automatically applied baseline — final approved LCY list is pending Safety confirmation.</p>
        {plantStandard.length === 0 ? (
          <p className="empty tight">No approved Plant Standard PPE has been published yet.</p>
        ) : (
          <ul className="taglist">
            {plantStandard.map((item) => (
              <li key={item.code}>
                {item.name}
                {item.isPlaceholder ? " · UNCONFIRMED" : " · AUTO-APPLIED"}
              </li>
            ))}
          </ul>
        )}
      </div>

      <div className="exclusion-block">
        <div className="subhead">ADDITIONAL / SPECIALTY PPE</div>
        <p className="field-help">Available catalog items. Placeholders do not satisfy approved readiness. Confirm selected items below.</p>
        <div className="choice-grid">
          {additional.map((item) => {
            const selected = multiSelectValues(form.fields.selectedPpe).includes(item.code);
            return (
              <button
                key={item.code}
                type="button"
                className={selected ? "toggle on" : "toggle"}
                aria-pressed={selected}
                onClick={() => setField("selectedPpe", toggleMultiSelect(form.fields.selectedPpe, item.code))}
              >
                <span className="toggle-mark" aria-hidden="true" />
                <span className="toggle-label">{item.name}</span>
                <span className="toggle-state">
                  {item.isPlaceholder ? "UNCONFIRMED" : selected ? "SELECTED" : "AVAILABLE"}
                </span>
              </button>
            );
          })}
        </div>
        <label className="form-field">
          <span>Confirmed PPE notes (required until Plant Standard PPE is approved)</span>
          <input type="text" value={form.fields.ppe ?? ""} onChange={(event) => setField("ppe", event.target.value)} />
        </label>
      </div>
    </Section>
  );
}

function ConditionalField({
  field,
  form,
  materials,
  extinguishers,
  onChange,
}: {
  field: PublishedFieldDefinition;
  form: PermitDraft;
  materials: typeof DEFAULT_MATERIALS;
  extinguishers: typeof DEFAULT_FIRE_EXTINGUISHERS;
  onChange: (key: string, value: string) => void;
}) {
  const value = form.fields[field.code] ?? "";
  if (field.fieldType === "YES_NO") {
    return (
      <YesNoControl
        label={field.label}
        value={value}
        required={field.required}
        onChange={(next) => onChange(field.code, next)}
        help={field.isPlaceholder ? "DEVELOPMENT PLACEHOLDER — does not satisfy production readiness." : undefined}
      />
    );
  }
  if (field.fieldType === "SINGLE_SELECT" || field.fieldType === "CATALOG_PICKER") {
    const choices =
      field.code === "FIRE_EXTINGUISHER_TYPE"
        ? extinguishers.map((item) => ({ code: item.code, label: item.name, isPlaceholder: item.isPlaceholder }))
        : field.choices;
    return (
      <div className="form-field span-2">
        <span>
          {field.label}
          {field.required ? " *" : ""}
          {field.isPlaceholder ? " · DEVELOPMENT PLACEHOLDER" : ""}
        </span>
        <div className="choice-grid compact">
          {choices.map((choice) => (
            <button
              key={choice.code}
              type="button"
              className={value === choice.code ? "toggle on" : "toggle"}
              aria-pressed={value === choice.code}
              onClick={() => onChange(field.code, choice.code)}
            >
              <span className="toggle-mark" aria-hidden="true" />
              <span className="toggle-label">{choice.label}</span>
              <span className="toggle-state">{choice.isPlaceholder ? "PLACEHOLDER" : value === choice.code ? "SELECTED" : "OPEN"}</span>
            </button>
          ))}
        </div>
      </div>
    );
  }
  if (field.fieldType === "MULTI_SELECT" || field.fieldType === "CHECKBOX") {
    const options =
      field.code === "MATERIALS"
        ? materials.map((item) => ({ code: item.code, label: item.name, isPlaceholder: item.isPlaceholder }))
        : field.code === "WAH_ADDITIONAL_PPE"
          ? DEFAULT_ADDITIONAL_PPE.map((item) => ({ code: item.code, label: item.name, isPlaceholder: item.isPlaceholder }))
          : field.code === "WAH_CONTROLS"
            ? CONTROLS.map((code) => ({ code, label: catalogLabel(code), isPlaceholder: false }))
            : field.choices;
    const selected = multiSelectValues(value);
    return (
      <div className="form-field span-2">
        <span>{field.label}{field.required ? " *" : ""}</span>
        <div className="choice-grid compact">
          {options.map((choice) => (
            <button
              key={choice.code}
              type="button"
              className={selected.includes(choice.code) ? "toggle on" : "toggle"}
              aria-pressed={selected.includes(choice.code)}
              onClick={() => onChange(field.code, toggleMultiSelect(value, choice.code))}
            >
              <span className="toggle-mark" aria-hidden="true" />
              <span className="toggle-label">{choice.label}</span>
              <span className="toggle-state">{choice.isPlaceholder ? "UNCONFIRMED" : selected.includes(choice.code) ? "SELECTED" : "AVAILABLE"}</span>
            </button>
          ))}
        </div>
      </div>
    );
  }
  if (field.fieldType === "MULTILINE_TEXT") {
    return (
      <label className="form-field span-2">
        <span>{field.label}{field.required ? " *" : ""}</span>
        <textarea value={value} onChange={(event) => onChange(field.code, event.target.value)} />
      </label>
    );
  }
  return (
    <label className="form-field">
      <span>{field.label}{field.required ? " *" : ""}</span>
      <input type="text" value={value} onChange={(event) => onChange(field.code, event.target.value)} />
    </label>
  );
}

function ChoiceStep({
  index,
  title,
  options,
  selected,
  onToggle,
  otherKey,
  otherLabel,
  otherValue,
  onOther,
}: {
  index: string;
  title: string;
  options: readonly string[];
  selected: string[];
  onToggle: (value: string) => void;
  otherKey: string;
  otherLabel: string;
  otherValue: string;
  onOther: (value: string) => void;
}) {
  return (
    <Section index={index} title={title}>
      <div className="choice-grid">
        {options.map((option) => (
          <button
            key={option}
            type="button"
            className={selected.includes(option) ? "toggle on" : "toggle"}
            aria-pressed={selected.includes(option)}
            onClick={() => onToggle(option)}
          >
            <span className="toggle-mark" aria-hidden="true" />
            <span className="toggle-label">{catalogLabel(option)}</span>
            <span className="toggle-state">{selected.includes(option) ? "SELECTED" : "OPEN"}</span>
          </button>
        ))}
      </div>
      {selected.includes(otherKey) ? (
        <label className="form-field other-field">
          <span>{otherLabel}</span>
          <input type="text" value={otherValue} onChange={(event) => onOther(event.target.value)} />
        </label>
      ) : null}
    </Section>
  );
}

const STEP_PURPOSE = [
  "What work is being performed and where?",
  "What can harm people, equipment or the plant?",
  "How are those hazards controlled?",
  "What additional permit-specific requirements apply?",
  "Final Permit Check — correct blockers, then authorize.",
  "Who must approve or accept the permit before work begins?",
];

function reviewStepFor(gap: string): number {
  if (gap === "At least one hazard") return 1;
  if (gap === "Controls") return 2;
  if (gap === "PPE") return 3;
  return 0;
}

function openReadinessIssue(onOpen: (step: number) => void, issue: { step: number; targetField?: string }) {
  onOpen(issue.step);
  if (issue.targetField === "specify-area") focusSpecifyAreaField();
}

function FinalPermitCheck({ form, onOpen }: { form: PermitDraft; onOpen: (step: number) => void }) {
  const issues = readinessFromDraft(form);
  const evaluation = evaluateRequirements(form);
  const specialty = visibleFieldDefinitions(form).filter((item) => (form.fields[item.code] ?? "").trim());
  const gaps = preparationGaps(form);
  const ready = gaps.length === 0 && issues.every((item) => item.status === "COMPLETE")
    && !evaluation.readinessBlockers.some((item) => item.startsWith("Field:"));
  const activities = WORK_ACTIVITIES.filter((item) => (form.activities ?? []).includes(item.code));

  const fieldBlockers = evaluation.readinessBlockers
    .filter((item) => item.startsWith("Field:"))
    .map((item) => {
      const code = item.slice("Field:".length);
      const field = visibleFieldDefinitions(form).find((row) => row.code === code);
      return {
        code: item,
        label: field?.label ?? code,
        status: "REQUIRED" as const,
        step: 3,
        targetField: code,
      };
    });

  return (
    <div className="review-grid">
      <section className="readiness" aria-label="Final Permit Check">
        <div className="subhead">FINAL PERMIT CHECK</div>
        {issues.map((issue) => (
          <button
            key={issue.code}
            type="button"
            className={`readiness-row${issue.status === "COMPLETE" ? " is-complete" : ""}`}
            onClick={() => openReadinessIssue(onOpen, issue)}
          >
            <span>{issue.label}</span>
            <strong>{issue.status === "REQUIRED" ? "REQUIRED ›" : "COMPLETE"}</strong>
          </button>
        ))}
        {fieldBlockers.map((issue) => (
          <button
            key={issue.code}
            type="button"
            className="readiness-row"
            onClick={() => openReadinessIssue(onOpen, issue)}
          >
            <span>{issue.label}</span>
            <strong>REQUIRED ›</strong>
          </button>
        ))}
        <button
          type="button"
          className={`readiness-row${form.requester.trim() && form.craft.trim() ? " is-complete" : ""}`}
          onClick={() => onOpen(0)}
        >
          <span>Personnel</span>
          <strong>{form.requester.trim() && form.craft.trim() ? "COMPLETE" : "REQUIRED ›"}</strong>
        </button>
        {ready ? (
          <div className="readiness-action ready-banner">
            <p>READY TO AUTHORIZE</p>
            <button type="button" className="btn btn-next" onClick={() => onOpen(5)}>
              AUTHORIZE &amp; ISSUE PERMIT
            </button>
          </div>
        ) : (
          <p className="field-note">Complete required items. Selecting a row opens the editor. Use Save &amp; Return after corrections.</p>
        )}
      </section>

      <Section index="01" title="WORK INFORMATION">
        <div className="field-grid">
          <Field label="Permit title" value={draftDisplayTitle(form)} />
          <Field label="Area" value={formatAreaLabel(form.area, form.otherAreaDescription) || "—"} />
          <Field label="Equipment / tag" value={form.place} mono />
          <Field label="Work order" value={form.workOrder} mono />
          <Field label="Work description" value={form.description} wide />
          <Field label="Company" value={form.companyType === "LCY" ? form.company || "LCY" : form.company} />
          <Field
            label="Work activities"
            value={activities.length > 0 ? activities.map((item) => item.label).join(", ") : "None selected"}
            wide
          />
        </div>
      </Section>

      <Section index="02" title="HAZARDS & CONTROLS">
        <div className="field-grid">
          <Field
            label="Hazards"
            value={form.hazards.length ? form.hazards.map((item) => catalogLabel(item)).join(", ") : "—"}
            wide
          />
          <Field
            label="Controls"
            value={form.controls.length ? form.controls.map((item) => catalogLabel(item)).join(", ") : "—"}
            wide
          />
          <Field label="PPE" value={form.fields.ppe || form.fields.selectedPpe || "—"} wide />
        </div>
      </Section>

      <Section index="03" title="SPECIALTY REQUIREMENTS">
        {specialty.length === 0 ? (
          <p className="empty tight">No specialty modules currently applicable.</p>
        ) : (
          <div className="field-grid">
            {specialty.map((item) => (
              <Field key={item.code} label={item.label} value={form.fields[item.code] ?? ""} wide />
            ))}
          </div>
        )}
      </Section>

      <Section index="04" title="PERSONNEL">
        <div className="field-grid">
          <Field label="Permit authorizer" value={form.names.authorizer || "—"} />
          <Field label="Requester" value={form.requester || "—"} />
          <Field label="Permit receiver / craft" value={form.craft || "—"} />
          <Field label="Shift supervisor" value={form.names.shiftSupervisor || "—"} />
          <Field label="Supervisor on duty" value={form.names.supervisorOnDuty || "—"} />
          <Field label="Equipment owner" value={form.names.equipmentOwner || "—"} />
        </div>
      </Section>

      <div className="readiness-action">
        <button type="button" className="btn btn-save" onClick={() => onOpen(3)}>
          SAVE &amp; RETURN TO PERMIT DETAILS
        </button>
      </div>
    </div>
  );
}

function AuthorizationStep({
  form,
  link,
  signError,
  setSignError,
  onOpen,
}: {
  form: PermitDraft;
  link: string;
  signError: string;
  setSignError: (roleId: string) => void;
  onOpen: (step: number) => void;
}) {
  const { updateForm } = usePermits();
  const roles = authorizationRoles(form).filter((role) => role.required || form.signatures[role.id]);
  const gaps = preparationGaps(form);
  const first = gaps[0];

  return (
    <Section index="06" title="AUTHORIZATION">
      <div className="auth-grid">
        {roles.map((role) => {
          const signature = form.signatures[role.id];
          return (
            <article key={role.id} className={signature ? "auth signed" : "auth"}>
              <header>
                <span className="idx">{role.required ? "REQ" : "COND"}</span>
                <h3>{role.label}</h3>
              </header>
              {signature ? (
                <>
                  <div className="auth-name">{signature.name}</div>
                  <div className="auth-time mono">{signature.time}</div>
                  <button
                    type="button"
                    className="btn btn-ghost"
                    onClick={() =>
                      updateForm((current) => {
                        const signatures = { ...current.signatures };
                        delete signatures[role.id];
                        return { ...current, signatures };
                      })
                    }
                  >
                    Clear
                  </button>
                </>
              ) : (
                <>
                  <label className="form-field">
                    <span>Name</span>
                    <input
                    type="text"
                    value={form.names[role.id] ?? ""}
                    onChange={(event) => {
                      const value = event.target.value;
                      setSignError("");
                      updateForm((current) => ({
                        ...current,
                        names: { ...current.names, [role.id]: value },
                      }));
                    }}
                    />
                  </label>
                  {signError === role.id ? <p className="form-error">Enter a name before signing.</p> : null}
                  <button
                    type="button"
                    className="btn"
                    onClick={() => {
                      const name = (form.names[role.id] ?? "").trim();
                      if (!name) {
                        setSignError(role.id);
                        return;
                      }
                      const time = plantClock().hm;
                      updateForm((current) => ({
                        ...current,
                        signatures: { ...current.signatures, [role.id]: { name, time } },
                      }));
                    }}
                  >
                    Sign
                  </button>
                </>
              )}
            </article>
          );
        })}
      </div>
      <div className="blocker">
        <div className="kicker">PERMIT READINESS</div>
        {readinessFromDraft(form).map((issue) => (
          <button key={issue.code} type="button" className={`readiness-row${issue.status === "COMPLETE" ? " is-complete" : ""}`} onClick={() => openReadinessIssue(onOpen, issue)}>
            <span>{issue.label}</span>
            <strong>{issue.status === "REQUIRED" ? "REQUIRED" : "COMPLETE"}</strong>
          </button>
        ))}
        {form.lifecycleStatus === "PENDING_REVIEW" ? (
          <p>Pending review. Saved locally. This permit is not authorized for work.</p>
        ) : first ? (
          <div className="readiness-action">
            <p>{gaps.length} {gaps.length === 1 ? "ITEM REQUIRES ATTENTION" : "ITEMS REQUIRE ATTENTION"}</p>
            <p>{first}</p>
            <button type="button" className="btn" onClick={() => onOpen(reviewStepFor(first))}>Review {first}</button>
          </div>
        ) : (
          <>
            <p>Plant Link {link === "ready" ? "is ready" : "is offline"}.</p>
            <p>
              {link === "ready"
                ? "Sending the prepared Permit saves it on this device and synchronizes it while Plant Link is ready. The Permit Authorizer issues it when preparation and sign-off are complete."
                : "Sending the prepared Permit saves it on this device. Permit Control will synchronize it when the plant connection returns. The Permit Authorizer issues it when preparation and sign-off are complete."}
            </p>
            <p>Sending a prepared Permit does not authorize work.</p>
          </>
        )}
        <p>Names recorded here are on this device. They are not authenticated signatures.</p>
        {gaps.length === 0 ? <p>Required role names are recorded. That does not authorize work.</p> : null}
      </div>
    </Section>
  );
}
