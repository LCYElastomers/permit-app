import { useEffect, useState } from "react";
import { AdminEditorModal } from "./admin";
import { PinInput } from "./PinInput";
import { useDevice } from "../services/device";
import { useIdentity } from "../services/identity";
import { blockingItemCopy, lifecyclePrompt, presentLifecycleGate } from "../services/lifecyclePrompt";
import { approvalActionLabel, authorizationFacts, authorizationHistory, currentAuthorization, effectiveApprovals, permitWhen, revisionLabel } from "../services/permitDetailPresentation";
import { acknowledgeEquipment, actOnPlantPermit, assignEquipmentOwner, canPerform, closePlantPermit, copyPlantPermit, correctPlantReadiness, eligibleAssignees, getPlantPermit, listPlantUsers, notifyPlantPermitsChanged, permitFromPlant, pinMessage, returnPlantPermitForCorrection, signPlantCloseout, withdrawPlantAuthorization } from "../services/plantDirectory";
import { atmosphereFactsForType, buildReadinessIssues, readinessAllowsAuthorization, type ReadinessIssue } from "../services/readinessIssues";
import { confirmationBody, fetchLifecycleRequiresPin } from "../services/signOff";
import { CONTROLS, HAZARDS } from "../workflow";
import { serverPermitType } from "../services/generalWorkDraft";
import { usePermits } from "../state/PermitStore";
import { kindTitle } from "../workflow";
import type { Permit } from "../types";

export function AuthorizationHistory({ permit }: { permit: Permit }) {
  const record = permit.plantRecord;
  const [historyOpen, setHistoryOpen] = useState(false);
  if (!record) return null;
  const history = authorizationHistory(
    record.approvals,
    (record.authorizationHistory ?? []).map((item) => ({
      revision: item.revision,
      action: approvalActionLabel(item.action, ""),
      person: item.displayName,
      at: item.at,
      permitUserCode: item.permitUserCode,
      userId: item.userId,
      reason: item.reason ?? null,
      code: item.action,
    })),
  );
  if (history.length === 0) return null;
  return (
    <div className="auth-history-wrap">
      <button type="button" className="btn btn-ghost" onClick={() => setHistoryOpen((open) => !open)}>
        {historyOpen ? "Hide authorization history" : "View authorization history"}
      </button>
      {historyOpen ? (
        <ol className="auth-history">
          {history.map((item, index) => (
            <li key={`${item.revision}-${item.action}-${item.at}-${index}`}>
              {revisionLabel(item.revision) ? <div className="kicker">{revisionLabel(item.revision)}</div> : null}
              <strong>{item.action}</strong>
              {item.person ? <div>{item.person}</div> : null}
              {item.at ? <div>{permitWhen(item.at)}</div> : null}
              {item.reason ? <div>Reason: {item.reason}</div> : null}
              {item.permitUserCode || item.userId ? (
                <div className="auth-identity mono">{[item.permitUserCode, item.userId].filter(Boolean).join(" · ")}</div>
              ) : null}
            </li>
          ))}
        </ol>
      ) : null}
    </div>
  );
}

export function AuthorizationPanel({ permit, onUpdated }: { permit: Permit; onUpdated: (permit: Permit) => void }) {
  const identity = useIdentity();
  const { link } = useDevice();
  const { openCorrection, go } = usePermits();
  const record = permit.plantRecord;
  const [pin, setPin] = useState("");
  const [requirePin, setRequirePin] = useState(true);
  const [confirming, setConfirming] = useState(false);
  const [returning, setReturning] = useState(false);
  const [withdrawing, setWithdrawing] = useState(false);
  const [correcting, setCorrecting] = useState<ReadinessIssue | null>(null);
  const [confirmCorrection, setConfirmCorrection] = useState(false);
  const [correctionValue, setCorrectionValue] = useState("");
  const [correctionFields, setCorrectionFields] = useState<Record<string, string>>({});
  const [correctionChoices, setCorrectionChoices] = useState<string[]>([]);
  const [assignees, setAssignees] = useState<{ id: string; displayName: string; jobTitle: string; status: string }[]>([]);
  const [assigneeId, setAssigneeId] = useState("");
  const [correctionError, setCorrectionError] = useState("");
  const [reason, setReason] = useState("CONDITIONS_CHANGED");
  const [comments, setComments] = useState("");
  const [message, setMessage] = useState("");
  const [operational, setOperational] = useState<null | "suspend" | "review" | "acknowledge">(null);
  const [suspendReason, setSuspendReason] = useState("EMERGENCY");
  const [ownerId, setOwnerId] = useState("");
  const [owners, setOwners] = useState<{ id: string; displayName: string }[]>([]);
  const [assigningOwner, setAssigningOwner] = useState(false);
  const [closing, setClosing] = useState(false);
  const [closeNotes, setCloseNotes] = useState("");
  const [closeChecks, setCloseChecks] = useState<Record<string, boolean>>({});
  const [closeNa, setCloseNa] = useState<Record<string, boolean>>({});
  const closeoutOptional = new Set(["TEMPORARY_PROTECTION", "ISOLATION_DISPOSITION", "PERMIT_SPECIFIC"]);
  const closeoutItems = [
    ["WORK_COMPLETED", "Work completed"],
    ["WORK_AREA_RESTORED", "Work area restored"],
    ["TOOLS_REMOVED", "Tools/material removed"],
    ["TEMPORARY_PROTECTION", "Temporary protection removed or accounted for"],
    ["EQUIPMENT_SAFE", "Equipment returned to safe condition"],
    ["ISOLATION_DISPOSITION", "Isolation disposition complete"],
    ["PERMIT_SPECIFIC", "Permit-specific closeout requirements complete"],
  ] as const;
  useEffect(() => {
    setPin("");
    setConfirming(false);
  }, [identity.user?.id, permit.serverPermitId]);
  useEffect(() => {
    if (!identity.token) return;
    void fetchLifecycleRequiresPin(identity.token).then(setRequirePin).catch(() => setRequirePin(true));
  }, [identity.token]);
  if (!record || !permit.serverPermitId) return null;
  const effective = effectiveApprovals(record.approvals, record.authorizationHistory ?? []);
  const shown = presentLifecycleGate(lifecyclePrompt({
    status: record.status,
    jobDescription: permit.jobDescription,
    workOrder: permit.workOrder,
    hazards: permit.hazards,
    controls: permit.precautions,
    ppe: permit.ppe,
    modules: permit.conditions.map((item) => item.value),
    missing: record.missing,
    approvals: effective,
    canAuthorize: canPerform(identity.user, "PERMIT_AUTHORIZER"),
    canAccept: canPerform(identity.user, "CRAFT_RECEIVER"),
    canCorrect: canPerform(identity.user, "PERMIT_AUTHORIZER") || canPerform(identity.user, "REQUESTER"),
    actorId: identity.user?.id ?? null,
    createdBy: record.createdBy ?? null,
    allowSelfAuthorization: true,
    equipmentOwnerReady: record.approvals.some((item) => item.decision === "EQUIPMENT_READY"),
    receiverAccepted: record.approvals.some((item) => item.decision === "ACCEPTED"),
    permitType: serverPermitType(permit.kind),
    atmosphericRecorded: record.atmosphericRecorded,
    adminReviewState: record.adminReviewState ?? undefined,
  }), {
    plantReady: link.link === "ready" && Boolean(identity.token),
    pinActive: identity.user?.pinState === "ACTIVE",
  });
  const edit = (step = 0) => openCorrection(permit, step);
  const summary = currentAuthorization(effective, record.revision);
  const issues = buildReadinessIssues({
    permitType: serverPermitType(permit.kind),
    jobDescription: permit.jobDescription,
    workOrder: permit.workOrder,
    areaName: record.areaName ?? permit.area,
    otherAreaDescription: record.otherAreaDescription ?? undefined,
    hazards: permit.hazards,
    controls: permit.precautions,
    ppe: permit.ppe,
    modules: permit.conditions.map((item) => item.value.replaceAll(" ", "_")),
    missing: record.missing,
    atmosphericRecorded: record.atmosphericRecorded,
    atmosphereFacts: record.atmosphereFacts,
    assignments: record.assignments ?? [],
    status: record.status,
  });
  const visibleIssues = record.status === "AUTHORIZED" && issues.some((item) => item.stage === "authorization" && item.status === "REQUIRED")
    ? issues
    : record.status === "PENDING_REVIEW" || record.status === "DRAFT"
      ? issues.filter((item) => item.stage === "authorization")
      : issues.filter((item) => item.stage === "activation");
  const attention = visibleIssues.filter((item) => item.status === "REQUIRED").length;
  const openIssue = (issue: ReadinessIssue) => {
    if (record.status === "ACTIVE") {
      setMessage("Suspend this Permit before correcting it. Work stays authorized until the Permit is suspended.");
      return;
    }
    if (issue.status === "COMPLETE") return;
    setCorrectionError("");
    setCorrectionValue("");
    const seeded: Record<string, string> = {};
    for (const fact of atmosphereFactsForType(serverPermitType(permit.kind))) {
      seeded[fact.name] = record.atmosphereFacts?.find((item) => item.name === fact.name)?.value ?? "";
    }
    setCorrectionFields(seeded);
    setCorrectionChoices(issue.mode === "hazards" ? [] : issue.mode === "controls" ? [] : issue.mode === "ppe" ? [] : []);
    setAssigneeId("");
    setAssignees([]);
    if (record.status === "AUTHORIZED") {
      setCorrecting(issue);
      setConfirmCorrection(true);
      return;
    }
    setConfirmCorrection(false);
    setCorrecting(issue);
    if (issue.mode === "person" && issue.qualification && identity.token) {
      void eligibleAssignees(identity.token, issue.qualification)
        .then((rows) => setAssignees(rows))
        .catch(() => setCorrectionError("CHANGE NOT SAVED\nPermit Control could not read eligible users. Your correction remains in the editor."));
    }
  };
  const saveCorrection = async () => {
    if (!identity.token || !permit.serverPermitId || !correcting) return;
    const atmosphereFields = correcting.mode === "atmosphere"
      ? atmosphereFactsForType(serverPermitType(permit.kind))
        .map((item) => ({ name: item.name, value: (correctionFields[item.name] ?? "").trim() }))
        .filter((item) => item.value.length > 0)
      : [];
    const value = correcting.mode === "hazards" || correcting.mode === "controls" || correcting.mode === "ppe"
      ? correctionChoices.join(", ")
      : correctionValue.trim();
    if (correcting.mode === "atmosphere" && atmosphereFields.length === 0) {
      setCorrectionError("CHANGE NOT SAVED\nEnter the atmospheric monitoring statement. Your correction remains in the editor.");
      return;
    }
    if (correcting.mode === "atmosphere" && atmosphereFields.some((item) => item.value.length > 500)) {
      setCorrectionError("CHANGE NOT SAVED\nAtmospheric monitoring text is too long. Your correction remains in the editor.");
      return;
    }
    if (correcting.mode === "person" && !assigneeId) {
      setCorrectionError("CHANGE NOT SAVED\nChoose an eligible Permit Control user. Your correction remains in the editor.");
      return;
    }
    if (correcting.mode !== "person" && correcting.mode !== "atmosphere" && !value) {
      setCorrectionError("CHANGE NOT SAVED\nEnter the missing information. Your correction remains in the editor.");
      return;
    }
    setCorrectionError("");
    try {
      const updated = await correctPlantReadiness(identity.token, permit.serverPermitId, {
        code: correcting.code,
        value: correcting.mode === "person" || correcting.mode === "atmosphere" ? undefined : value,
        fields: correcting.mode === "atmosphere" ? atmosphereFields : undefined,
        assigneeId: correcting.mode === "person" ? assigneeId : undefined,
        acknowledgeAuthorization: record.status === "AUTHORIZED",
      });
      onUpdated(permitFromPlant(updated));
      notifyPlantPermitsChanged();
      setCorrecting(null);
      setConfirmCorrection(false);
    } catch (error) {
      setCorrectionError(`CHANGE NOT SAVED\n${pinMessage(error)} Your correction remains in the editor.`);
    }
  };
  const closeReturn = () => {
    setReturning(false);
    setMessage("");
  };
  const returnForCorrection = async () => {
    if (!identity.token || !permit.serverPermitId) {
      setMessage("Plant Link has not established a Permit Control session.");
      return;
    }
    if (link.link !== "ready") {
      setMessage("Plant Link must be READY before an authorized permit can be returned for correction.");
      return;
    }
    setMessage("");
    try {
      await returnPlantPermitForCorrection(identity.token, permit.serverPermitId, record.revision);
      const updated = permitFromPlant(await getPlantPermit(permit.serverPermitId));
      onUpdated(updated);
      notifyPlantPermitsChanged();
      setReturning(false);
      openCorrection(updated, shown.focusStep);
    } catch (error) {
      setMessage(pinMessage(error));
    }
  };
  const closeWithdraw = () => {
    setWithdrawing(false);
    setPin("");
    setMessage("");
    setComments("");
    setReason("CONDITIONS_CHANGED");
  };
  const withdrawAuthorization = async () => {
    if (!identity.token || !permit.serverPermitId) {
      setMessage("Plant Link has not established a Permit Control session.");
      return;
    }
    if (link.link !== "ready") {
      setMessage("Plant Link must be READY before authorization can be withdrawn.");
      return;
    }
    if (reason === "OTHER" && comments.trim().length === 0) {
      setMessage("Comments are required when the reason is Other.");
      return;
    }
    setMessage("");
    try {
      await withdrawPlantAuthorization(identity.token, permit.serverPermitId, pin, record.revision, reason, comments);
      onUpdated(permitFromPlant(await getPlantPermit(permit.serverPermitId)));
      notifyPlantPermitsChanged();
      setPin("");
      setWithdrawing(false);
      setComments("");
      setReason("CONDITIONS_CHANGED");
    } catch (error) {
      setPin("");
      setMessage(pinMessage(error));
    }
  };
  const refreshPlant = async () => {
    if (!permit.serverPermitId) return;
    onUpdated(permitFromPlant(await getPlantPermit(permit.serverPermitId)));
    notifyPlantPermitsChanged();
  };
  const run = async () => {
    const action = operational === "suspend" ? "suspend" : operational === "review" ? "review" : operational === "acknowledge" ? "acknowledge" : shown.action;
    if (!action || !identity.token || !permit.serverPermitId) {
      setMessage("Plant Link has not established a Permit Control session.");
      return;
    }
    setMessage("");
    try {
      const policyPin = await fetchLifecycleRequiresPin(identity.token);
      setRequirePin(policyPin);
      if (policyPin && !pin.trim()) {
        setMessage("Enter your Permit Control PIN to continue.");
        return;
      }
      const confirm = confirmationBody(record.revision, policyPin ? pin : null, policyPin);
      if (action === "acknowledge") {
        await acknowledgeEquipment(identity.token, permit.serverPermitId, record.revision, {
          pin: confirm.pin,
          confirmationMethod: confirm.confirmationMethod,
        });
      } else {
        await actOnPlantPermit(identity.token, permit.serverPermitId, action, record.revision, {
          pin: confirm.pin,
          confirmationMethod: confirm.confirmationMethod,
          actingRole: shown.actingRole ?? undefined,
          reason: suspendReason,
        });
      }
      onUpdated(permitFromPlant(await getPlantPermit(permit.serverPermitId!)));
      notifyPlantPermitsChanged();
      setPin("");
      setConfirming(false);
      setOperational(null);
    } catch (error) {
      setPin("");
      setMessage(pinMessage(error));
    }
  };

  return (
    <>
      <section className="detail-readiness">
        <div className="next-action">
          <div className="kicker">Next action</div>
          <strong>{shown.nextTitle}</strong>
          {shown.nextDetail ? <p>{shown.nextDetail}</p> : null}
        </div>
        {visibleIssues.length > 0 ? (
          <div className="personnel-block">
            <div className="kicker">{record.status === "PENDING_REVIEW" || shown.gaps.length > 0 ? "Required before authorization" : "Required before activation"}</div>
            {record.status === "PENDING_REVIEW" && readinessAllowsAuthorization(issues) ? <p className="readiness-note">PERMIT READY FOR AUTHORIZATION</p> : null}
            {attention > 0 ? <p className="readiness-note">{attention} {attention === 1 ? "ITEM REQUIRES ATTENTION" : "ITEMS REQUIRE ATTENTION"}</p> : null}
            <ul className="personnel-need">
              {visibleIssues.map((item) => (
                <li key={item.code}>
                  <button
                    type="button"
                    className={`readiness-row${item.status === "COMPLETE" ? " is-complete" : ""}`}
                    onClick={() => openIssue(item)}
                    disabled={item.status === "COMPLETE"}
                  >
                    <span>{item.label}</span>
                    <span className={item.status === "REQUIRED" ? "personnel-state" : "personnel-state is-complete"}>
                      {item.detail}{item.status === "REQUIRED" && record.status !== "ACTIVE" ? "  >" : ""}
                    </span>
                  </button>
                </li>
              ))}
            </ul>
          </div>
        ) : null}
        {shown.blocked && shown.gaps.length === 0 && shown.personnel.length === 0 ? <p className="readiness-note">{shown.blocked}</p> : null}
        {shown.action || shown.correction === "edit" || shown.correction === "return" || shown.withdraw ? (
          <div className="permit-actions">
            <div className="kicker">Permit actions</div>
            <div className="permit-action-row">
              {shown.action && shown.actionLabel ? (
                <button type="button" className="btn" onClick={() => { setMessage(""); setPin(""); setConfirming(true); }}>{shown.actionLabel}</button>
              ) : null}
              {shown.correction === "edit" ? (
                <button type="button" className="btn" onClick={() => edit(shown.focusStep)}>Edit permit</button>
              ) : null}
              {shown.correction === "return" ? (
                <button type="button" className="btn" id="return-for-correction" onClick={() => { setMessage(""); setReturning(true); }}>
                  Return for correction
                </button>
              ) : null}
              {shown.withdraw ? (
                <button type="button" className="btn btn-withdraw" id="withdraw-authorization" onClick={() => { setPin(""); setMessage(""); setWithdrawing(true); }}>
                  WITHDRAW AUTHORIZATION
                </button>
              ) : null}
              {record.status !== "ACTIVE" && record.status !== "CLOSED" && record.status !== "SUSPENDED" && !record.approvals.some((item) => item.decision === "EQUIPMENT_READY") && canPerform(identity.user, "PERMIT_AUTHORIZER") ? (
                <button type="button" className="btn" onClick={() => {
                  setMessage("");
                  setAssigningOwner(true);
                  if (identity.token) {
                    void listPlantUsers(identity.token, "", "enabled")
                      .then((rows) => setOwners(rows.map((item) => ({ id: item.id, displayName: item.displayName }))))
                      .catch(() => setMessage("Permit Control could not read users."));
                  }
                }}>Assign equipment owner</button>
              ) : null}
              {record.status !== "ACTIVE" && record.status !== "CLOSED" && record.status !== "SUSPENDED" && record.equipmentOwner && !record.approvals.some((item) => item.decision === "EQUIPMENT_READY") ? (
                <button type="button" className="btn" onClick={() => { setPin(""); setMessage(""); setOperational("acknowledge"); setConfirming(true); }}>Confirm equipment ready</button>
              ) : null}
              {record.status === "ACTIVE" ? (
                <button type="button" className="btn" onClick={() => { setPin(""); setMessage(""); setSuspendReason("EMERGENCY"); setOperational("suspend"); setConfirming(true); }}>Suspend permit</button>
              ) : null}
              {record.status === "ACTIVE" || record.status === "SUSPENDED" ? (
                <button type="button" className="btn" onClick={() => { setMessage(""); setPin(""); setClosing(true); }}>Close out permit</button>
              ) : null}
              {record.status === "CLOSED" || record.status === "SUSPENDED" ? (
                <button type="button" className="btn" onClick={() => {
                  if (!identity.token || !permit.serverPermitId) return;
                  void copyPlantPermit(identity.token, permit.serverPermitId)
                    .then(async (created) => {
                      onUpdated(permitFromPlant(await getPlantPermit(created.permitId)));
                      notifyPlantPermitsChanged();
                    })
                    .catch((error) => setMessage(pinMessage(error)));
                }}>Create new from previous</button>
              ) : null}
              {record.status === "CLOSED" && record.adminReviewState === "AWAITING_REVIEW" && canPerform(identity.user, "CLOSED_PERMIT_REVIEWER") ? (
                <button type="button" className="btn" onClick={() => { setPin(""); setMessage(""); setOperational("review"); setConfirming(true); }}>Mark reviewed</button>
              ) : null}
            </div>
          </div>
        ) : null}
        {summary.length > 0 ? (
          <div className="auth-summary">
            <div className="kicker">Authorization</div>
            {summary.map((item) => (
              <div key={item.actingRole} className="auth-facts">
                {authorizationFacts(item.actingRole, item.displayName, item.at).map((fact) => (
                  <p key={fact.label}>
                    <span>{fact.label}:</span>{" "}
                    {fact.when ? <span className="auth-when">{fact.value}</span> : <span>{fact.value}</span>}
                  </p>
                ))}
              </div>
            ))}
          </div>
        ) : null}
        {message && !returning && !confirming && !withdrawing ? <p className="form-error">{message}</p> : null}
      </section>
      {correcting && confirmCorrection ? (
        <AdminEditorModal
          title="CORRECT AUTHORIZED PERMIT"
          code={permit.id}
          subtitle={`${kindTitle(permit.kind)} · REV ${permit.revision}`}
          primaryLabel="Continue"
          onClose={() => { setCorrecting(null); setConfirmCorrection(false); setCorrectionError(""); }}
          onSave={() => {
            setConfirmCorrection(false);
            if (correcting.mode === "person" && correcting.qualification && identity.token) {
              void eligibleAssignees(identity.token, correcting.qualification).then(setAssignees).catch(() => setCorrectionError("CHANGE NOT SAVED\nPermit Control could not read eligible users. Your correction remains in the editor."));
            }
          }}
          error={correctionError || undefined}
        >
          <p className="correction-copy">This Permit has already been authorized.</p>
          <p className="correction-copy">Changing this Permit will create a new revision and invalidate the current authorization.</p>
          <p className="correction-copy">The updated Permit must be authorized again before work may become Active.</p>
          <p className="correction-copy">CORRECTING: {correcting.label}</p>
        </AdminEditorModal>
      ) : null}
      {correcting && !confirmCorrection ? (
        <AdminEditorModal
          title={correcting.mode === "person" ? `ASSIGN ${correcting.label.toUpperCase()}` : correcting.label}
          code={permit.id}
          subtitle={`${kindTitle(permit.kind)} · REV ${permit.revision}`}
          primaryLabel="Save & return to permit"
          onClose={() => { setCorrecting(null); setCorrectionError(""); }}
          onSave={() => void saveCorrection()}
          error={correctionError || undefined}
        >
          {correcting.mode === "person" ? (
            assignees.length === 0 ? (
              <>
                <p className="correction-copy">NO ELIGIBLE USERS AVAILABLE</p>
                <p className="correction-copy">This requirement cannot be completed until an appropriately qualified Permit Control user is assigned.</p>
                {canPerform(identity.user, "ADMIN") ? (
                  <button type="button" className="btn" onClick={() => { setCorrecting(null); go("administration"); }}>Open qualification administration</button>
                ) : null}
              </>
            ) : (
              <div className="admin-checks">
                {assignees.map((person) => (
                  <label key={person.id} className="admin-check">
                    <input type="radio" name="assignee" checked={assigneeId === person.id} onChange={() => setAssigneeId(person.id)} />
                    <span>
                      <strong>{person.displayName}</strong>
                      <span>{person.jobTitle || correcting.label}</span>
                      <span>{person.status === "CURRENT" ? "CURRENT" : person.status}</span>
                    </span>
                  </label>
                ))}
              </div>
            )
          ) : correcting.mode === "atmosphere" ? (
            <>
              {atmosphereFactsForType(serverPermitType(permit.kind)).map((fact) => (
                <label key={fact.name} className="form-field">
                  <span>{fact.label}</span>
                  <input
                    value={correctionFields[fact.name] ?? ""}
                    onChange={(event) => setCorrectionFields((current) => ({ ...current, [fact.name]: event.target.value }))}
                  />
                </label>
              ))}
            </>
          ) : correcting.mode === "hazards" || correcting.mode === "controls" || correcting.mode === "ppe" ? (
            <div className="admin-checks">
              {correcting.mode === "ppe" ? <p className="correction-copy">Plant standard PPE is applied when it has been configured. No plant-standard PPE has been configured.</p> : null}
              {correcting.mode === "ppe" ? <p className="kicker">Additional PPE</p> : null}
              {(correcting.mode === "hazards" ? HAZARDS : correcting.mode === "controls" ? CONTROLS : ["Welding hood", "Face shield", "Specialty gloves", "Respiratory protection", "Fall protection", "Arc-rated PPE"]).map((choice) => (
                <label key={choice} className="admin-check">
                  <input
                    type="checkbox"
                    checked={correctionChoices.includes(choice)}
                    onChange={() => setCorrectionChoices((current) => current.includes(choice) ? current.filter((item) => item !== choice) : [...current, choice])}
                  />
                  <span>{choice}</span>
                </label>
              ))}
            </div>
          ) : (
            <label className="form-field">
              <span>{correcting.label}</span>
              <input value={correctionValue} onChange={(event) => setCorrectionValue(event.target.value)} />
            </label>
          )}
          {correctionError ? <button type="button" className="btn" onClick={() => void saveCorrection()}>Try again</button> : null}
        </AdminEditorModal>
      ) : null}
      {closing ? (
        <AdminEditorModal
          title="CLOSE OUT PERMIT"
          code={permit.id}
          subtitle={`${kindTitle(permit.kind)} · REV ${permit.revision}`}
          primaryLabel="Close permit"
          onClose={() => { setClosing(false); setPin(""); setMessage(""); }}
          onSave={() => {
            const token = identity.token;
            const serverPermitId = permit.serverPermitId;
            if (!token || !serverPermitId) return;
            const checklist = closeoutItems.map(([code]) => ({ code, completed: Boolean(closeChecks[code]), notApplicable: !closeChecks[code] && closeoutOptional.has(code) && Boolean(closeNa[code]) }));
            void (async () => {
              const policyPin = await fetchLifecycleRequiresPin(token);
              setRequirePin(policyPin);
              if (policyPin && !pin.trim()) {
                setMessage("Enter your Permit Control PIN to continue.");
                return;
              }
              const confirm = confirmationBody(record.revision, policyPin ? pin : null, policyPin);
              await closePlantPermit(token, serverPermitId, checklist, closeNotes, record.revision, {
                pin: confirm.pin,
                confirmationMethod: confirm.confirmationMethod,
              });
              onUpdated(permitFromPlant(await getPlantPermit(serverPermitId)));
              notifyPlantPermitsChanged();
              setClosing(false);
              setPin("");
            })().catch((error) => setMessage(`${pinMessage(error)} Your closeout remains in the editor.`));
          }}
          error={message || undefined}
        >
          <div className="admin-checks">
            {closeoutItems.map(([code, label]) => (
              <label key={code} className="admin-check">
                <input type="checkbox" checked={Boolean(closeChecks[code])} onChange={() => setCloseChecks((current) => ({ ...current, [code]: !current[code] }))} />
                <span>{label}</span>
                {closeoutOptional.has(code) ? (
                  <span>
                    <input type="checkbox" checked={Boolean(closeNa[code])} onChange={() => setCloseNa((current) => ({ ...current, [code]: !current[code] }))} />
                    N/A
                  </span>
                ) : null}
              </label>
            ))}
          </div>
          <label className="form-field">
            <span>Closeout notes</span>
            <textarea value={closeNotes} onChange={(event) => setCloseNotes(event.target.value)} />
          </label>
          <div className="permit-action-row">
            <button type="button" className="btn" onClick={() => {
              const token = identity.token;
              const serverPermitId = permit.serverPermitId;
              if (!token || !serverPermitId) return;
              void (async () => {
                const policyPin = await fetchLifecycleRequiresPin(token);
                const confirm = confirmationBody(record.revision, policyPin ? pin : null, policyPin);
                await signPlantCloseout(token, serverPermitId, "EQUIPMENT_OWNER", record.revision, {
                  pin: confirm.pin,
                  confirmationMethod: confirm.confirmationMethod,
                });
                await refreshPlant();
              })().catch((error) => setMessage(pinMessage(error)));
            }}>Equipment owner sign-off</button>
            <button type="button" className="btn" onClick={() => {
              const token = identity.token;
              const serverPermitId = permit.serverPermitId;
              if (!token || !serverPermitId) return;
              void (async () => {
                const policyPin = await fetchLifecycleRequiresPin(token);
                const confirm = confirmationBody(record.revision, policyPin ? pin : null, policyPin);
                await signPlantCloseout(token, serverPermitId, "CRAFT_RECEIVER", record.revision, {
                  pin: confirm.pin,
                  confirmationMethod: confirm.confirmationMethod,
                });
                await refreshPlant();
              })().catch((error) => setMessage(pinMessage(error)));
            }}>Permit receiver sign-off</button>
          </div>
          <p className="correction-copy">Equipment owner: {record.approvals.some((item) => item.decision === "CLOSEOUT_EQUIPMENT_OWNER") ? "signed" : record.equipmentOwner || "not signed"}</p>
          <p className="correction-copy">Permit receiver: {record.approvals.some((item) => item.decision === "CLOSEOUT_PERMIT_RECEIVER") ? "signed" : record.permitReceiver || "not signed"}</p>
          <p className="correction-copy">Permit authorizer signs when this Permit is closed.</p>
          {requirePin ? <PinInput label="PIN" purpose="current" value={pin} onChange={setPin} /> : (
            <p className="correction-copy">Signing as {identity.user?.displayName}. Confirm to record the closeout decision.</p>
          )}
        </AdminEditorModal>
      ) : null}
      {assigningOwner ? (
        <AdminEditorModal
          title="EQUIPMENT OWNER"
          code={permit.id}
          subtitle={`${kindTitle(permit.kind)} · REV ${permit.revision}`}
          primaryLabel="Assign equipment owner"
          onClose={() => { setAssigningOwner(false); setMessage(""); }}
          onSave={() => {
            if (!identity.token || !permit.serverPermitId || !ownerId) {
              setMessage("Choose a Permit Control user.");
              return;
            }
            void assignEquipmentOwner(identity.token, permit.serverPermitId, ownerId)
              .then(() => refreshPlant())
              .then(() => setAssigningOwner(false))
              .catch((error) => setMessage(pinMessage(error)));
          }}
          error={message || undefined}
        >
          <label className="form-field">
            <span>Equipment owner</span>
            <select value={ownerId} onChange={(event) => setOwnerId(event.target.value)}>
              <option value="">Select user</option>
              {owners.map((person) => <option key={person.id} value={person.id}>{person.displayName}</option>)}
            </select>
          </label>
        </AdminEditorModal>
      ) : null}
      {confirming && (shown.action || operational) ? (
        <AdminEditorModal
          title={operational === "suspend" ? "SUSPEND PERMIT" : operational === "review" ? "MARK REVIEWED" : operational === "acknowledge" ? "EQUIPMENT READY" : shown.nextTitle}
          code={permit.id}
          subtitle={`${kindTitle(permit.kind)} · REV ${permit.revision}`}
          primaryLabel={operational === "suspend" ? "Suspend permit" : operational === "review" ? "Mark reviewed" : operational === "acknowledge" ? "Confirm equipment ready" : shown.actionLabel ?? shown.nextTitle}
          onClose={() => { setConfirming(false); setOperational(null); setPin(""); setMessage(""); }}
          onSave={() => void run()}
          error={message || undefined}
        >
          <p className="correction-copy">{permit.area || "No area"} · Signing as {identity.user?.displayName}</p>
          {operational === "suspend" ? (
            <label className="form-field">
              <span>Abnormal condition</span>
              <select value={suspendReason} onChange={(event) => setSuspendReason(event.target.value)}>
                <option value="EMERGENCY">Emergency</option>
                <option value="EVACUATION">Evacuation</option>
                <option value="UNSAFE_CONDITION">Unsafe condition</option>
                <option value="PROCESS_CHANGE">Process condition change</option>
                <option value="SAFETY_CONTROL_LOST">Loss of required safety control</option>
                <option value="OTHER">Other legitimate interruption</option>
              </select>
            </label>
          ) : null}
          {requirePin ? <PinInput label="PIN" purpose="current" value={pin} onChange={setPin} /> : (
            <p className="correction-copy">Confirm to record this decision for the authenticated acting user.</p>
          )}
        </AdminEditorModal>
      ) : null}
      {returning ? (
        <AdminEditorModal
          title="Return permit for correction"
          code={permit.id}
          subtitle={`${kindTitle(permit.kind)} · REV ${permit.revision}`}
          primaryLabel="Return for correction"
          restoreId="return-for-correction"
          onClose={closeReturn}
          onSave={() => void returnForCorrection()}
          error={message || undefined}
        >
          <p className="correction-copy">This Permit has already been authorized.</p>
          <p className="correction-copy">Changing Permit conditions will create a new revision and invalidate the current authorization.</p>
          <p className="correction-copy">The updated Permit must be reviewed and authorized again before work may be activated.</p>
          {shown.gaps.length > 0 ? (
            <>
              <div className="kicker">Current blocking items</div>
              <ul>
                {shown.gaps.map((gap) => (
                  <li key={gap}>
                    <strong>{gap}</strong>
                    <div>{blockingItemCopy(gap)}</div>
                  </li>
                ))}
              </ul>
            </>
          ) : null}
        </AdminEditorModal>
      ) : null}
      {withdrawing ? (
        <AdminEditorModal
          title="WITHDRAW AUTHORIZATION"
          code={permit.id}
          subtitle={`${kindTitle(permit.kind)} · REV ${permit.revision}`}
          primaryLabel="WITHDRAW AUTHORIZATION"
          restoreId="withdraw-authorization"
          onClose={closeWithdraw}
          onSave={() => void withdrawAuthorization()}
          error={message || undefined}
        >
          <p className="correction-copy">Permit {permit.id} · {kindTitle(permit.kind)} · REV {permit.revision}</p>
          <p className="correction-copy">This Permit is currently AUTHORIZED but is not ACTIVE.</p>
          <p className="correction-copy">Withdrawing authorization returns the Permit to Pending Review.</p>
          <p className="correction-copy">Work remains NOT AUTHORIZED.</p>
          <label className="field">
            <span>Reason</span>
            <select value={reason} onChange={(event) => setReason(event.target.value)}>
              <option value="CONDITIONS_CHANGED">Conditions Changed</option>
              <option value="PERMIT_REQUIRES_CORRECTION">Permit Requires Correction</option>
              <option value="SCOPE_CHANGED">Scope Changed</option>
              <option value="AUTHORIZATION_ENTERED_IN_ERROR">Authorization Entered in Error</option>
              <option value="REQUIRED_INFORMATION_MISSING">Required Information Missing</option>
              <option value="OTHER">Other</option>
            </select>
          </label>
          <label className="field">
            <span>Comments</span>
            <textarea value={comments} rows={3} onChange={(event) => setComments(event.target.value)} />
          </label>
          <PinInput label="PIN" purpose="current" value={pin} onChange={setPin} />
        </AdminEditorModal>
      ) : null}
    </>
  );
}
