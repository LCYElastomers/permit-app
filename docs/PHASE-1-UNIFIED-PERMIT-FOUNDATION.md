# Phase 1 — Unified Permit Domain Foundation

**Status:** Implemented (contracts + schema foundation)  
**Date:** 2026-12-11  
**Parent plan:** [UNIFIED-PERMIT-ARCHITECTURE-PLAN.md](./UNIFIED-PERMIT-ARCHITECTURE-PLAN.md)

This pass establishes domain contracts, classification semantics, working-state v3, sign-off security design, and documentation alignment. It does **not** replace the New Permit UI, implement scanning/AI, rewrite specialty modules, delete test data, or apply migrations.

---

## 1. Updated PermitType semantics

| Concept | Meaning |
| --- | --- |
| **Applicable classifications** | Authoritative multi-row set on `permit_classifications` (per permit revision) |
| **Primary classification** | Lowest configured `DisplayOrder` among specialty codes; if none, `GENERAL_WORK` |
| **`permits.PermitType`** | Compatibility column storing the **primary** classification |

Rules:

- New permits may begin preparation as General Work, but once specialties apply, `PermitType` becomes the primary specialty (e.g. `HOT_WORK`), not a frozen `GENERAL_WORK`.
- Structured classification rows are authoritative for title, archive filters, and multi-specialty module union.
- There is no `COMBINED_WORK` classification.

---

## 2. Primary classification determination

Implemented in `PermitClassificationModel.Resolve`:

1. Distinct selected codes  
2. Assign `DisplayOrder` from Administration catalog (`classification_definitions`), falling back to built-in ranks  
3. Sort by `DisplayOrder`, then code  
4. Primary = first specialty; else `GENERAL_WORK`

---

## 3. Multi-classification model

Tables (migration generated, **not applied** in this pass):

- `classification_definitions` — configurable catalog (code, name, title fragment, display order, specialty flag)
- `permit_classifications` — `(PermitId, PermitRevision, ClassificationCode, DisplayOrder, Source)`

Sources: `ENGINE`, `MANUAL_CORRECTION`, `MIGRATION`, `LEGACY_PERMIT_TYPE`.

---

## 4. Deterministic title generation

`PermitClassificationModel.DisplayTitle`:

- Specialty set → `FRAGMENT / FRAGMENT PERMIT` (GENERAL_WORK omitted)
- General only → `GENERAL WORK PERMIT`
- Never → `COMBINED WORK PERMIT`

Shared by domain, PDF (`GeneralWorkDocuments.Compose`), and client (`src/services/permitClassification.ts`).

---

## 5. Classification ordering configuration

Administration-owned `classification_definitions.DisplayOrder`.  
Seeded defaults: Excavation 10, Hot Work 20, Confined Space 30, Opening/Blinding 40, Live Electrical 50, General Work 100.  
Clients must not invent a different order.

---

## 6. Archive filter contract

| Mode | Behavior | Default |
| --- | --- | --- |
| `MATCH_ANY` | Permit matches if it holds **any** selected classification | **Yes** |
| `MATCH_ALL` | Permit matches only if it holds **all** selected classifications | No |

Filter on classification codes only — never title substring matching.  
Helpers: domain `MatchesArchiveFilter`, client `matchesArchiveFilter`.

---

## 7. Working-state v3 contract

Writer version is now **3**. Readers still accept v1 and v2.

```json
{
  "version": 3,
  "primaryClassification": "HOT_WORK",
  "classifications": [{ "code": "HOT_WORK", "displayOrder": 20 }],
  "activities": [],
  "workflowStep": 0,
  "otherAreaDescription": "",
  "configurationVersion": null,
  "answers": {},
  "moduleState": { "hazards": [], "controls": [], "fields": {}, "names": {}, "signatures": {} },
  "retainedModuleState": {},
  "permitType": "HOT_WORK"
}
```

Unknown keys are preserved on rewrite. Unsupported versions remain read-only (`preserveWorkingState`).  
Rust `canonical_working_state` validates v1|v2|v3.

---

## 8. Classification / conditional-rule contract

`PermitRequirementInput` / `PermitRequirementResult` / `PermitRequirementContract.Evaluate` define the shared seam for:

- Classification Engine  
- Conditional Form Engine (Phase 3 expands published `permit_rules`)  
- Readiness Evaluation  

Phase 1 evaluates classification set, title, module union, and basic blockers. Published rule expansion remains Phase 3. AI must never satisfy mandatory gates.

---

## 9. Sign-off security design

| Element | Design |
| --- | --- |
| Desired UX | Authenticated user + explicit confirmation + permit UUID + revision + acting role + timestamp + auditable decision |
| Policy | `RequirePinForLifecycleSignOff` (seeded **true** during transition) |
| Confirmation methods | `PIN` (fallback/recovery) · `EXPLICIT_SESSION_CONFIRMATION` |
| Invariant | Session user must equal signer (`SignOffAssurance.ActorMaySign`) |
| Issue gates | `SignOffAssurance.IssueInvariants` |

PIN infrastructure remains for enrollment, shared-device switch, recovery, and fallback. Lifecycle still requires PIN until the policy is flipped and Phase 4 wires confirmation endpoints. Do not remove server authentication checks.

---

## 10. Existing PermitType consumers (audit)

High-risk consumers that still treat a single type as the full identity (must be updated as Phase 2 wires multi-class UI/readiness):

| Area | Paths |
| --- | --- |
| Sync | `GeneralWorkAcceptance`, `permitPush.ts`, `generalWorkDraft.ts`, `store.rs` |
| PDF | `PermitDocuments.cs`, `PermitPdfExportService.cs` |
| Modules / readiness | `PermitPreparation`, `SpecialtyRequirements`, `ReadinessCorrection`, `lifecyclePrompt.ts`, `readinessIssues.ts`, `AuthorizationPanel.tsx` |
| UI | `NewPermit.tsx`, `permitTypes.ts`, `ArchiveScreen.tsx`, `PermitDetail.tsx`, list screens, `plantStatus.ts` |
| Admin | field/template `PermitType` scoping |
| Tests | `GeneralWorkSyncTests`, readiness/PDF fixtures |

Phase 1 mitigations already in place:

- Sync create persists `permit_classifications` and sets `PermitType` = primary  
- PDF loads classification rows for title when present; else legacy `PermitType`  
- Module composition on create unions modules across applicable classifications  

---

## 11. Historical compatibility

- Existing rows without classification children remain readable via `FromLegacyPermitType(Permit.PermitType)`  
- Events, approvals, exports, UUIDs, and numbers are untouched  
- Working-state v1/v2 remain readable  
- No operational data deleted in this pass  

Future go-live backfill: insert one `LEGACY_PERMIT_TYPE` classification row per permit/revision from `PermitType`.

---

## 12. Test-data reset strategy (future — do not implement a destructive button)

Before go-live testing, perform a **controlled** reset that **preserves configuration** and removes **operational test records**.

### Preserve

- Users, roles, qualifications, PIN credentials (unless Security requests otherwise)
- Areas, equipment, contractors, catalogs (hazards/controls/PPE/work types)
- `classification_definitions`, form publications, field definitions, rules, templates
- Policy settings

### Remove / recreate carefully

| Store | Operational artifacts |
| --- | --- |
| PostgreSQL | Permits and children (events, approvals, modules, facts, hazards, controls, PPE, classifications, suspensions, extensions, closeouts, participants, revisions) |
| PostgreSQL | `sync_events` receipts tied to test permits; `permit_exports` rows; `attachments` metadata |
| Server files | `PERMIT_FILE_ROOT` export/attachment blobs for those keys |
| Device SQLite (Getac + desktop) | `local_permits`, `local_permit_events`, `outbox` pending rows; keep `reference_*` caches if still valid |
| Sync | Coordinate wipe order: stop clients → clear device outbox → clear server operational tables/files → optional permit number counter reset → redeploy/restart API → refresh device catalogs |

Do **not** ship a one-click destructive reset in the product UI.

---

## 13–17. Delivery checklist

See the Phase 1 completion report in the implementing change summary for files changed, migration name, redeploy/MSI notes, and test results.

---

## 18. Remaining prerequisites for Phase 2

1. Apply EF migration + SQL script in target environments (not auto-applied here)  
2. Replace TypeChooser with activity-driven classification (still start as General Work)  
3. Wire archive UI to `MATCH_ANY` / `MATCH_ALL` multi-select on classification codes  
4. Extend readiness/lifecycle prompts to union requirements across classifications  
5. Admin UI to edit `classification_definitions` display order  
6. Revise path: rewrite classification rows for new revision  
7. Historical backfill job for `permit_classifications`  
8. Flip `RequirePinForLifecycleSignOff` only after Phase 4 sign-off UX is ready  
9. Stakeholder Word-form reconciliation still outstanding for full requirement matrix  
