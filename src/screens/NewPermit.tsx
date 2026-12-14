import { useEffect, useRef, useState } from "react";
import { areaIdForName, areaPickerMessage, areaSelection } from "../services/areas";
import { focusSpecifyAreaField, formatAreaLabel, isOtherArea, OTHER_AREA_DESCRIPTION_MAX } from "../services/plantAreas";
import { PICKER_SEARCH_MINIMUM } from "../services/picker";
import { catalogLabel } from "../services/catalogLabels";
import { useAreaCatalog } from "../services/useAreaCatalog";
import { useDevice } from "../services/device";
import { localDraftLabel } from "../services/generalWorkDraft";
import {
  acknowledgeEquipment,
  acknowledgeShiftSupervisor,
  acknowledgeSpecialty,
  actOnPlantPermit,
  canPerform,
  getPlantPermit,
  notifyPlantPermitsChanged,
  permitFromPlant,
  pinMessage,
  recordManualSignOff,
  type PlantPermit,
} from "../services/plantDirectory";
import {
  confirmationBody,
  SIGN_OFF_ATTESTATIONS,
  signOffMessage,
} from "../services/signOff";
import { AdminEditorModal } from "../components/admin";
import { SignaturePad } from "../components/SignaturePad";
import {
  applyLocalSignature,
  personnelSignOffPlan,
  SIGNATURE_ATTESTATION,
  signOffCaptured,
  usesAuthenticatedSession,
  type SignOffRequirement,
} from "../services/personnelSignOffs";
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
  presentWorkActivities,
} from "../services/workActivities";
import {
  activeCompanyDisplay,
  evaluateRequirements,
  getDepartmentsCatalog,
  isPublishedConfiguration,
  lcyCompanyLabel,
  selectableControls,
  selectableFireExtinguishers,
  selectableHazards,
  selectablePpe,
  selectableWorkActivities,
  selectableWorkPlatforms,
  multiSelectValues,
  retainHiddenAnswers,
  toggleMultiSelect,
  visibleFieldDefinitions,
  type PublishedFieldDefinition,
} from "../services/conditionalForm";
import { usePermits } from "../state/PermitStore";
import type { PermitDraft } from "../types";
import {
  STEPS,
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
import { isWorkingAtHeightsHazard } from "../services/plantSafetyCatalogs";
import { shiftSupervisorByCode, shiftSupervisorPickerOptions } from "../services/shiftSupervisors";

function CatalogPending({ what }: { what: string }) {
  return (
    <p className="empty tight" role="status">
      {what} is not available until an approved catalog is published to this workstation. Unapproved placeholder choices are not used for permit readiness.
    </p>
  );
}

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
            <>
            {isPublishedConfiguration() ? null : <CatalogPending what="Hazards" />}
            <ChoiceStep
              index="02"
              title="HAZARDS"
              options={isPublishedConfiguration() ? selectableHazards().map((item) => item.code) : []}
              selected={form.hazards}
              onToggle={(value) => {
                const hazards = toggleItem(form.hazards, value);
                const previous = evaluateRequirements(form).visibleFields;
                const nextDraft = { ...form, hazards };
                const next = evaluateRequirements(nextDraft).visibleFields;
                patch({ hazards, ...retainHiddenAnswers(form, previous, next) });
              }}
              otherKey="OTHER"
              otherLabel="Other hazard"
              otherValue={form.fields.otherHazard ?? ""}
              onOther={(value) => setField("otherHazard", value)}
            />
            </>
          )}
          {form.step === 2 && (
            <>
            {isPublishedConfiguration() ? null : <CatalogPending what="Controls" />}
            <ChoiceStep
              index="03"
              title="CONTROLS"
              options={isPublishedConfiguration() ? selectableControls().map((item) => item.code) : []}
              selected={form.controls}
              onToggle={(value) => patch({ controls: toggleItem(form.controls, value) })}
              otherKey="other controls"
              otherLabel="Other controls"
              otherValue={form.fields.otherControl ?? ""}
              onOther={(value) => setField("otherControl", value)}
            />
            </>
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
          ) : form.lifecycleStatus === "ACTIVE" ? null : (
            <button
              type="button"
              className="btn btn-next"
              disabled={saving || preparationGaps(form).length > 0}
              onClick={() => {
                if (savingRef.current) return;
                const gaps = preparationGaps(form);
                if (gaps.length > 0) {
                  setSaveError(`PERMIT NOT READY. Complete: ${gaps.join(", ")}.`);
                  return;
                }
                savingRef.current = true;
                setSaving(true);
                setSaveError("");
                void saveDraft()
                  .then((saved) => {
                    updateForm(() => ({ ...saved, step: 5 }));
                    setSaveError("");
                  })
                  .catch((error: unknown) => {
                    logLocalSaveFailure("prepare_for_issuance", form, error);
                    setSaveError(localFailureMessage(error));
                  })
                  .finally(() => {
                    savingRef.current = false;
                    setSaving(false);
                  });
              }}
            >
              Save &amp; continue to sign-offs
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
  const identity = useIdentity();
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
              onClick={() =>
                patch({
                  companyType: "LCY",
                  company: lcyCompanyLabel(form.fields.departmentCode) || form.company,
                })
              }
            >
              LCY
            </button>
            <button
              type="button"
              className={form.companyType === "Contractor" ? "on" : ""}
              onClick={() => {
                const retained = (form.fields.contractorCompany ?? "").trim();
                patch({
                  companyType: "Contractor",
                  company: retained || (form.company.startsWith("LCY") ? "" : form.company),
                });
              }}
            >
              Contractor
            </button>
          </div>
        </div>
        {form.companyType === "LCY" ? (
          <TouchSelect
            label="Department"
            value={form.fields.departmentCode ?? ""}
            options={(isPublishedConfiguration() ? getDepartmentsCatalog() : []).map((item) => ({
              id: item.code,
              label: item.name,
            }))}
            placeholder={isPublishedConfiguration() ? "Select department" : "Approved department catalog is not published"}
            onChange={(id) => {
              patch({
                company: lcyCompanyLabel(id),
                fields: {
                  ...form.fields,
                  departmentCode: id,
                },
              });
            }}
          />
        ) : (
          <label className="form-field">
            <span>Contractor company</span>
            <input
              type="text"
              value={form.fields.contractorCompany ?? (form.company.startsWith("LCY") ? "" : form.company)}
              placeholder="Enter contractor company name"
              onChange={(event) =>
                patch({
                  company: event.target.value,
                  fields: { ...form.fields, contractorCompany: event.target.value },
                })
              }
            />
          </label>
        )}
        <TouchSelect
          label="Shift supervisor"
          value={form.fields.shiftSupervisorCode ?? ""}
          placeholder="Select shift supervisor"
          searchable={false}
          options={shiftSupervisorPickerOptions()}
          onChange={(id) => {
            const selected = shiftSupervisorByCode(id);
            patch({
              requester: selected?.displayName ?? "",
              fields: {
                ...form.fields,
                shiftSupervisorCode: id,
              },
              names: {
                ...form.names,
                shiftSupervisor: selected?.displayName ?? "",
              },
            });
          }}
        />
        <label className="form-field">
          <span>Craft / permit receiver</span>
          <input
            type="text"
            value={form.craft}
            placeholder="Enter craft / permit receiver name"
            onChange={(event) => patch({ craft: event.target.value })}
          />
        </label>
        <div className="form-field">
          <span>Permit authorizer</span>
          <div className="readonly-value">{form.names.authorizer || identity.user?.displayName || "—"}</div>
          <p className="field-help">Populated from the authenticated Permit Control session.</p>
        </div>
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
        <p className="field-help">Does the work involve any of the following? These selections drive classification.</p>
        {isPublishedConfiguration() ? null : <CatalogPending what="Work activities" />}
        <div className="choice-grid">
          {presentWorkActivities(selectableWorkActivities()).map((activity) => {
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
  const publishedReady = isPublishedConfiguration();
  const published = publishedReady ? visibleFieldDefinitions(form) : [];
  const legacy = applicableDetailFields(form).filter((item) => {
    if (item.key === "heightControls") return false; // WaH comes from hazards via published pack
    if (item.key === "ppe" || item.key === "electricalPpe") return false;
    return !published.some((field) => field.code.toLowerCase() === item.key.toLowerCase());
  });
  const plantStandard = selectablePpe().filter((item) => item.classification === "PLANT_STANDARD");
  const additional = selectablePpe().filter((item) => item.classification === "ADDITIONAL");
  const extinguishers = selectableFireExtinguishers();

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

      {form.hazards.some(isWorkingAtHeightsHazard) ? (
        <p className="field-note">Working at Heights is active from Hazards. Details below — applicability is not asked again here.</p>
      ) : null}

      <div className="form-grid">
        {published.map((item) => (
          <ConditionalField
            key={item.code}
            field={item}
            form={form}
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

      {publishedReady ? null : <CatalogPending what="PPE, fire extinguishers, and work platforms" />}

      <div className="exclusion-block">
        <div className="subhead">PLANT STANDARD PPE</div>
        <p className="field-help">Automatically applied plant baseline. This confirms configuration — not that PPE is being worn.</p>
        {plantStandard.length === 0 ? (
          <p className="empty tight">No Plant Standard PPE is configured.</p>
        ) : (
          <ul className="taglist">
            {plantStandard.map((item) => (
              <li key={item.code}>{item.name} · APPLIED</li>
            ))}
          </ul>
        )}
      </div>

      <div className="exclusion-block">
        <div className="subhead">ADDITIONAL / SPECIALTY PPE</div>
        <p className="field-help">Selectable additional PPE. Respiratory Protection reveals APR/ASR type.</p>
        <div className="choice-grid">
          {additional.map((item) => {
            const selected = multiSelectValues(form.fields.selectedPpe).includes(item.code);
            return (
              <button
                key={item.code}
                type="button"
                className={selected ? "toggle on" : "toggle"}
                aria-pressed={selected}
                onClick={() => {
                  const next = toggleMultiSelect(form.fields.selectedPpe, item.code);
                  setAnswer("selectedPpe", next);
                }}
              >
                <span className="toggle-mark" aria-hidden="true" />
                <span className="toggle-label">{item.name}</span>
                <span className="toggle-state">{selected ? "SELECTED" : "AVAILABLE"}</span>
              </button>
            );
          })}
        </div>
      </div>
    </Section>
  );
}

function ConditionalField({
  field,
  form,
  extinguishers,
  onChange,
}: {
  field: PublishedFieldDefinition;
  form: PermitDraft;
  extinguishers: { code: string; name: string; isPlaceholder: boolean }[];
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
  if (field.fieldType === "CHECKBOX") {
    const on = value === "true" || value === "yes";
    return (
      <div className="form-field span-2">
        <button
          type="button"
          className={on ? "toggle on" : "toggle"}
          aria-pressed={on}
          onClick={() => onChange(field.code, on ? "" : "true")}
        >
          <span className="toggle-mark" aria-hidden="true" />
          <span className="toggle-label">{field.label}</span>
          <span className="toggle-state">{on ? "SELECTED" : "AVAILABLE"}</span>
        </button>
      </div>
    );
  }
  if (field.fieldType === "SINGLE_SELECT" || field.fieldType === "CATALOG_PICKER") {
    const platforms = selectableWorkPlatforms();
    const choices =
      field.code === "FIRE_EXTINGUISHER_TYPE"
        ? extinguishers.map((item) => ({ code: item.code, label: item.name, isPlaceholder: item.isPlaceholder }))
        : field.code === "WAH_PLATFORM" && platforms.length > 0
          ? platforms.map((item) => ({ code: item.code, label: item.name, isPlaceholder: item.isPlaceholder }))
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
  if (field.fieldType === "MULTI_SELECT") {
    const options =
      field.code === "WAH_ADDITIONAL_PPE"
        ? selectablePpe().filter((item) => item.classification === "ADDITIONAL").map((item) => ({ code: item.code, label: item.name, isPlaceholder: item.isPlaceholder }))
        : field.code === "WAH_CONTROLS"
          ? selectableControls().map((item) => ({ code: item.code, label: item.name, isPlaceholder: item.isPlaceholder }))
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
        <textarea
          value={value}
          placeholder={field.code === "MATERIALS" ? "Enter materials being used for this work." : undefined}
          onChange={(event) => onChange(field.code, event.target.value)}
        />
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
      {selected.includes(otherKey) || selected.includes(otherKey.toLowerCase()) || selected.includes("OTHER_CONTROLS") || selected.includes("other controls") ? (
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
  if (issue.targetField === "department" || issue.targetField === "contractor-company") {
    window.setTimeout(() => {
      const label = issue.targetField === "department" ? "Department" : "Contractor company";
      const match = Array.from(document.querySelectorAll(".form-field span")).find((node) =>
        (node.textContent ?? "").trim().toLowerCase() === label.toLowerCase(),
      );
      const field = match?.closest(".form-field");
      if (field instanceof HTMLElement) field.scrollIntoView({ block: "center", behavior: "smooth" });
    }, 80);
  }
}

function FinalPermitCheck({ form, onOpen }: { form: PermitDraft; onOpen: (step: number) => void }) {
  const issues = readinessFromDraft(form);
  const evaluation = evaluateRequirements(form);
  const specialty = visibleFieldDefinitions(form).filter((item) => (form.fields[item.code] ?? "").trim());
  const gaps = preparationGaps(form);
  const signOffsComplete = personnelSignOffPlan(form).every((item) =>
    signOffCaptured(form.signatures[item.role], item.manual || item.role === "CRAFT_RECEIVER"));
  const ready = gaps.length === 0 && issues.every((item) => item.status === "COMPLETE")
    && !evaluation.readinessBlockers.some((item) => item.startsWith("Field:"))
    && signOffsComplete;
  const activities = (form.activities ?? []).map((code) => ({ code, label: catalogLabel(code) }));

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
          className={`readiness-row${form.names.authorizer ? " is-complete" : ""}`}
          onClick={() => onOpen(5)}
        >
          <span>Permit Authorizer</span>
          <strong>{form.names.authorizer ? "FINAL AUTHORIZATION ›" : "REQUIRED ›"}</strong>
        </button>
        {personnelSignOffPlan(form).map((item) => {
          const signed = signOffCaptured(form.signatures[item.role], item.manual || item.role === "CRAFT_RECEIVER");
          return (
            <button
              key={item.role}
              type="button"
              className={`readiness-row${signed ? " is-complete" : ""}`}
              onClick={() => onOpen(5)}
            >
              <span>{item.label}</span>
              <strong>{signed ? "SIGNED" : "SIGNATURE REQUIRED ›"}</strong>
            </button>
          );
        })}
        <button
          type="button"
          className={`readiness-row${ready && form.names.authorizer ? " is-complete" : ""}`}
          onClick={() => onOpen(5)}
        >
          <span>Authorize &amp; Issue</span>
          <strong>{ready && form.names.authorizer ? "READY ›" : "BLOCKED ›"}</strong>
        </button>
        {ready ? (
          <div className="readiness-action ready-banner">
            <p>READY TO AUTHORIZE</p>
            <button type="button" className="btn btn-next" onClick={() => onOpen(5)}>
              CONTINUE TO SIGN-OFFS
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
          <Field label="Company" value={activeCompanyDisplay(form) || "—"} />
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
          <Field
            label="Plant Standard PPE"
            value={form.fields.plantStandardPpe ? "APPLIED" : "NOT APPLIED"}
            wide
          />
          <Field
            label="Additional PPE"
            value={form.fields.selectedPpe ? form.fields.selectedPpe.split(",").map((code) => catalogLabel(code.trim())).join(", ") : "—"}
            wide
          />
          {form.fields.RESPIRATORY_TYPE ? (
            <Field label="Respiratory protection type" value={catalogLabel(form.fields.RESPIRATORY_TYPE)} />
          ) : null}
          {form.fields.FIRE_EXTINGUISHER_TYPE ? (
            <Field label="Fire extinguisher type" value={catalogLabel(form.fields.FIRE_EXTINGUISHER_TYPE)} />
          ) : null}
          {form.fields.WAH_PLATFORM ? (
            <Field
              label="Work platform"
              value={
                form.fields.WAH_PLATFORM === "OTHER" && form.fields.WAH_PLATFORM_OTHER
                  ? `Other — ${form.fields.WAH_PLATFORM_OTHER}`
                  : catalogLabel(form.fields.WAH_PLATFORM)
              }
            />
          ) : null}
          {form.fields.WAH_FALL_PROTECTION_HARNESS === "true" ? (
            <Field label="Fall Protection Harness" value="SELECTED" />
          ) : null}
          {form.fields.WAH_FALL_PROTECTION ? (
            <Field label="Fall protection method" value={form.fields.WAH_FALL_PROTECTION} wide />
          ) : null}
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
          <Field label="Permit Authorizer" value={form.names.authorizer || "—"} />
          <Field label="Shift Supervisor" value={form.names.shiftSupervisor || form.requester || "—"} />
          <Field label="Craft / Permit Receiver" value={form.craft || "—"} />
          <Field label="Equipment Owner" value={form.names.equipmentOwner || "Assigned at sign-off"} />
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
  const identity = useIdentity();
  const { updateForm, openPlantPermit } = usePermits();
  const gaps = preparationGaps(form);
  const first = gaps[0];
  const [plant, setPlant] = useState<PlantPermit | null>(null);
  const [message, setMessage] = useState("");
  const [confirming, setConfirming] = useState<string | null>(null);
  const [pad, setPad] = useState<SignOffRequirement | null>(null);
  const [strokes, setStrokes] = useState("");
  const [issued, setIssued] = useState(false);
  const serverId = form.permitNumber ? form.id : null;
  const online = link === "ready" && Boolean(identity.token);

  useEffect(() => {
    if (!online || !identity.token || !serverId) {
      setPlant(null);
      return;
    }
    void getPlantPermit(serverId)
      .then((record) => {
        setPlant(record);
        setIssued(record.status === "ACTIVE");
      })
      .catch(() => setPlant(null));
  }, [online, identity.token, serverId]);

  const plan = personnelSignOffPlan(form);
  const canAuthorize = canPerform(identity.user, "PERMIT_AUTHORIZER");
  const authorizerName = identity.user?.displayName || form.names.authorizer || "—";
  const plantSigned = (decision: string) =>
    plant?.approvals.some((item) => item.decision === decision && (item.revision ?? plant.revision) === plant.revision) ?? false;
  const cardSigned = (item: SignOffRequirement) =>
    plantSigned(item.decision) || signOffCaptured(form.signatures[item.role], !usesAuthenticatedSession(item, identity.user?.id));
  const serverSignOffsComplete = plan.every((item) => plantSigned(item.decision));

  const rememberSignature = (item: SignOffRequirement, method: string, strokeData?: string) => {
    const signature = {
      name: item.assignedName,
      time: new Date().toISOString(),
      strokes: strokeData,
      facilitator: identity.user?.displayName,
      method,
      revision: plant?.revision ?? form.currentRevision ?? 1,
      responsibility: item.responsibility,
    };
    updateForm((current) => applyLocalSignature(current, item.role, signature));
  };

  const runConfirm = async () => {
    if (!confirming || !identity.token || !serverId || !plant) {
      setMessage("Plant connection required. The signature stays on this device.");
      return;
    }
    setMessage("");
    setSignError("");
    try {
      const confirm = confirmationBody(plant.revision, null, false);
      if (confirming === "PERMIT_AUTHORIZER") {
        if (!canAuthorize) {
          setMessage("PERMIT_AUTHORIZER capability is required.");
          return;
        }
        if (!serverSignOffsComplete) {
          setMessage("Required sign-offs must be recorded before authorization.");
          return;
        }
        await actOnPlantPermit(identity.token, serverId, "issue", plant.revision, {
          pin: confirm.pin,
          confirmationMethod: confirm.confirmationMethod,
        });
        setIssued(true);
        updateForm((current) => ({ ...current, lifecycleStatus: "ACTIVE" }));
      } else if (confirming === "EQUIPMENT_OWNER") {
        await acknowledgeEquipment(identity.token, serverId, plant.revision, {
          pin: null,
          confirmationMethod: confirm.confirmationMethod,
        });
      } else if (confirming === "SHIFT_SUPERVISOR") {
        await acknowledgeShiftSupervisor(identity.token, serverId, plant.revision, {
          pin: null,
          confirmationMethod: confirm.confirmationMethod,
          claimedSignerUserId: null,
        });
      } else {
        await acknowledgeSpecialty(identity.token, serverId, confirming, plant.revision, {
          pin: null,
          confirmationMethod: confirm.confirmationMethod,
        });
      }
      const refreshed = await getPlantPermit(serverId);
      setPlant(refreshed);
      notifyPlantPermitsChanged();
      setConfirming(null);
    } catch (error) {
      setMessage(signOffMessage(error) || pinMessage(error));
    }
  };

  const confirmPad = async () => {
    if (!pad) return;
    if (!strokes.includes(",") || strokes.trim().length < 8) {
      setMessage("Sign in the box, then confirm. A name alone is not a signature.");
      return;
    }
    rememberSignature(pad, "IN_PERSON_SIGNATURE", strokes);
    if (!online || !identity.token || !serverId || !plant) {
      setMessage("Signature saved on this device. It stays here until Plant Link can record it. The Permit is not issued offline.");
      setPad(null);
      setStrokes("");
      return;
    }
    setMessage("");
    try {
      await recordManualSignOff(identity.token, serverId, plant.revision, pad.role, strokes, null);
      const refreshed = await getPlantPermit(serverId);
      setPlant(refreshed);
      notifyPlantPermitsChanged();
      setPad(null);
      setStrokes("");
    } catch (error) {
      const text = signOffMessage(error) || pinMessage(error);
      if (text.includes("signed in")) {
        setPad(null);
        setConfirming(pad.role);
        setMessage(text);
        return;
      }
      setMessage(`${text} The signature is still saved on this device.`);
    }
  };

  const openSignOff = (item: SignOffRequirement) => {
    setMessage("");
    const sessionName = identity.user?.displayName?.trim().toLowerCase();
    const named = item.assignedName.trim().toLowerCase();
    const sameSession = usesAuthenticatedSession(item, identity.user?.id)
      || (item.role !== "CRAFT_RECEIVER" && Boolean(sessionName) && sessionName === named && named !== "assigned person");
    if (sameSession) setConfirming(item.role);
    else {
      setStrokes("");
      setPad(item);
    }
  };

  if (issued && plant) {
    return (
      <Section index="06" title="PERMIT ISSUED">
        <div className="ready-banner">
          <p className="kicker">{plant.permitNumber}</p>
          <strong>ACTIVE</strong>
          <p>WORK AUTHORIZED</p>
        </div>
        <div className="permit-action-row">
          <button
            type="button"
            className="btn btn-next"
            onClick={() => openPlantPermit(permitFromPlant(plant), "active")}
          >
            VIEW ACTIVE PERMIT
          </button>
        </div>
        <p className="field-note">Open the active Permit to view, print, or export the PDF.</p>
      </Section>
    );
  }

  const readyToAuthorize = online && Boolean(serverId) && serverSignOffsComplete && canAuthorize && (plant?.missing.length ?? 1) === 0;

  return (
    <Section index="06" title="PERMIT SIGN-OFFS">
      <div className="field-grid">
        <div className="form-field span-2">
          <span>Permit Authorizer</span>
          <div className="readonly-value">{authorizerName}</div>
          <p className="field-help">Auto-populated from the authenticated acting supervisor. The authorizer signs last.</p>
        </div>
      </div>

      {!online ? (
        <p className="field-note">Signatures can be captured on this device and are kept until Plant Link is ready. The Permit is not issued offline.</p>
      ) : !serverId ? (
        <p className="field-note">Save this draft while Plant Link is ready so sign-offs can be recorded on the plant record.</p>
      ) : null}

      <div className="auth-list">
        {plan.map((item) => {
          const signed = cardSigned(item);
          const localOnly = signed && !plantSigned(item.decision);
          return (
            <article key={item.role} className={signed ? "auth signed" : "auth"}>
              <header>
                <span className="idx">REQ</span>
                <h3>{item.label}</h3>
              </header>
              <div className="auth-name">{item.assignedName}</div>
              <div className="auth-time">{plantSigned(item.decision) ? "SIGNED" : localOnly ? "SAVED ON DEVICE" : "PENDING"}</div>
              {!plantSigned(item.decision) ? (
                <button type="button" className="btn" onClick={() => openSignOff(item)}>
                  SIGN OFF
                </button>
              ) : null}
            </article>
          );
        })}
        <article className="auth">
          <header>
            <span className="idx">REQ</span>
            <h3>Permit Authorizer</h3>
          </header>
          <div className="auth-name">{authorizerName}</div>
          <div className="auth-time">FINAL AUTHORIZATION</div>
          {readyToAuthorize ? <p className="kicker">READY TO AUTHORIZE</p> : null}
          <button
            type="button"
            className="btn btn-next"
            disabled={!readyToAuthorize}
            onClick={() => { setMessage(""); setConfirming("PERMIT_AUTHORIZER"); }}
          >
            AUTHORIZE &amp; ISSUE PERMIT
          </button>
        </article>
      </div>

      {message || signError ? <p className="form-error">{message || signError}</p> : null}

      <div className="blocker">
        <div className="kicker">PERMIT READINESS</div>
        {readinessFromDraft(form).map((issue) => (
          <button key={issue.code} type="button" className={`readiness-row${issue.status === "COMPLETE" ? " is-complete" : ""}`} onClick={() => openReadinessIssue(onOpen, issue)}>
            <span>{issue.label}</span>
            <strong>{issue.status === "REQUIRED" ? "REQUIRED" : "COMPLETE"}</strong>
          </button>
        ))}
        {first ? (
          <div className="readiness-action">
            <p>{gaps.length} {gaps.length === 1 ? "ITEM REQUIRES ATTENTION" : "ITEMS REQUIRE ATTENTION"}</p>
            <button type="button" className="btn" onClick={() => onOpen(reviewStepFor(first))}>Review {first}</button>
          </div>
        ) : null}
        {plant?.missing.length ? (
          <ul className="personnel-need">
            {plant.missing.map((gap) => (
              <li key={gap}>{gap}</li>
            ))}
          </ul>
        ) : null}
      </div>

      {confirming ? (
        <AdminEditorModal
          title={confirming === "PERMIT_AUTHORIZER" ? "AUTHORIZE & ISSUE" : `${confirming.replaceAll("_", " ")} SIGN-OFF`}
          code={plant?.permitNumber || form.permitNumber || form.code || "DRAFT"}
          subtitle={`Signing as ${identity.user?.displayName || "—"}`}
          primaryLabel={confirming === "PERMIT_AUTHORIZER" ? "AUTHORIZE & ISSUE PERMIT" : "CONFIRM SIGN-OFF"}
          onClose={() => { setConfirming(null); setMessage(""); }}
          onSave={() => void runConfirm()}
          error={message || undefined}
        >
          <p className="correction-copy">{SIGN_OFF_ATTESTATIONS[confirming] || SIGNATURE_ATTESTATION}</p>
          <p className="correction-copy">The signed-in user confirms this action. A routine PIN is not requested.</p>
        </AdminEditorModal>
      ) : null}
      {pad ? (
        <AdminEditorModal
          title={`${pad.label.toUpperCase()} SIGN-OFF`}
          code={plant?.permitNumber || form.permitNumber || form.code || "DRAFT"}
          subtitle={pad.assignedName}
          primaryLabel="CONFIRM SIGN-OFF"
          onClose={() => { setPad(null); setStrokes(""); setMessage(""); }}
          onSave={() => void confirmPad()}
          error={message || undefined}
        >
          <p className="correction-copy">{SIGNATURE_ATTESTATION}</p>
          <p className="field-help">Signature</p>
          <SignaturePad onChange={(value) => setStrokes(value)} />
          <button type="button" className="btn btn-ghost" onClick={() => { setPad(null); setStrokes(""); setMessage(""); }}>
            CANCEL
          </button>
        </AdminEditorModal>
      ) : null}
    </Section>
  );
}
