# Unified Permit Architecture Plan

**Status:** Phase 1–2A + Phase 3 conditional forms/Final Permit Check implemented; OPF equipment catalog connector implemented (see `docs/OPF-EQUIPMENT-INTEGRATION.md`; WO/WR still out of scope)  
**Date:** 2026-12-11  
**Scope:** Transition Permit Control from six separately initiated permit types into one intelligent, dynamically classified Permit-to-Work workflow  
**Phase 1:** See [PHASE-1-UNIFIED-PERMIT-FOUNDATION.md](./PHASE-1-UNIFIED-PERMIT-FOUNDATION.md)  
**Phase 2A:** See [PHASE-2A-UNIFIED-PERMIT-CREATION.md](./PHASE-2A-UNIFIED-PERMIT-CREATION.md)  
**Phase 3:** See [PHASE-3-SMART-CONDITIONAL-FORMS.md](./PHASE-3-SMART-CONDITIONAL-FORMS.md)  
**OPF equipment:** See §23 and `docs/OPF-EQUIPMENT-INTEGRATION.md` — dedicated connector + PostgreSQL catalog + SQLite cache + admin status; do not query OPF from the desktop; WO/WR not in this pass  
**Constraint for remaining phases:** Do not replace New Permit UI, scanning, or AI until their phases; do not delete operational test data without the controlled reset procedure

---

## Executive summary

Permit Control already has the structural pieces needed for a unified permit: offline-first Tauri + SQLite, durable outbox, Plant Link gated sync, PostgreSQL plant record, module composition, module facts, plant authorize-and-issue, post-close administrative review, PDF export, directory/PIN, qualifications, and admin catalogs/Form Designer persistence.

What must change is the **product entry model** and the **authoritative classification model**:

| Today | Target |
| --- | --- |
| User picks one of six `PermitType` values before starting | Every permit starts as **GENERAL WORK PERMIT** |
| One `permits.PermitType` column is the classification | Structured multi-classification rows per revision |
| Title comes from the single enum | Deterministic title from ordered classification codes |
| Specialty content is mostly “switch type” | Activities/hazards activate specialty **modules** without restart |
| Form Designer / `permit_rules` are stored but not runtime-evaluated | Deterministic classification + conditional form engines |
| Lifecycle PIN on every sensitive action | Accountable sign-off without routine six-digit PIN (policy-gated) |
| No “COMBINED WORK PERMIT” title | Never use that generic title |

**Preserve first.** Prefer extending `permit_modules`, `permit_module_facts`, `PlantWorkflow.Issue`, `working_state` versioning, outbox operations, `attachments` metadata, and admin catalogs over replacing them.

**Equipment:** Permit Control will reuse the established LOTO Operations Platform (OPF) equipment integration pattern: desktop → Permit Control API only; API (or a dedicated connector) → read-only plant SQL Server `WMS_DATA`; offline SQLite equipment catalog cache; searchable tag selection plus manual entry; historical equipment snapshots on the permit. See §23. **Do not query the OPF database from the Tauri client.**

**Blocking discovery:** Original LCY Word permit forms are **not** in this repository. The field/source matrix below is mapped from the **implemented contract** (`src/permitTypes.ts`, domain/PDF labels, readiness rules). Stakeholder source reconciliation against paper/Word originals remains an open Phase 1 dependency.

---

## 1. Current architecture summary

### Runtime shape

```
Tauri (React UI)
  └─ Rust local store (SQLite: drafts, events, outbox, reference caches)
  └─ HTTPS only when Plant Link = READY → ASP.NET API
        ├─ PostgreSQL (authoritative plant record)
        └─ filesystem (PDF exports; attachment bytes planned via IFileStorage)
```

Confirmed product rules (also in `.cursor/rules/desktop-architecture.mdc`):

- Local SQLite is the working store; field entry must not depend on API availability.
- Internet / `navigator.onLine` is not Plant Link; sync starts only after health + readiness for `https://permit-control.local`.
- Portrait tablet and desktop leadership are two layouts of one app.

### Major reusable subsystems

| Subsystem | Location / notes | Reuse posture |
| --- | --- | --- |
| Tauri shell + SQLite | `src-tauri/`, migrations `001`–`003` | Keep; extend schema/commands |
| Working state JSON | `local_permits.working_state` v2 | Bump version; add classifications |
| Outbox + SyncCoordinator | `outbox`, `syncCoordinator.ts`, `permitPush.ts` | Keep; extend payloads/events |
| Plant Link | `connectivity.ts`, `plantLink.ts` | Keep unchanged |
| Permit domain enums | `Classification.cs` | Extend; do not delete historical values |
| Module composition | `PermitModuleComposition`, `permit_modules` | Primary reuse for specialty activation |
| Module facts EAV | `permit_module_facts` | Primary specialty field store |
| Sync acceptance | `GeneralWorkAcceptance.cs` | Extend for multi-classification |
| Plant workflow | `PlantWorkflow.cs` (`Issue` → ACTIVE) | Align product lifecycle here |
| Approvals / events | `permit_approvals`, `permit_events` | Keep for accountable sign-off |
| Participants | `permit_participants` | Extend role vocabulary carefully |
| Directory / Windows session | `identity.tsx`, `DirectoryService` | Keep; change PIN policy carefully |
| Qualifications | `user_qualifications`, `SpecialtyRequirements` | Drive from modules, not JobTitle |
| Admin catalogs + Form Designer storage | `permit_field_*`, `permit_rules`, `ppe_definitions` | Reuse; wire runtime evaluator |
| PDF pipeline | `PermitPdfExportService`, `PdfSharpPermitRenderer` | Change title generation only as needed |
| Attachments table | `attachments` + `IFileStorage` | Complete end-to-end in Phase 5 |
| Admin review | `AdminReviewState`, `PendingReview.tsx` | Already post-close |

### Known documentation drift

`docs/ARCHITECTURE.md` and parts of `docs/SYNC.md` still describe sync push as unimplemented. Client push for create/submit/revise and server acceptance exist. Prefer code + this plan for planning; update those docs during Phase 1 foundation work.

---

## 2. Current lifecycle

### Status vocabulary (authoritative)

`DRAFT` → `PENDING_REVIEW` → (`AUTHORIZED` optional classic path) → `ACTIVE` → `SUSPENDED` ⇄ `ACTIVE` → `CLOSED`  
Terminal also: `CANCELLED`, `EXPIRED`, `SUPERSEDED`.

### Two coexisting plant paths

**A. Classic**

`submit` → `authorize` → `accept` → `activate` → `ACTIVE`

**B. Plant workflow (preferred product direction)**

Preparation + equipment owner ready + receiver accept → **Authorize & issue** (`PlantWorkflow.Issue`) → **`ACTIVE`** (`PERMIT_ISSUED`)  
Closeout signs → `CLOSED` + `AdminReviewState = AWAITING_REVIEW` → Safety/Admin `REVIEWED`

Local SQLite statuses are narrower (`DRAFT`, `PENDING_REVIEW`). Device does not yet fully mirror plant `ACTIVE`/`SUSPENDED` via pull.

### Sign-off today

Sensitive lifecycle actions require:

1. Plant Link ready  
2. Bearer session (Windows-mapped or explicitly selected user)  
3. Six-digit PIN (`LifecycleCommands.Confirmed`)

Draft step signatures in New Permit are **name/time only** (not authenticated).

---

## 3. Target lifecycle

```
GENERAL WORK (draft / preparation)
  → activity + hazard selection
  → classification engine (revision-aware)
  → specialty modules + conditional fields
  → required people / controls / PPE / sign-offs
  → Final Permit Check (actionable readiness)
  → required operational sign-offs
  → Permit Authorizer signs last
  → AUTHORIZE & ISSUE
  → ACTIVE / WORK AUTHORIZED
  → (optional) extension revalidation → still ACTIVE when complete
  → (optional) suspend / reauthorize
  → closeout checklist + reverse sign-off order
  → CLOSED / WORK NOT AUTHORIZED
  → AWAITING SAFETY REVIEW
  → REVIEWED / Archived visibility
```

### Explicit product rules

- No separate pre-work supervisory review queue.
- No restart of the permit when another specialty becomes applicable.
- Fresh-Permit-each-day policy remains.
- Administrative review occurs **after** closure and does **not** block issuance.
- Permit closure is **not** equipment return-to-service.

---

## 4. Unified Permit domain model

### Core concept

One permit record. One preparation workflow. Zero or more **classification codes** attached to the current revision. Specialty **modules** hold detailed requirements. Display title is derived, never stored as the sole source of truth.

### Recommended domain objects

| Concept | Meaning | Persistence |
| --- | --- | --- |
| Permit | Identity (`Id`, `PermitNumber`), lifecycle, header | `permits` |
| Classification set | Ordered specialty codes for a revision | **new** `permit_classifications` (+ revision snapshots) |
| Display title | Deterministic string from classification set | Derived (PDF/UI); optional cache column only if indexed carefully |
| Modules | Required/optional specialty packs | existing `permit_modules` |
| Module facts | Named field values | existing `permit_module_facts` |
| Activities | Supervisor-selected work activities | working state + event/revision snapshot |
| Hazards / controls / PPE | Selected + mandatory-vs-available | existing tables + catalog classification |
| Participants | Named responsibilities | existing `permit_participants` |
| Approvals | Accountable decisions | existing `permit_approvals` |
| Events | Append-only history | existing `permit_events` |
| Attachments | Files linked to permit/revision | existing `attachments` + file store |
| Form configuration version | Published form/rules version used | existing `FormConfigurationVersion` |

### `permits.PermitType` during transition

Keep the column for historical compatibility and queries.

**Proposed semantics after unification:**

- New permits: store `GENERAL_WORK` as the **entry/document family** (or retain as “base type”), while **authoritative specialties** live in `permit_classifications`.
- Historical specialty-started permits: keep their original single `PermitType`; backfill one classification row from that value for archive filtering without rewriting meaning.

Do **not** reinterpret historical records as if they were created under the new engine.

---

## 5. Multi-specialty classification model

### 5.1 Relational model (required)

Do **not** store classification only as a display string.

Proposed authoritative table (planning name):

```text
permit_classifications
  Id                  uuid PK
  PermitId            uuid FK → permits (ON DELETE RESTRICT)
  PermitRevision      int   (matches permits.CurrentRevision semantics)
  ClassificationCode  varchar  (e.g. HOT_WORK, CONFINED_SPACE)
  DisplayOrder        int   (deterministic rank, not UI click order)
  Source              varchar  optional (ENGINE | MANUAL_CORRECTION | MIGRATION)
  CreatedAt           timestamptz
```

Unique: `(PermitId, PermitRevision, ClassificationCode)`  
Index: `(ClassificationCode)`, `(PermitId, PermitRevision)`, composite for archive filters.

Optional companion for immutable snapshots (if current-row rewrite is undesirable):

```text
permit_classification_snapshots
  … same codes + ExportId / EventId when freezing for PDF/authorization
```

Minimum acceptable approach: classifications are rewritten only for the **working revision before authorization**; after authorization, changes require correction/reauthorization and a new revision, leaving prior revision rows intact.

### 5.2 Classification codes (initial vocabulary)

Aligned to today’s specialty types, **not** including a fake “COMBINED” code:

| Code | Display fragment |
| --- | --- |
| `GENERAL_WORK` | GENERAL WORK |
| `HOT_WORK` | HOT WORK |
| `CONFINED_SPACE` | CONFINED SPACE |
| `OPENING_BLINDING` | OPENING / BLINDING |
| `EXCAVATION` | EXCAVATION |
| `LIVE_ELECTRICAL` | LIVE ELECTRICAL |

`WORKING_AT_HEIGHT` remains a **module**, not a title classification (selected under Hazards).

Whether `GENERAL_WORK` appears in the multi-row set when specialties exist is a stakeholder decision (see §22). Recommended default for title generation:

- If any specialty code is present → title uses **specialty codes only** (ordered).
- If none → `GENERAL WORK PERMIT`.

### 5.3 Deterministic title generation

```text
title = join(ordered specialty display fragments with " / ") + " PERMIT"
```

Examples:

| Classifications | Title |
| --- | --- |
| (none / GENERAL only) | GENERAL WORK PERMIT |
| HOT_WORK | HOT WORK PERMIT |
| CONFINED_SPACE | CONFINED SPACE PERMIT |
| HOT_WORK + CONFINED_SPACE | HOT WORK / CONFINED SPACE PERMIT |
| EXCAVATION + HOT_WORK | EXCAVATION / HOT WORK PERMIT |

**Never** emit `COMBINED WORK PERMIT` as the primary document title.

### 5.4 Classification ordering

`DisplayOrder` must come from a **fixed catalog rank**, not checkbox selection order.

Proposed default rank (adjust only by Safety/Admin decision):

1. `EXCAVATION`  
2. `HOT_WORK`  
3. `CONFINED_SPACE`  
4. `OPENING_BLINDING`  
5. `LIVE_ELECTRICAL`  
6. `GENERAL_WORK` (base-only)

Engine writes `DisplayOrder` from this catalog whenever classifications change.

### 5.5 Archive filtering

Archive filters must query `permit_classifications.ClassificationCode` (current or as-of revision policy), **not** substring match on title.

A permit with `HOT_WORK` + `CONFINED_SPACE` must appear under Hot Work **and** Confined Space filters. Multi-select filters should use AND/OR as a UX decision (recommend OR for “show me anything involving these”).

### 5.6 Revision snapshots and PDF

- Working revision classifications update freely before authorization.
- Authorization / issue and PDF generation freeze the classification set for that revision.
- Generated PDF banner uses the dynamic title (§5.3), plus `PermitNumber` (e.g. `PTW-2026-00142`).
- `permit_exports` continues to record revision, hash, and status; extend metadata to include classification codes or rely on revision-linked classification rows.
- Fix existing PDF download-name quirk that hard-codes “General-Work” regardless of type (`PermitExportKeys.DownloadName`).

### 5.7 Offline classification persistence

Extend `working_state` (new version, e.g. v3):

```json
{
  "version": 3,
  "classifications": [
    { "code": "HOT_WORK", "displayOrder": 2 },
    { "code": "CONFINED_SPACE", "displayOrder": 3 }
  ],
  "activities": ["Hot Work", "Confined Space"],
  "moduleState": { "...": "..." }
}
```

Preserve unknown/corrupt working-state blobs as today (`preserved: true`). Do not silently drop prior field values when a specialty is deselected (see §6).

### 5.8 Classification synchronization

Push body must include structured classifications. Server acceptance writes `permit_classifications` for the revision and attaches modules via composition/rules. Events may include a classification summary in payload for audit, but **rows** remain authoritative.

### 5.9 Historical compatibility

| Record class | Handling |
| --- | --- |
| Pre-unification specialty permit | Keep `PermitType`; migrate one classification row from enum; title generation uses that row |
| Pre-unification GENERAL_WORK | One `GENERAL_WORK` classification or empty specialty set → GENERAL WORK PERMIT |
| Immutable PDF exports | Unchanged files; new generations use new title rules for new exports only |
| Events / approvals | Untouched |

---

## 6. Conditional rule architecture

### What exists

- Admin Form Designer UI and persistence: field definitions, choices, publications, `permit_rules`
- Rule actions already named: `REQUIRE_MODULE`, `SHOW_FIELD`, `REQUIRE_FIELD`, `REQUIRE_QUALIFICATION`, `REQUIRE_CONTROL`, `REQUIRE_PPE`
- Field types include `YES_NO`, `SINGLE_SELECT`, `MULTI_SELECT`, text/number/date variants
- `IPermitModuleAdvisor` is recommendation-only today
- New Permit UI is largely hardcoded in `permitTypes.ts` / `workflow.ts`

### Target engines (two cooperating deterministic engines)

**A. Classification engine** (domain, not React)

Inputs: activities, hazards, equipment/material conditions, specialty answers, configuration version  
Outputs: classification codes, required modules, required fields, people, controls, PPE, sign-offs  
Properties: deterministic, revision-aware, auditable, offline-capable (same rules cached on device)

**B. Conditional form engine**

Supports: Yes/No, checkbox groups, multi-select, conditional sections, conditional required fields, auto-populated facts, suggested values, rule-driven requirements.

Hard rules:

1. A hidden / non-applicable field must **not** block readiness.
2. Changing a selection must **not** silently erase previously entered data (retain in working state; omit from readiness/PDF when not applicable).
3. Only approved published configuration/rules may mark mandatory safety PPE/controls.
4. Placeholder catalog values must be flagged so they cannot silently satisfy production safety readiness.

### Runtime binding

- On publish, bump `form_publications.published_version`.
- Permit stores `FormConfigurationVersion` at create/submit.
- Device caches published form + rules in `reference_catalog` (or dedicated tables) for offline evaluation.
- React renders from published definitions; domain re-validates on issue.

---

## 7. Field / source requirement matrix

### Source gap

No `.doc` / `.docx` / source PDF permit forms are present under the repository. Matrix rows below use **implemented application fields** as the current contract. Phase 1 must reconcile each row against the six original Word permits when provided.

### Activity selection analysis (initial selectable list)

| Selection | Classification? | Activates module(s)? | Overlap / redundancy | Extra questions? | May coexist? |
| --- | --- | --- | --- | --- | --- |
| Entry | Usually maps to `CONFINED_SPACE` | `CONFINED_SPACE`, often `ATMOSPHERIC_MONITORING`, `RESCUE`, `LOTO_ISOLATION` | Overlaps **Confined Space** label | Yes | With Hot Work, etc. |
| Hot Work | `HOT_WORK` | `HOT_WORK`, `FIRE_WATCH`, `ATMOSPHERIC_MONITORING` | — | Yes | Yes |
| Control of Hazardous Energy | Typically **not** a title classification | `LOTO_ISOLATION` (+ isolations) | Overlaps energy aspects of Opening & Blinding / CS | Yes | Almost always with others |
| Line Break | Often folds into `OPENING_BLINDING` | `OPENING_BLINDING`, often `LOTO_ISOLATION` | Redundant with Opening & Blinding if both offered without distinction | Yes | Yes |
| Confined Space | `CONFINED_SPACE` | same as Entry | Redundant with Entry unless Entry means something else (stakeholder) | Yes | Yes |
| Excavation | `EXCAVATION` | `EXCAVATION` | — | Yes | Yes |
| Live Electrical Work | `LIVE_ELECTRICAL` | `LIVE_ELECTRICAL` | — | Yes | Yes |
| Opening & Blinding | `OPENING_BLINDING` | `OPENING_BLINDING`, `LOTO_ISOLATION` | Overlaps Line Break | Yes | Yes |
| Working at Heights (Hazards) | **No** | `WORKING_AT_HEIGHT` | Must not re-ask under Permit Details | Platform / fall protection / PPE / controls | Yes |

**Do not invent final safety rules.** Stakeholder must decide whether Entry and Confined Space are aliases, and whether Line Break is distinct from Opening & Blinding.

### Working at Heights

- Selected under **Hazards** only.
- Activates Working at Heights details (platform, fall protection, additional PPE, required controls).
- Temporary platform options A–D / Other are **development placeholders**, not approved LCY requirements.
- Placeholders must be marked `IsPlaceholder = true` (or equivalent) and fail production readiness gates.

### Shared / specialty field inventory (current → proposed)

Legend: **Req** = currently blocking in client prep or plant issue/readiness where noted.

#### Shared header / workflow

| Source (inferred) | Source question | App field | Module | Req today | Proposed input | Conditional trigger | Classification impact | Readiness | Sign-off | Source ref |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Common | Area | `area` / `AreaId` | CORE | Yes | single-select | — | none | blocker | — | code |
| Common | Other area | `otherAreaDescription` | CORE | Cond. | text | Area=Other | none | blocker | — | code |
| Common | Equipment/location | `equipmentTag` / place | CORE | Yes | text/select | — | none | blocker | — | code |
| Common | Job description | `description` | CORE | Yes | multiline | — | AI assist later | blocker | — | code |
| Common | Work order | `workOrder` | CORE | Yes | text | — | none | blocker | — | code |
| Common | Company | `company` / `companyType` | CORE | Client | select | — | none | prep | — | code |
| Common | Hazards | `hazards[]` | HAZARD_ASSESSMENT | ≥1 | multi checkbox | — | may suggest specialties | blocker | — | `workflow.ts` |
| Common | Controls | `controls[]` | HAZARD_ASSESSMENT | ≥1 | multi checkbox | — | modules | blocker | — | `workflow.ts` |
| Common | PPE free text | `ppe` | PPE | Yes | split Plant Standard vs Additional | specialty | none | blocker | — | code |

#### General Work detail

| Source | Question | Field | Module | Req | Proposed | Trigger | Class. | Ready | Sign-off | Ref |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| GW | Task type | `taskType` | CORE | No | select/catalog | — | weak | optional | — | `permitTypes.ts` |
| GW | Equipment/system | `equipmentSystem` | CORE | No | text | — | — | — | — | |
| GW | Service/process | `serviceProcess` | CORE | No | text | — | — | — | — | |
| GW | Material in service | `materialInService` | CORE | No | catalog when approved | — | may trigger | — | — | no materials catalog yet |
| GW | Coordination | `coordination` | CORE | No | multiline | — | — | — | — | |
| GW | Height controls | `heightControls` | WORKING_AT_HEIGHT | No | replace with structured WaH section | hazard=fall / WaH | module only | when WaH | — | avoid duplicate Q |
| GW exclusions | Process opening / containment / entry / isolation / hot work | `exclude*` | payload | No | replace with **activity multi-select** | — | drives class. | — | — | advisor today |

#### Hot Work

| Source | Question | Field | Module | Notes |
| --- | --- | --- | --- | --- |
| HW | Previous service | `previousService` | CORE/HW | text → materials catalog later |
| HW | LOTO / lock box | `loto`, `lockBox` | LOTO_ISOLATION | coexist with CoHE activity |
| HW | Atmosphere initial/retest | `initialTest`, `retests` | ATMOSPHERIC_MONITORING | readiness statements today |
| HW | Equipment/area/combustible/ignition/extinguishing | `hotWorkEquipment`… | HOT_WORK | specialty section |
| HW | Fire watch / post watch | `fireWatch`, `postFireWatch` | FIRE_WATCH | qual FIRE_WATCH |
| HW | PPE | `ppe` | PPE | split catalogs |

#### Confined Space / Entry

| Source | Question | Field | Module | Notes |
| --- | --- | --- | --- | --- |
| CS | Vessel/space ID | `vesselId` | CONFINED_SPACE | |
| CS | Isolation / blinds / mechanical | `energyIsolation`, `blinds`, `mechanical` | LOTO + CS | |
| CS | Atmospheric / continuous | `atmospheric`, `continuous` | ATMOSPHERIC_MONITORING | readiness |
| CS | Entrant / attendant / rescue | `entrant`, `attendant`, `rescue` | CS + RESCUE | quals ATTENDANT, AUTHORIZED_ENTRANT, GAS_TESTER |
| CS | Hot work inside | `hotWorkInside` | HOT_WORK | multi-class |

#### Opening & Blinding / Line Break

| Source | Question | Field | Module | Notes |
| --- | --- | --- | --- | --- |
| O&B | Previous service / LOTO / zero energy | `previousService`, `loto`, `lockBox`, `zeroEnergy` | LOTO + O&B | Line Break may share |
| O&B | Flushing / depressured / blinded / cleaned / N2 / sump | various | CORE/O&B | good Yes/No or checkbox candidates |
| O&B | Barricades / ignition | `barricades`, `ignitionControls` | CORE | may duplicate controls list |

#### Excavation

| Source | Question | Field | Module | Notes |
| --- | --- | --- | --- | --- |
| EX | Location/depth/soil/protective system | `digLocation`, `depth`, `soil`, `protectiveSystem` | EXCAVATION | |
| EX | Competent person | `competentPerson` | EXCAVATION | qual COMPETENT_PERSON |
| EX | Utility locate/ticket/drawings/hazards | locate fields | CORE/EX | |
| EX | Access/spoil/setback/traffic/water/atm | various | CORE + optional ATM | |

#### Live Electrical

| Source | Question | Field | Module | Notes |
| --- | --- | --- | --- | --- |
| LE | Panel/voltage/justification/boundaries/PPE category | many `permitTypes` keys | LIVE_ELECTRICAL | |
| LE | Qualified worker / observer | `qualifiedWorker`, `observer` | LE | QUALIFIED_ELECTRICAL_WORKER, SAFETY_WATCH |
| LE | Electrical PPE | `electricalPpe` | PPE | merge carefully with Additional PPE |

### Matrix conclusions (implementation guidance)

**Missing vs paper source:** unknown until Word forms are supplied.  
**Duplicates:** Entry vs Confined Space; Line Break vs Opening & Blinding; WaH asked in details and hazards; PPE free-text vs catalogs; barricades as control and field.  
**Yes/No candidates:** depressured, blinded, cleaned, nitrogen, sump, maintenance complete, equipment ready to return, etc.  
**Checkbox candidates:** activities, hazards, controls, PPE lists, closeout items.  
**Auto-population candidates:** Permit Authorizer from acting user; area name snapshot; Plant Standard PPE baseline; calculated extension expiration; dynamic title.  
**Conditional disclosure:** specialty modules, WaH details, atmosphere sections, LOTO details.

**Do not remove safety requirements without source justification.**

---

## 8. Personnel / sign-off model

### Business concepts → reuse

| Business concept | Existing model | Notes |
| --- | --- | --- |
| Permit Authorizer | `AppRole.PERMIT_AUTHORIZER` + issue/close decisions | Auto-populate from authenticated acting user for ownership; still must sign last |
| Shift Supervisor | `AppRole.SHIFT_SUPERVISOR` | Distinct role; do not equate to Authorizer without policy |
| Supervisor on Duty | **No first-class role today** | Add participant role and/or app role after stakeholder definition |
| Equipment Owner | `EQUIPMENT_OWNER` participant + `EQUIPMENT_READY` | Keep |
| Permit Receiver / Craft | `CRAFT_RECEIVER` + `ACCEPTED` | Keep |
| Attendant | Qualification `ATTENDANT` + CS fields | Keep separate from sign-off roles |
| Specialty personnel | Qualifications + module roles (Fire Watch, Competent Person, QEW, etc.) | Driven by classification/modules |

**Hard rules already aligned with product intent:**

- Do not infer qualifications from `JobTitle`.
- Do not treat distinct sign-off responsibilities as interchangeable.
- Authorizer signs last for issue and for closeout (`PlantWorkflow` closeout order: owner → receiver → authorizer).

### Target issue sequence

1. Preparation complete (Final Permit Check clear)  
2. Required operational parties sign (equipment owner, receiver, specialty as required)  
3. Permit Authorizer signs last  
4. **Authorize & Issue** → `ACTIVE` / `WORK AUTHORIZED`

No PIN under the new model once policy accepts the replacement assurance design (§9).

---

## 9. PIN-removal security considerations

### Current assurance

| Layer | Mechanism |
| --- | --- |
| OS | Windows signed-in account |
| Directory | Mapped `UserId` / `permit_user_code` |
| Session | Opaque bearer (`user_sessions`) |
| Step-up | Six-digit PIN (Argon2id) for lifecycle |
| Audit | Approval + event snapshots (user code, display name, job title, acting role, Windows username) |

Shared-device flow already supports unmapped Windows accounts selecting a user and confirming with that user’s PIN.

### Proposed accountable sign-off (no routine PIN)

Each sign-off records:

1. Windows identity snapshot (domain/username)  
2. Permit Control `UserId` / `permit_user_code`  
3. Acting session id  
4. Explicit UI confirmation (typed acknowledgment / confirm dialog — not silent)  
5. Permit id + revision  
6. Timestamp  
7. Decision code  
8. Append-only `permit_approvals` + `permit_events` history  

**Must prevent:** user A signing as user B on a shared tablet.

Recommended controls:

- Sign-off only as the **current session user**.
- Switching users requires re-establishing session (Windows remap or explicit user switch with assurance).
- Optional: brief re-auth for user switch (Windows Hello / credentials) even if routine PIN is removed.
- Optional: retain PIN or equivalent step-up for high-risk actions until policy says otherwise (suspend under emergency, admin credential reset, etc.).

### Policy / security decisions required before removing PIN

1. Is Windows account presence on a shared Getac sufficient assurance for issuance?  
2. Is explicit on-screen confirmation legally/operationally adequate for electronic signature?  
3. Which actions still require step-up (if any)?  
4. How is identity switch audited and rate-limited?  
5. Does Safety/Legal accept removal for closeout and extension revalidation as well as issue?  
6. Entra ID timeline vs Windows-local mapping?

**Do not delete credential enforcement without an approved replacement.** Keep PIN schema and APIs until cutover is authorized; feature-flag the new sign-off path.

---

## 10. PPE / catalog strategy

### Already present

- `ppe_definitions` with `PpeClassification`: `PLANT_STANDARD` | `ADDITIONAL`
- Admin catalog CRUD; SQLite `reference_catalog` cache
- Draft/PPE today is largely free text

### Target

| Layer | Behavior |
| --- | --- |
| Plant Standard PPE | Configurable baseline; awaiting Safety approval; placeholders flagged |
| Additional / Specialty PPE | Selectable catalog (initial candidates listed by product) |
| Available vs mandatory | Available = catalog enabled items; Mandatory = rule/engine output only |
| Persistence | `permit_ppe` rows + provenance (STANDARD / ADDITIONAL / MANDATORY) |

Initial **additional** candidates (catalog seeds as placeholders until approved):

Respiratory Protection, Goggles, Face Shield, Chemical Suit, Chemical Gloves, Chemical Boots, Welding Hood, Welding Gloves, Fall Protection, Arc-Rated PPE.

### Other pending catalogs

Materials, Hazards, Controls, Plant Standard PPE, Working at Heights Platforms, additional training/safety requirements — all configurable; start empty or placeholder-tagged; never silently satisfy production readiness.

---

## 11. Extension workflow

### Existing pieces

- `permit_extensions` table (`PreviousExpiresAt`, `NewExpiresAt`, …)
- `PERMIT_EXTENDED` event type
- Sample UI extend only; plant API path not fully wired in React

### Target

1. Supervisor selects duration.  
2. System calculates proposed expiration (server/domain clock rules).  
3. Required participants re-sign (revision-aware).  
4. Extension becomes effective only when revalidations + sign-offs complete.  
5. No routine PIN under approved new sign-off model.  
6. Preserve fresh-permit-each-day policy (extensions do not replace daily permit practice).

---

## 12. Closeout workflow

### Existing closeout checklist (`PlantWorkflow.CloseoutItems`)

Work completed; work area restored; tools removed; temporary protection (N/A allowed); equipment/process returned to safe condition; isolation disposition (N/A); permit-specific (N/A).

### Target question set (product)

- Maintenance Complete?  
- Equipment Ready to Return to Service?  
- Operations and Post-Maintenance Activities Complete?

**Critical:** A permit may close even when equipment is **not** ready to return to service. Capture that answer without blocking closure; do not equate `CLOSED` with equipment availability.

Sign order: required participants in reverse closeout order; **Permit Authorizer last** → `CLOSED` / `WORK NOT AUTHORIZED` → `AWAITING_REVIEW`.

---

## 13. Administrative review

Already aligned:

- Close sets `AdminReviewState = AWAITING_REVIEW`
- `CLOSED_PERMIT_REVIEWER` / Safety capability
- `PendingReview` UI for awaiting review
- Review does not block issuance

Admin visibility targets: Active, Expiring, Suspended, Closed, Awaiting Review, Reviewed/Archived — with **classification filters** on archive (§5.5).

---

## 14. Offline attachment architecture

### Existing

- PostgreSQL `attachments` metadata (name, storage key, MIME, size, SHA-256, supersede, optional revision)
- Events `ATTACHMENT_ADDED` / `ATTACHMENT_SUPERSEDED`
- `IFileStorage` / `LocalFileStorage` + `PERMIT_FILE_ROOT`
- UI/sync of bytes **not** implemented; do not put binaries in `PermitEvent` JSON

### Target design

| Concern | Approach |
| --- | --- |
| Local capture | Tauri camera/file APIs → device file store |
| Local persistence | SQLite attachment rows + files under app data |
| Offline access | Open from local path while pending sync |
| Durable sync | Outbox operations `attachment_upload` with checksum |
| Server storage | `IFileStorage` keys; metadata in `attachments` |
| Integrity | SHA-256 local and server verify |
| Association | `PermitId` + `PermitRevision` (+ optional module/kind: JSA, ECP, PHOTO, SCAN, OTHER) |
| Audit | Events with metadata only (no bytes in payload) |

Types: JSA, ECP, photographs, scanned documents, other.

---

## 15. Document scanning approach

Investigate (Phase 5 spikes; not implement in this audit):

- Device camera capture on Getac  
- Multi-page PDF assembly  
- Cropping / perspective correction (native or library)  
- Local preview before attach  
- Compression limits and max size policy  

Prefer storing page images or a single PDF blob in file storage, referenced by attachment metadata.

---

## 16. AI integration architecture (future — Phase 6)

Allowed assistance (with corporate approval):

- Analyze work scope text  
- Suggest hazards / specialties  
- Flag potentially missing requirements  
- Assist document extraction for attachments  

Hard constraints:

- AI must **not** authorize work.  
- Mandatory requirements remain approved deterministic rules.  
- App must function fully offline without AI.  
- No external AI connectivity in Phases 1–5.  

Suggested seam: `IPermitAssistanceAdvisor` parallel to `IPermitModuleAdvisor`, suggestions only, auditable, dismissible.

---

## 17. Offline / sync impacts

| Area | Change |
| --- | --- |
| Working-state version | v3+ with classifications, activities, retained inactive field bags, WaH structure |
| Local serialization | Persist classification rows in JSON; optional SQLite child table if query needed offline |
| Outbox event types | Keep create/submit/revise; add lifecycle/extension/closeout/attachment ops as plant path moves offline-capable |
| Server sync | Accept multi-classification; validate engine outputs; idempotent |
| Reference-data caching | Published forms, rules, catalogs (hazards/controls/PPE/materials/platforms) with version stamps |
| Plant Link | Unchanged gating |
| Cross-device visibility | Still requires push + future pull; classify pull as dependency for ACTIVE lists offline |

Local Save Draft / close-reopen / outbox durability must remain.

---

## 18. Historical compatibility

Preserve for all existing records:

- Permit UUID  
- Permit Number  
- Revisions  
- Events  
- Approvals  
- Exports (bytes + hashes)  
- Historical single-type classifications  
- Historical sign-offs  

Compatibility strategies:

1. Backfill `permit_classifications` from `PermitType` for reporting.  
2. Readers accept both classic and plant lifecycle histories.  
3. PDF historical files remain as generated; new titles apply to new exports.  
4. Unknown working-state versions remain read-only preserved blobs.

---

## 19. Database migration strategy

**This audit does not create migrations.** Planning only.

### Prefer reuse

`permit_modules`, `permit_module_facts`, `permit_approvals`, `permit_participants`, `permit_ppe`, `permit_hazards`, `permit_controls`, `attachments`, `permit_extensions`, `permit_closeout_items`, admin catalogs, `FormConfigurationVersion`.

### Likely PostgreSQL additions (future)

| Change | Purpose |
| --- | --- |
| `permit_classifications` | Multi-classification authoritative rows |
| Optional snapshot/export link | Immutable PDF/classification freeze |
| Catalog placeholder flags | `IsPlaceholder`, `ApprovedAt`, `ApprovedBy` |
| PPE provenance on `permit_ppe` | STANDARD / ADDITIONAL / MANDATORY |
| Attachment kind / local sync columns | JSA/ECP/etc. |
| Closeout item codes expansion | New product questions without deleting old codes |
| Sign-off assurance metadata | Session id / confirmation method on approvals |
| Classification catalog + DisplayOrder seed | Deterministic ranking |
| OPF-synced equipment catalog (+ sync run audit) | Plant equipment browse/search (§23) |
| Permit equipment snapshot columns/fields | Historical tag/description/funct location (§23.8) |

### SQLite additions (future)

- `working_state` v3  
- Optional `local_attachments` + file paths  
- Broader reference catalog kinds (especially `equipment` OPF cache)  
- Possibly local classification mirror for archive offline  

### API changes (future)

- Create/revise body includes `classifications[]`, `activities[]`  
- Issue/readiness uses module+classification engine  
- Extension endpoints with pending revalidation state  
- Attachment upload  
- Sign-off endpoints with confirmation method (PIN optional/feature-flagged)  
- Archive query by classification codes  
- Equipment catalog search/status/refresh + live `GET .../opf/equipment/{tag}` (§23) — desktop never talks to OPF SQL directly

### Deployment considerations

- Expand-contract migrations: add tables/columns → dual-write → backfill → switch readers → later deprecate single-type assumptions in UI  
- Feature flags for unified New Permit and PIN-less sign-off  
- Do not require browser/Swagger for operators  

### Rollback

- Keep classic type picker behind flag  
- Keep PIN path callable  
- Classifications table can remain unused if UI rolled back  
- Never delete historical events/approvals/exports  

---

## 20. Phased development plan

### PHASE 1 — Domain and requirements foundation

**Scope**

- Obtain and inventory six original Word permits; complete source matrix  
- Stakeholder decisions (§22)  
- Document classification catalog + ordering  
- Catalog placeholder conventions  
- Align docs (`ARCHITECTURE`, `SYNC`, `DATA-MODEL`, `PERMIT-MODULES`) with code  
- Define `working_state` v3 schema contract (no production cutover yet)  
- Security decision package for PIN removal  

**Reuse:** existing docs, `permitTypes.ts` inventory, admin catalog tables, directory roles  

**Affected:** `docs/*`, possibly admin seed scripts (placeholders only), decision records  

**Schema / API / SQLite:** design only (no apply)  

**UI:** none required beyond optional admin “placeholder” labeling spikes  

**Tests:** documentation review checklist; matrix completeness  

**Dependencies:** Safety/Admin catalog ownership; Word sources  

**Migration:** none applied  

**Deployment:** N/A  

**Acceptance**

- [ ] Word-source matrix complete or gaps explicitly owned  
- [ ] Classification codes + DisplayOrder approved  
- [ ] Activity overlap decisions recorded (Entry vs CS; Line Break vs O&B)  
- [ ] PIN-removal policy decision recorded  
- [ ] Placeholder catalog rules written  

**Rollback:** documentation-only  

---

### PHASE 2 — Unified Permit and classification engine

**Scope**

- Remove/hide type picker; start all new permits as General Work  
- Activity multi-select → classification engine  
- Persist multi-classification (server + working state)  
- Deterministic title API/helper shared by UI + PDF  
- Module activation from classifications (reuse `PermitModuleComposition` + rules)  
- Archive filtering by classification codes  
- Historical backfill plan executed in non-destructive expand  
- **OPF equipment integration (first delivery):** server-side OPF reader + plant equipment catalog API; SQLite offline equipment cache refresh when Plant Link ready; searchable Equipment/Tag picker; manual entry fallback; populate permit header/facts from catalog/live OPF; persist equipment snapshots on the permit (§23)  

**Reuse:** `GeneralWorkAcceptance`, modules/facts, SyncCoordinator/outbox, New Permit shell steps, existing `equipment_tag` / `reference_catalog` patterns, LOTO OPF resolver contract shapes  

**Affected (indicative):**  
`NewPermit.tsx`, `permitTypes.ts`, `generalWorkDraft.ts`, `permitPush.ts`, `store.rs`, `GeneralWorkAcceptance.cs`, classification domain, `PermitDocuments.cs`, list/archive filters, EF entities, **new OPF integration + equipment catalog services/controllers**, SyncCoordinator catalog refresh  

**Schema:** `permit_classifications` (+ indexes); backfill from `PermitType`; plant equipment catalog + permit equipment snapshot columns/tables as in §23  

**API:** create/revise/list filters accept classifications; equipment search/status/refresh/lookup; never expose OPF credentials to the client  

**SQLite:** working_state v3; `permit_type` = **primary classification**; offline `reference_catalog` / dedicated equipment cache  

**UI:** no TypeChooser; dynamic title; modules appear in place; searchable equipment picker + manual tag entry  

**Tests:** engine determinism; ordering; coexistence; historical backfill; title cases; archive filter; **equipment cache usable when OPF/API equipment path is down; manual entry still creates drafts offline; snapshots survive reopen**  

**Dependencies:** Phase 1 decisions; **OPF open questions in §23.11 resolved enough to connect** (credentials, host, refresh ownership, shared connector vs embed); Plant Link ready path for catalog sync  

**Migration:** expand-contract; dual-read title; equipment catalog tables  

**Deployment:** feature flag `unified-permit`; feature flag or config for `opf-equipment` (allow disable without blocking drafts)  

**Acceptance**

- [x] New permit starts as GENERAL WORK PERMIT without type picker  
- [x] Multi-specialty classifications stored as rows with DisplayOrder  
- [x] Titles match §5.3 examples; never “COMBINED WORK PERMIT”  
- [x] Changing specialty does not require restart; prior answers retained  
- [x] Archive filter by Hot Work returns multi-class permits including Hot Work  
- [x] Historical permits still readable with original meaning  
- [x] Desktop never opens OPF SQL Server; all equipment master reads go through Permit Control API  
- [x] Searchable Equipment/Tag selection works from the offline SQLite cache after at least one successful catalog sync  
- [x] Manual equipment entry remains available and does not require OPF or Plant Link  
- [ ] Selecting catalog/OPF equipment populates applicable permit fields (tag, description, optional area hint)  
- [ ] Issued/historical permits retain equipment tag + description snapshot (not live-only re-resolve)  
- [x] OPF unavailable / never-synced cache does not block Save Draft or offline permit creation  

**Rollback:** flag off → restore type picker; classification/equipment tables unused; manual tag entry remains as today  

---

### PHASE 3 — Conditional forms and catalog simplification

**Scope**

- Wire Form Designer publications into New Permit runtime  
- Implement conditional form engine (show/require; non-applicable ignored)  
- WaH under Hazards only; structured placeholder platforms  
- Plant Standard vs Additional PPE model  
- Materials/hazards/controls catalogs with placeholder flags  
- Final Permit Check UI (single readiness experience, deep-link to blockers)  

**Reuse:** `permit_field_definitions`, `permit_rules`, `ppe_definitions`, readiness helpers (`readinessIssues`, `MissingForIssue`)  

**Affected:** Administration publish flow, New Permit rendering, domain readiness, catalog sync cache  

**Schema:** placeholder/approval columns; optional PPE provenance  

**API:** publish payload to devices; readiness DTO includes actionable paths  

**SQLite:** cache published form/rules/catalogs  

**UI:** conditional sections; Final Permit Check  

**Tests:** hidden fields do not block; deselection retains data; placeholders fail production readiness  

**Dependencies:** Phase 2 classifications; Safety catalog inputs (may still be placeholder)  

**Acceptance**

- [ ] Published rules drive show/require without React one-offs for new fields  
- [ ] WaH not duplicated under details  
- [ ] Final Permit Check lists all gaps; each opens the right editor  
- [ ] Placeholder values cannot satisfy production readiness gate  

**Rollback:** fall back to hardcoded field sets behind flag  

---

### PHASE 4 — Sign-offs, authorization, extension, closeout

**Scope**

- Auto-populate Permit Authorizer from acting user  
- Distinct personnel slots (Authorizer, Shift Supervisor, Supervisor on Duty, Equipment Owner, Receiver, specialty)  
- Accountable sign-off without routine PIN (per Phase 1 policy)  
- Authorize & Issue → ACTIVE only  
- Extension duration + revalidation sign-offs  
- Closeout questions including equipment-not-ready path  
- Deprecate/hide classic AUTHORIZED→activate for unified permits (keep for history)  

**Reuse:** `PlantWorkflow`, `permit_approvals`, qualifications, `permit_extensions`, closeout items  

**Affected:** `lifecyclePrompt.ts`, `AuthorizationPanel`, Directory lifecycle APIs, PDF signatory sections  

**Schema:** assurance metadata; closeout codes; extension pending state if needed  

**API:** sign-off confirmation method; extend; closeout updates  

**SQLite:** optional local pending sign-off drafts if offline issue is in scope (may remain online-only for issue)  

**UI:** sign-off confirmations; extension wizard; closeout checklist  

**Tests:** authorizer last; cannot sign as another user; extension ineffective until complete; close with equipment not ready  

**Dependencies:** Phase 1 security decision; Phase 2–3 readiness  

**Acceptance**

- [ ] Issue path matches target lifecycle  
- [ ] No routine PIN when policy enabled; shared-device switch remains safe  
- [ ] Extension and closeout behave as specified  
- [ ] Admin review still post-close only  

**Rollback:** re-enable PIN confirmation flag; classic endpoints remain  

---

### PHASE 5 — Offline attachments and scanning

**Scope**

- Local capture/persistence/sync for JSA, ECP, photos, scans  
- Server storage + integrity  
- Scanning UX spike → production path  
- PDF/export association; no bytes in event JSON  

**Reuse:** `attachments`, `IFileStorage`, outbox pattern, `open_permit_pdf` patterns  

**Affected:** Tauri commands, sync coordinator, API upload, Permit Detail  

**Schema:** attachment kind; device sync state; revision link enforcement  

**Tests:** offline attach → sync → hash match; supersede  

**Acceptance**

- [ ] Attachments available offline after local save  
- [ ] Server metadata + bytes durable; events metadata-only  
- [ ] Multi-page scan produces one attachment artifact  

**Rollback:** disable attachment UI; table unused rows harmless  

---

### PHASE 6 — AI-assisted classification

**Scope**

- Assistance advisor seam; corporate-approved connectivity  
- Suggestions for specialties/hazards/missing requirements/extraction  
- Offline remains fully usable without AI  

**Reuse:** classification engine as authority; advisor pattern  

**Acceptance**

- [ ] Suggestions never authorize or satisfy mandatory gates alone  
- [ ] Disabled/unreachable AI does not block permit work  

---

## 21. Phase acceptance criteria (rollup)

| Phase | Must prove |
| --- | --- |
| 1 | Requirements + policy decisions ready; no unsafe invented rules |
| 2 | Unified entry + multi-classification + titles + archive filters + history safe + **OPF equipment catalog offline selection without blocking drafts** |
| 3 | Conditional forms + catalogs + Final Permit Check |
| 4 | Sign-off/issue/extension/closeout without interchangeable roles |
| 5 | Offline attachments with integrity |
| 6 | AI assist only; deterministic safety authority preserved |

---

## 22. Outstanding stakeholder decisions

1. **Word/source reconciliation:** deliver six original permits into the project for formal matrix sign-off.  
2. **Entry vs Confined Space:** alias or distinct?  
3. **Line Break vs Opening & Blinding:** alias or distinct?  
4. **Control of Hazardous Energy:** module-only vs also a classification code?  
5. **Title when specialties present:** omit `GENERAL_WORK` from title (recommended) or always include?  
6. **DisplayOrder ranking** of specialty codes.  
7. **Supervisor on Duty** definition vs Shift Supervisor vs Permit Authorizer.  
8. **PIN removal** assurance acceptance (Legal/Safety/IT).  
9. **Plant Standard PPE** and WaH platform lists approval.  
10. **Materials / hazards / controls** authoritative lists.  
11. **Closeout** final question wording and N/A rules for equipment return-to-service.  
12. **Extension** allowed durations and interaction with fresh-permit-each-day.  
13. **Whether issue/closeout may occur offline** or remain Plant-Link-required.  
14. **Classic lifecycle retirement** timeline for `AUTHORIZED` → `activate`.  
15. **AI vendor / corporate approval** before Phase 6.  
16. **Archive filter** MATCH_ANY (default) vs MATCH_ALL UX for multi-select.  
17. **OPF equipment** open questions in §23.11 (credentials, refresh ownership, shared connector, WO/WR scope, area mapping).  

---

## 23. Operations Platform (OPF) equipment integration

**Status:** Equipment catalog pass **implemented** — dedicated `PermitControl.EquipmentConnector` (`Microsoft.Data.SqlClient`), PostgreSQL `opf_equipment*`, API status/catalog, admin CHECK/REFRESH, SQLite cache, searchable picker + manual entry. WO/WR and live OPF read-through remain out of scope. See `docs/OPF-EQUIPMENT-INTEGRATION.md`.  
**Rule:** Do **not** query the OPF database from the Tauri desktop. Do **not** call the Operations Platform web app for plant equipment masters (that app has no WMS equipment API today).

### 23.1 Finding from LOTO (source of truth for the pattern)

Inspected repositories:

| Path | Role |
| --- | --- |
| `C:\Cursor Projects\LCY Apps\loto` | Production OPF equipment + WO/WR integration |
| `C:\Cursor Projects\LCY Apps\operations-platform` | No `WMS_DATA` / `EQUIPMENTS` integration; equipment there is mostly free-text tags |

**What “OPF” means in LOTO:** plant SQL Server database **`WMS_DATA`** (maintenance/work-management), **not** the operations-platform React app.

**Boundary (reuse this):**

```text
Tauri / React  --HTTPS-->  Permit Control API  --PostgreSQL-->  opf_equipment*
                                      ^
                                      |
                         EquipmentConnector (Microsoft.Data.SqlClient, read-only)
                                      |
                         Plant SQL Server (WMS_DATA)
```

- Desktop never holds OPF credentials and never opens SQL Server.
- Permit Control uses a **dedicated connector process** (not SQL inside API handlers).
- LOTO’s Python ODBC choice does not require Permit Control to use ODBC.

### 23.2 Actual LOTO API / connector contract

#### Desktop ↔ LOTO API (pattern for Permit desktop ↔ Permit API)

| Item | LOTO value |
| --- | --- |
| Auth (current) | Header roles (`X-LOTO-Role`, optional operating group/actor) — temporary; Permit uses Windows session bearer |
| Equipment catalog | `GET /api/v1/equipment?q=&area_id=&page=&page_size=` |
| Catalog status | `GET /api/v1/equipment/status` (`opf_available`, last refresh) |
| Catalog refresh | `POST /api/v1/equipment/refresh` (full pull from OPF → Postgres) |
| Live equipment | `GET /api/v1/opf/equipment/{equipment_number}` |
| Live WO / WR | `GET /api/v1/opf/work-orders/{n}`, `GET /api/v1/opf/work-requests/{n}` |
| Readiness | `GET /api/v1/health/ready` reports `postgres` + `opf`; OPF down alone does not fail Postgres readiness |

#### LOTO FastAPI ↔ OPF SQL Server

| Item | Default / notes |
| --- | --- |
| Server | `OPF_SERVER` (default `BTP-SQL2022`) |
| Database | `WMS_DATA` |
| Access | Read-only (`loto_opf_reader` + `OPF_PASSWORD`) |
| Driver | ODBC Driver 18 for SQL Server |
| Writes | **None** |

#### OPF objects used (defaults; overridable via `OPF_*` env)

| Role | Table | Key columns |
| --- | --- | --- |
| Equipment master | `dbo.EQUIPMENTS` | `EQUIPMENTNO`, `DESCRIPTION`, `FUNCTLOCATION` |
| Work orders | `dbo.WORK_ORDERS` | `WORK_ORDER_NO`, description, status, completion fields |
| WO equipment | `dbo.WORK_ORDER_EQUIPMENTS` | `WORK_ORDER_NO`, `EQUIPMENTNO` |
| WO tasks | `dbo.WORK_ORDER_TASKS` | `WORK_ORDER_NO`, `EQUIPMENTNO` |
| Work requests | `dbo.WORK_REQUESTS` | `WORK_REQ_NO`, `EQUIPMENTNO`, status fields |

#### Live equipment DTO (`OpfEquipmentRead`)

| Field | Meaning |
| --- | --- |
| `equipment_id` | OPF `EQUIPMENTNO` string (e.g. `P-7301/B`) — **authoritative plant key** |
| `description` | OPF description |
| `source` | Source object name (e.g. `EQUIPMENTS`) |
| `funct_location` | `FUNCTLOCATION` (area/org hint) |

#### Catalog row DTO (after refresh into LOTO Postgres)

Includes: catalog UUID, `equipment_number`, `equipment_description`, `opf_funct_location`, derived/overridden LOTO area fields, `source_system` (`OPF`), sync timestamps, `active`, plan counts.

**Not available from OPF in current LOTO code:** unit, operational status, asset class, serial number, GIS, etc.

### 23.3 How Permit Control will retrieve equipment data

| Path | When | Purpose |
| --- | --- | --- |
| **A. Offline SQLite catalog** | Always for selection UI | Search tags/descriptions after sync; works when OPF and/or plant API later unavailable |
| **B. Plant catalog API** | Plant Link `READY` | Refresh SQLite from Permit Control PostgreSQL equipment catalog (same role as LOTO Postgres catalog) |
| **C. Live OPF lookup via API** | Optional enrichment when Plant Link ready **and** OPF healthy | Confirm description / funct location; never required to save a draft |
| **D. Manual entry** | Always | Operator types a tag when not in catalog / OPF down |

**Proposed Permit Control API surface (mirror LOTO shapes; ASP.NET):**

- `GET /api/v1/equipment` — paginated search (`q`, area, page)  
- `GET /api/v1/equipment/status` — `opfAvailable`, `lastRefreshAt`, catalog counts  
- `POST /api/v1/equipment/refresh` — admin/ops: OPF → PostgreSQL catalog (capability-gated)  
- `GET /api/v1/opf/equipment/{equipmentNumber}` — live read-through (503 when OPF down)  

Implementation options (decide before build — §23.11):

1. **Embed** LOTO-equivalent pyodbc/ODBC reader inside Permit Control.Infrastructure (C# / ODBC), or  
2. **Shared connector service** reused by LOTO and Permit Control (preferred long-term; not required for first delivery if credentials/ops agree).

Desktop SyncCoordinator (when Plant Link ready): refresh areas **and** equipment catalog into SQLite (full validated replace, same abort rules as areas).

### 23.4 SQLite offline equipment caching

Reuse / extend `reference_catalog` (`catalog = 'equipment'`) **or** add a dedicated `local_equipment` table if search indexes/payload size demand it.

| Cached field | Source |
| --- | --- |
| Stable id | Prefer OPF `equipment_number` as `code`; optional server catalog UUID in `id` |
| `name` / description | Snapshot from last catalog refresh |
| `payload` JSON | `functLocation`, area hints, `sourceUpdatedAt`, `syncedAt` |
| `enabled` / active | From plant catalog |

Rules:

- First launch with empty cache: picker says catalog not synchronized; **manual entry still works**.  
- Failed refresh never clears the previous good catalog.  
- OPF availability must **not** block Save Draft, navigation, or local reads.  
- Internet / `navigator.onLine` must not start equipment sync — only Plant Link `READY`.

### 23.5 Searchable Equipment / Tag selection

UX aligned with LOTO Masters / Primary Equipment patterns, adapted for Permit New Permit:

- Debounced search on tag + description (≈250 ms)  
- Optional area filter using Permit areas (when mapping from `FUNCTLOCATION` exists)  
- Paginated results from **local SQLite** first  
- Selecting a row sets `equipmentTag` / OPF `equipment_id` and populates description snapshot fields  
- Clear affordance: “Not in list — enter tag manually”

### 23.6 Manual equipment entry (required)

Preserve today’s free-text equipment/location behavior as a first-class alternative:

- Manual tag satisfies the equipment readiness gap when non-empty (same as current `EquipmentTag` rule)  
- Optional “look up in OPF” when Plant Link + OPF available (hint only; failure does not wipe typed tag)  
- Do not invent OPF master rows from manual entry  

### 23.7 Populate relevant Permit fields from authoritative equipment

On catalog or live selection, auto-fill (without blocking edits):

| Permit field | From OPF / catalog |
| --- | --- |
| Equipment / tag (`EquipmentTag`) | `equipment_id` / `equipment_number` |
| Description snapshot | `description` |
| Optional area hint | `funct_location` → area suggestion only when mapping is approved |
| Module facts (e.g. `equipmentSystem`) | Optional copy of description/tag — product decision |

Do not overwrite operator-edited fields without confirmation once dirty.

### 23.8 Historical equipment snapshots

**Stronger than LOTO’s default for ECP steps:** Permit Control must **persist** equipment identity **and** description (and funct location if used) on the permit revision / facts / dedicated snapshot columns so PDF and archive remain correct if OPF later changes or is offline.

Recommended store:

- `permits.EquipmentTag` (already)  
- Nullable link to plant catalog UUID if useful  
- Snapshot: `EquipmentDescription`, `EquipmentFunctLocation`, `EquipmentSource` (`OPF_CATALOG` \| `OPF_LIVE` \| `MANUAL`), `EquipmentCapturedAt`  
- Include snapshots in PDF header and `general-work-facts` / module facts as appropriate  

Do **not** rely on live OPF re-resolve for closed/historical permits.

### 23.9 Offline creation invariant

| Condition | Required behavior |
| --- | --- |
| Plant Link unreachable | Create/save drafts with manual tag or last cached catalog selection |
| Plant Link ready, OPF down | Use SQLite/Postgres catalog; live lookup returns unavailable; drafts still save |
| Never refreshed catalog | Manual entry only; clear UI message |
| OPF credentials missing on server | Catalog refresh/live lookup disabled; offline draft path unchanged |

OPF must never be on the critical path for permit creation.

### 23.10 Relationship to existing Permit Control equipment model

Today:

- PostgreSQL `equipment` table (admin/area-tagged) exists but is not OPF-synced.  
- Drafts store free-text `equipment_tag`; plant issue readiness accepts tag or `EquipmentId`.  
- SQLite already allows `reference_catalog` kind `equipment`.

Phase 2 should **prefer OPF `EQUIPMENTNO` as the plant-facing key**, keep manual tags, and avoid forcing a premature merge with the empty admin `equipment` table until mapping rules are decided (§23.11).

### 23.11 Information needed before implementation

1. **OPF credentials for Permit Control** — dedicated read-only SQL login (or shared `loto_opf_reader` policy approval).  
2. **Production `OPF_SERVER` / database** confirmation (defaults vs plant standard).  
3. **Embed ODBC in ASP.NET vs shared connector service** with LOTO.  
4. **Who may run `POST /equipment/refresh`** and how often (manual admin vs scheduled job).  
5. **Area mapping:** reuse LOTO `FUNCTLOCATION` → area derivation, or Permit-only mapping?  
6. **Is Work Order / Work Request live OPF lookup in Phase 2 scope**, or equipment-only first?  
7. **Whether manual tags that are not in OPF remain issue-eligible** without extra confirmation.  
8. **Snapshot fields required on PDF** (minimum: tag + description).  
9. **Conflict policy** when catalog description differs from live OPF at issue time.  
10. **Network path** from Permit Control API host to `WMS_DATA` (firewall / ODBC Driver 18 on API server).  

### 23.12 Explicit non-goals (this design)

- No desktop ODBC / direct OPF queries  
- No writes to OPF  
- No dependency on operations-platform HTTP APIs for equipment masters  
- No blocking of offline permit creation on OPF health  
- No implementation in the documentation-only update that added this section  

---

## Appendix A — Dynamic classification & PDF checklist

| Requirement | Plan section |
| --- | --- |
| Multi-classification relational model | §5.1 |
| Deterministic title generation | §5.3 |
| Classification ordering | §5.4 |
| Archive filtering | §5.5 |
| Revision snapshots | §5.6 |
| PDF title generation | §5.6 |
| Offline classification persistence | §5.7 |
| Classification synchronization | §5.8 |
| Historical compatibility | §5.9, §18 |
| Required migrations (planned, not generated) | §19 |

---

## Appendix B — Key file index (audit anchors)

| Area | Paths |
| --- | --- |
| Desktop architecture rule | `.cursor/rules/desktop-architecture.mdc` |
| Docs | `docs/ARCHITECTURE.md`, `DATA-MODEL.md`, `SYNC.md`, `PERMIT-MODULES.md`, `API.md`, `DESIGN.md` |
| UI types/workflow | `src/permitTypes.ts`, `src/workflow.ts`, `src/screens/NewPermit.tsx` |
| Local store | `src-tauri/src/store.rs`, `src-tauri/src/migrations/*.sql` |
| Sync | `src/services/syncCoordinator.ts`, `permitPush.ts`, `plantLink.ts` |
| Domain | `server/PermitControl.Domain/Classification.cs`, `PlantWorkflow.cs`, `GeneralWorkAcceptance.cs`, `PermitDocuments.cs` |
| PDF | `PermitPdfExportService.cs`, `PdfSharpPermitRenderer.cs` |
| Admin | `AdministrationService.cs`, `CatalogConfiguration.cs` |
| Overview | `architecture-overview/APPLICATION-ARCHITECTURE-OVERVIEW.md` |
| LOTO OPF (external pattern) | `loto/api/app/integrations/opf/`, `loto/api/app/api/v1/opf.py`, `loto/api/app/api/v1/equipment.py`, `loto/docs/LOTO_APPLICATION_GUIDE.md`, `loto/docs/opf/RESOLUTION.md` |
| OPF equipment design | §23 of this plan |

---

## Appendix C — What documentation/design passes deliberately did not do

- No application code changes for the overhaul beyond approved Phase 1 foundation work documented separately  
- No OPF equipment integration implementation  
- No desktop queries to OPF SQL Server  
- No invented approved safety baseline lists  

---

*End of unified permit architecture audit and development plan.*
