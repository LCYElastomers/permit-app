# Phase 3 — Smart Conditional Forms and Final Permit Check

**Status:** Implemented (2026-12-11)  
**Depends on:** Phase 1 foundation, Phase 2A unified creation, OPF equipment integration

## What shipped

- Runtime evaluation of published `permit_field_*` / `permit_rules` via `ConditionalFormEngine` (shared by client + server). Built-in `PublishedFormPacks.Default` when publication version is 0.
- Yes/No controls (`null` / `true` / `false`), checkbox multi-select for catalogs, WaH from hazard `fall` (no duplicate applicability question).
- Plant Standard PPE (empty until Safety approves) vs Additional PPE (placeholder candidates). Placeholders cannot satisfy readiness.
- Materials / departments / fire-extinguisher catalogs with `IsPlaceholder` + OTHER text paths.
- Final Permit Check (step 05) with actionable readiness rows and Save & Return.
- Offline: default pack always available; Plant Link READY refreshes `/api/v1/forms/published` into SQLite `reference_catalog`.
- Server Issue path evaluates requirement blockers independently of client `ready` flags.

## Migration (do not auto-apply)

- EF: `20261211193859_Phase3ConditionalFormsCatalogs`
- SQL: `deploy/sql/Phase3ConditionalFormsCatalogs.sql`

## Remaining Safety / Chad inputs

- Approved Plant Standard PPE baseline
- Authoritative Materials list
- Working-at-heights platform catalog (replace Option A–D placeholders)
- Fire extinguisher types approved for Hot Work
- Department catalog confirmation
