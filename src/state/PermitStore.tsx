/* eslint-disable react-refresh/only-export-components */
import {
  createContext,
  useContext,
  useCallback,
  useEffect,
  useRef,
  useState,
  type Dispatch,
  type ReactNode,
  type SetStateAction,
} from "react";
import { initialPermits, templates } from "../data/mock";
import { listLocalDrafts, persistGeneralWorkDraft, persistPermitCorrection } from "../services/generalWorkDraft";
import { LocalStoreFailure } from "../services/localStore";
import { onLocalStoreChanged } from "../services/localStore";
import { GENERAL_EXCLUSIONS, permitType } from "../permitTypes";
import { plantClock } from "../plantClock";
import { readStageScroll } from "../services/stageScroll";
import {
  applyMemory,
  initialMemories,
  resolveNavigationOrigin,
  type ListMemory,
  type MemoryKey,
  type NavigationOrigin,
} from "../services/navigationContext";
import type { ListScreen, Permit, PermitDraft, Screen } from "../types";
import {
  authorizationRoles,
  emptyDraft,
  shiftTime,
  statusFromLabel,
  statusLabel,
  titleCase,
} from "../workflow";
import { classificationsFromActivities } from "../services/workActivities";

interface PermitStoreValue {
  permits: Permit[];
  drafts: PermitDraft[];
  screen: Screen;
  origin: ListScreen;
  originSnapshot: NavigationOrigin | null;
  selectedId: string | null;
  readonlyDetail: boolean;
  listArea: string;
  activeView: "all" | "expiring";
  form: PermitDraft;
  updateForm: Dispatch<SetStateAction<PermitDraft>>;
  go: (screen: ListScreen) => void;
  showActive: (view?: "all" | "expiring", area?: string) => void;
  returnToOrigin: () => void;
  listMemory: (key: MemoryKey) => ListMemory;
  patchListMemory: (key: MemoryKey, patch: Partial<ListMemory>) => void;
  restoreToken: number;
  restoreScrollTop: () => number;
  openPermit: (id: string, from: ListScreen | "expiring", readonly?: boolean) => void;
  suspendPermit: (id: string, reason: string) => void;
  extendPermit: (id: string) => string;
  closePermit: (id: string) => void;
  reinstatePermit: (id: string) => void;
  saveDraft: () => Promise<PermitDraft>;
  loadDraft: (id: string) => void;
  openStoredPermit: (id: string, from: ListScreen | "expiring") => void;
  openPlantPermit: (permit: Permit, from: ListScreen | "expiring") => void;
  openCorrection: (permit: Permit, step?: number) => void;
  replacePlantPermit: (permit: Permit) => void;
  applyTemplate: (id: string) => void;
  issuePermit: () => string;
  resetForm: () => void;
}

const PermitStore = createContext<PermitStoreValue | null>(null);

function nextPermitId(permits: Permit[]): string {
  let max = 0;
  for (const permit of permits) {
    const match = /^PTW-2026-(\d+)$/.exec(permit.id);
    if (match) max = Math.max(max, Number(match[1]));
  }
  return `PTW-2026-${String(max + 1).padStart(5, "0")}`;
}

function ppeFrom(fields: Record<string, string>, controls: string[]): string[] {
  const listed = [fields.ppe, fields.electricalPpe].filter((item): item is string => Boolean(item?.trim()));
  if (listed.length > 0) return listed;
  return controls.includes("PPE") ? ["As stated on the JSA"] : [];
}

function permitFromDraft(draft: PermitDraft, id: string, time: string): Permit {
  const spec = permitType(draft.kind);
  const fields = draft.fields;
  const equipment =
    spec.place === "equipment" ? fields.vesselId || fields.equipmentSystem || fields.panel || draft.place : "";
  const location = spec.place === "location" ? fields.digLocation || draft.place : "";
  const roles = authorizationRoles(draft);
  const signoffs = roles.map((role) => {
    const signature = draft.signatures[role.id];
    return signature
      ? { role: role.label, name: signature.name, state: "signed" as const, time: signature.time }
      : { role: role.label, name: "", state: "outstanding" as const, time: "" };
  });
  const signedEvents = roles
    .filter((role) => draft.signatures[role.id])
    .map((role) => ({
      time: draft.signatures[role.id].time,
      label: `SIGNED - ${role.label.toUpperCase()}`,
      tone: "ok" as const,
    }))
    .sort((a, b) => a.time.localeCompare(b.time));

  const knownFields = new Set(spec.fields.map((item) => item.key));
  const conditions = spec.fields
    .filter((item) => fields[item.key]?.trim())
    .map((item) => ({ label: item.label, value: fields[item.key].trim() }));
  for (const [key, value] of Object.entries(fields)) {
    if (!value.trim() || knownFields.has(key) || key.startsWith("exclude") || key === "otherHazard" || key === "otherControl") continue;
    conditions.push({ label: titleCase(key), value: value.trim() });
  }
  if (draft.kind === "general") {
    for (const exclusion of GENERAL_EXCLUSIONS) {
      const value = fields[exclusion.key];
      if (value === "included") conditions.push({ label: exclusion.label, value: "Included" });
      if (value === "excluded") conditions.push({ label: exclusion.label, value: "Not included" });
    }
  }

  if (draft.fields.otherHazard?.trim()) {
    conditions.push({ label: "Other hazard", value: draft.fields.otherHazard.trim() });
  }
  if (draft.fields.otherControl?.trim()) {
    conditions.push({ label: "Other controls", value: draft.fields.otherControl.trim() });
  }

  return {
    id,
    kind: draft.kind,
    classifications: classificationsFromActivities(draft.activities ?? []).applicable.map((item) => item.code),
    status: "active",
    sample: true,
    authority: "sample",
    serverPermitId: null,
    revision: "01",
    area: draft.area,
    areaId: draft.areaId || undefined,
    equipment,
    location,
    work: draft.description.trim(),
    jobDescription: draft.description.trim(),
    workOrder: draft.workOrder.trim(),
    company: draft.company.trim(),
    companyType: draft.companyType,
    requester: draft.requester.trim(),
    requesterGroup: "",
    craft: draft.craft.trim(),
    shiftSupervisor: draft.signatures.supervisor?.name ?? "",
    attendant: draft.signatures.attendant?.name || fields.attendant || "",
    entrants: fields.entrant?.trim() ? [fields.entrant.trim()] : [],
    fireWatch: draft.signatures.firewatch?.name || fields.fireWatch || "",
    started: time,
    expires: draft.plannedEnd,
    issued: "21 Oct 2026",
    closed: "",
    issuedKey: "20261021",
    year: 2026,
    isolation: {
      required: fields.energyIsolation || fields.loto || (draft.controls.includes("LOTO") ? "Yes" : "—"),
      plan: "—",
      lockBox: fields.lockBox || "—",
      zeroEnergy: fields.zeroEnergy || "—",
      blinds: fields.blinds || fields.blindRequirements || "—",
    },
    readings: [],
    hazards: draft.hazards.map(titleCase),
    ppe: ppeFrom(fields, draft.controls),
    precautions: draft.controls.map(titleCase),
    attachments: [{ name: "JSA.pdf", note: "Job safety analysis referenced by this permit." }],
    history: [
      { time, label: "CREATED", tone: "neutral" },
      ...signedEvents,
      { time, label: "ACTIVE", tone: "alert" },
    ],
    suspension: null,
    signoffs,
    conditions,
  };
}

function storedStatus(value: string | undefined): Permit["status"] {
  if (value === "ACTIVE") return "active";
  if (value === "SUSPENDED") return "suspended";
  if (value === "EXPIRED") return "expired";
  if (value === "CLOSED" || value === "CANCELLED") return "closed";
  return "pending";
}

export function storedPermitRecord(draft: PermitDraft): Permit {
  const synced = Boolean(draft.permitNumber);
  const status = storedStatus(draft.lifecycleStatus);
  const permit = permitFromDraft(draft, draft.permitNumber ?? draft.id, draft.plannedStart || "");
  return {
    ...permit,
    status,
    sample: false,
    authority: synced ? "authoritative" : undefined,
    serverPermitId: synced ? draft.id : null,
    lifecycleStatus: draft.lifecycleStatus,
    revision: String(draft.currentRevision ?? 1).padStart(2, "0"),
    issued: "",
    closed: "",
    started: draft.plannedStart,
    attachments: [],
    suspension: null,
    signoffs: permit.signoffs.map((item) => ({ ...item, state: "outstanding" as const, time: "" })),
    history: [
      { time: draft.updated, label: "SAVED ON THIS DEVICE", tone: "neutral" },
      ...(draft.lifecycleStatus === "PENDING_REVIEW"
        ? [{ time: draft.updated, label: "SUBMITTED FOR REVIEW", tone: "neutral" as const }]
        : []),
    ],
  };
}

export function PermitProvider({ children }: { children: ReactNode }) {
  const [permits, setPermits] = useState<Permit[]>(() => structuredClone(initialPermits));
  const [drafts, setDrafts] = useState<PermitDraft[]>([]);
  const [screen, setScreen] = useState<Screen>("command");
  const [origin, setOrigin] = useState<ListScreen>("command");
  const [originSnapshot, setOriginSnapshot] = useState<NavigationOrigin | null>(null);
  const [memories, setMemories] = useState(initialMemories);
  const memoriesRef = useRef(memories);
  memoriesRef.current = memories;
  const restoreTop = useRef(0);
  const [restoreToken, setRestoreToken] = useState(0);
  const restoreScrollTop = useCallback(() => restoreTop.current, []);
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [readonlyDetail, setReadonlyDetail] = useState(false);
  const [listArea, setListArea] = useState("");
  const [activeView, setActiveView] = useState<"all" | "expiring">("all");
  const [form, setForm] = useState<PermitDraft>(() => emptyDraft());

  useEffect(() => {
    let stopped = false;
    const load = () => {
      void listLocalDrafts()
        .then((rows) => {
          if (stopped) return;
          setDrafts(rows);
          setForm((current) => {
            const next = rows.find((draft) => draft.id === current.id);
            if (!next) return current;
            return {
              ...current,
              permitNumber: next.permitNumber,
              outboxStatus: next.outboxStatus,
              updated: next.updated,
              lifecycleStatus: next.lifecycleStatus,
            };
          });
        })
        .catch(() => {
          if (!stopped) setDrafts([]);
        });
    };
    load();
    const stopWatch = onLocalStoreChanged(() => load());
    return () => {
      stopped = true;
      stopWatch();
    };
  }, []);

  const placeScroll = (top: number) => {
    restoreTop.current = top;
    setRestoreToken((value) => value + 1);
  };

  const capture = (from: ListScreen | "expiring") => {
    const next = resolveNavigationOrigin(from, memoriesRef.current, readStageScroll());
    setOriginSnapshot(next);
    setOrigin(next.route);
    if (next.permitStatus === "expiring") setActiveView("expiring");
    const memoryKey = next.key === "active" || next.key === "pending" || next.key === "suspended" || next.key === "expiring" || next.key === "drafts" || next.key === "archive" ? next.key : null;
    if (memoryKey) {
      setMemories((current) => ({ ...current, [memoryKey]: applyMemory(current[memoryKey], { scroll: next.memory.scroll }) }));
    }
  };

  const go = (next: ListScreen) => {
    setScreen(next);
    setOrigin(next);
    setOriginSnapshot(null);
    setSelectedId(null);
    placeScroll(0);
    if (next === "new") setForm(emptyDraft());
    if (next === "active") {
      setListArea("");
      setActiveView("all");
    }
  };

  const showActive = (view: "all" | "expiring" = "all", area = "") => {
    setListArea(area);
    setActiveView(view);
    setScreen("active");
    setOrigin("active");
    setOriginSnapshot(null);
    setSelectedId(null);
    placeScroll(0);
  };

  const returnToOrigin = () => {
    const returning = originSnapshot;
    setSelectedId(null);
    if (!returning?.captured) {
      setScreen("active");
      setOrigin("active");
      setActiveView("all");
      placeScroll(0);
      return;
    }
    setScreen(returning.route);
    setOrigin(returning.route);
    if (returning.permitStatus === "expiring") setActiveView("expiring");
    if (returning.permitStatus === "active") setActiveView("all");
    placeScroll(returning.memory.scroll);
  };

  const listMemory = (key: MemoryKey) => memories[key];

  const patchListMemory = (key: MemoryKey, patch: Partial<ListMemory>) => {
    setMemories((current) => ({ ...current, [key]: applyMemory(current[key], patch) }));
  };

  const openPermit = (id: string, from: ListScreen | "expiring", readonly = false) => {
    const permit = permits.find((item) => item.id === id);
    const locked = readonly || permit?.status === "closed" || permit?.status === "expired";
    capture(from);
    setSelectedId(id);
    setReadonlyDetail(locked);
    setScreen("detail");
  };

  const suspendPermit = (id: string, reason: string) => {
    const time = plantClock().hm;
    setPermits((list) =>
      list.map((permit) => {
        if (permit.id !== id || permit.status === "suspended") return permit;
        return {
          ...permit,
          status: "suspended",
          suspension: {
            time,
            reason,
            by: "Shift Supervisor",
            previous: statusLabel(permit.status),
          },
          history: [...permit.history, { time, label: "SUSPENDED", tone: "alert" }],
        };
      }),
    );
  };

  const extendPermit = (id: string) => {
    const time = plantClock().hm;
    const current = permits.find((permit) => permit.id === id);
    const nextExpires = current?.expires ? shiftTime(current.expires, 120) : "";
    if (!current || !nextExpires) return current?.expires ?? "";
    setPermits((list) =>
      list.map((permit) =>
        permit.id === id
          ? {
              ...permit,
              expires: nextExpires,
              history: [...permit.history, { time, label: `EXTENDED TO ${nextExpires}`, tone: "neutral" }],
            }
          : permit,
      ),
    );
    return nextExpires;
  };

  const closePermit = (id: string) => {
    const time = plantClock().hm;
    setPermits((list) =>
      list.map((permit) => {
        if (permit.id !== id) return permit;
        return {
          ...permit,
          status: "closed",
          closed: permit.closed || "21 Oct 2026",
          issued: permit.issued || "21 Oct 2026",
          year: 2026,
          issuedKey: permit.issuedKey || "20261021",
          history: [...permit.history, { time, label: "CLOSED", tone: "alert" }],
        };
      }),
    );
    setReadonlyDetail(true);
  };

  const reinstatePermit = (id: string) => {
    const time = plantClock().hm;
    setPermits((list) =>
      list.map((permit) => {
        if (permit.id !== id || permit.status !== "suspended") return permit;
        return {
          ...permit,
          status: statusFromLabel(permit.suspension?.previous ?? "ACTIVE"),
          suspension: null,
          history: [...permit.history, { time, label: "REINSTATED", tone: "ok" }],
        };
      }),
    );
  };

  const saveDraft = async () => {
    if (form.preserveWorkingState) {
      throw new LocalStoreFailure("working-state-version-unsupported");
    }
    const correcting = Boolean(
      form.id && form.permitNumber && (form.lifecycleStatus === "DRAFT" || form.lifecycleStatus === "PENDING_REVIEW"),
    );
    const saved = correcting ? await persistPermitCorrection(form) : await persistGeneralWorkDraft(form);
    setDrafts((list) => [saved, ...list.filter((draft) => draft.id !== saved.id)]);
    setForm(saved);
    return saved;
  };

  const loadDraft = (id: string) => {
    const draft = drafts.find((item) => item.id === id);
    if (!draft) return;
    capture("drafts");
    setForm(structuredClone(draft));
    setScreen("new");
  };

  const openStoredPermit = (id: string, from: ListScreen | "expiring") => {
    const draft = drafts.find((item) => item.id === id);
    if (!draft) return;
    const permit = storedPermitRecord(draft);
    setPermits((list) => [permit, ...list.filter((item) => item.id !== permit.id)]);
    capture(from);
    setSelectedId(permit.id);
    setReadonlyDetail(false);
    setScreen("detail");
  };

  const openCorrection = (permit: Permit, step = 0) => {
    const status = permit.plantRecord?.status;
    if (!permit.serverPermitId || (status !== "DRAFT" && status !== "PENDING_REVIEW")) return;
    const local = drafts.find((draft) => draft.id === permit.serverPermitId || (permit.id !== "" && draft.permitNumber === permit.id));
    if (local) {
      setForm({
        ...structuredClone(local),
        step,
        lifecycleStatus: status,
        permitNumber: permit.id || local.permitNumber,
        currentRevision: permit.plantRecord?.revision ?? local.currentRevision ?? 1,
      });
      setScreen("new");
      if (!originSnapshot?.captured) capture("pending");
      return;
    }
    setForm({
      ...emptyDraft(permit.kind),
      id: permit.serverPermitId,
      code: permit.id,
      step,
      area: permit.plantRecord?.areaName || permit.area,
      areaId: permit.areaId ?? "",
      otherAreaDescription: permit.plantRecord?.otherAreaDescription ?? "",
      place: permit.equipment || permit.location,
      workOrder: permit.workOrder,
      description: permit.jobDescription,
      companyType: permit.companyType === "LCY" ? "LCY" : "Contractor",
      company: permit.company,
      requester: permit.requester,
      craft: permit.craft,
      hazards: [...permit.hazards],
      controls: [...permit.precautions],
      fields: permit.ppe.length > 0 ? { ppe: permit.ppe.join(", ") } : {},
      lifecycleStatus: status,
      permitNumber: permit.id,
      currentRevision: permit.plantRecord?.revision ?? 1,
      updated: "",
    });
    setScreen("new");
    if (!originSnapshot?.captured) capture("pending");
  };

  const openPlantPermit = (permit: Permit, from: ListScreen | "expiring") => {
    setPermits((list) => [permit, ...list.filter((item) => item.id !== permit.id)]);
    capture(from);
    setSelectedId(permit.id);
    setReadonlyDetail(false);
    setScreen("detail");
  };

  const replacePlantPermit = (permit: Permit) => {
    setPermits((list) => list.map((item) => (item.serverPermitId && item.serverPermitId === permit.serverPermitId ? permit : item)));
    setSelectedId(permit.id);
  };

  const applyTemplate = (id: string) => {
    const template = templates.find((item) => item.id === id);
    if (!template) return;
    setForm({
      ...emptyDraft(template.kind),
      hazards: [...template.hazards],
      controls: [...template.controls],
      updated: plantClock().hm,
    });
    capture("templates");
    setScreen("new");
  };

  const issuePermit = () => {
    if (form.id) return "";
    const time = plantClock().hm;
    const id = nextPermitId(permits);
    const permit = permitFromDraft(form, id, time);
    setPermits((list) => [permit, ...list]);
    if (form.code) {
      setDrafts((list) => list.filter((draft) => draft.code !== form.code));
    }
    setForm(emptyDraft());
    setOrigin("active");
    setOriginSnapshot(null);
    setSelectedId(id);
    setReadonlyDetail(false);
    setScreen("detail");
    return id;
  };

  const resetForm = () => setForm(emptyDraft());

  return (
    <PermitStore.Provider
      value={{
        permits,
        drafts,
        screen,
        origin,
        originSnapshot,
        selectedId,
        readonlyDetail,
        listArea,
        activeView,
        form,
        updateForm: setForm,
        go,
        showActive,
        returnToOrigin,
        listMemory,
        patchListMemory,
        restoreToken,
        restoreScrollTop,
        openPermit,
        suspendPermit,
        extendPermit,
        closePermit,
        reinstatePermit,
        saveDraft,
        loadDraft,
        openStoredPermit,
        openPlantPermit,
        openCorrection,
        replacePlantPermit,
        applyTemplate,
        issuePermit,
        resetForm,
      }}
    >
      {children}
    </PermitStore.Provider>
  );
}

export function usePermits(): PermitStoreValue {
  const store = useContext(PermitStore);
  if (!store) throw new Error("usePermits must be used within PermitProvider");
  return store;
}
