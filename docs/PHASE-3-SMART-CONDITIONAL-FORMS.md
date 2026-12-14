# Phase 3 — Smart Conditional Forms and Final Permit Check

**Status:** Implemented + approved safety catalogs integrated (2026-12-11)  
**Depends on:** Phase 1 foundation, Phase 2A unified creation, OPF equipment integration

## What shipped

- Runtime evaluation of published `permit_field_*` / `permit_rules` via `ConditionalFormEngine` (shared by client + server). Built-in `PublishedFormPacks.Default` when publication version is 0.
- Yes/No controls (`null` / `true` / `false`), checkbox multi-select for catalogs, WaH from hazard `FALL` (label **Working at Heights**; no duplicate applicability question).
- **Plant Standard PPE** (Hard Hat, Safety Glasses, FR Clothing, Steel-Toe Boots, Gloves, Hearing Protection) auto-applied on new Permits; Final Check shows **APPLIED** (configuration, not wear confirmation).
- **Additional PPE:** Respiratory Protection, Goggles, Face Shield, Chemical Suit, Chemical Gloves, Chemical Boots. Respiratory reveals APR/ASR.
- **Fire Extinguisher** is a Control; types CO₂ and Dry Chemical Multipurpose.
- **Work platforms:** JLG, Scissor Lift, Personnel Basket, Ladder, Scaffold, Other (+ specify).
- Materials / departments catalogs may still include development placeholders until Chad/Safety finalize.
- Final Permit Check (step 05) with actionable readiness rows and Save & Return.
- Offline: default pack + approved catalogs always available; Plant Link READY refreshes `/api/v1/forms/published` into SQLite `reference_catalog`.
- Server Issue path evaluates requirement blockers independently of client `ready` flags.

## Migrations (do not auto-apply)

- `20261211193859_Phase3ConditionalFormsCatalogs`
- `20261211204628_Phase3ApprovedSafetyCatalogs` (work platforms + approved hazard/PPE/extinguisher/control seed)
- SQL: `deploy/sql/Phase3ApprovedSafetyCatalogs.sql`

## Source

- Hazards: `docs/hazards.xlsx` (28 rows; duplicate “Stored mechanical energy” collapsed) + Working at Heights (`FALL`) + Other
