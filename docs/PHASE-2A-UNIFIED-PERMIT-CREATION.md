# Phase 2A — Unified Permit Creation and Dynamic Classification

**Status:** Implemented  
**Date:** 2026-12-11  
**Parent:** [UNIFIED-PERMIT-ARCHITECTURE-PLAN.md](./UNIFIED-PERMIT-ARCHITECTURE-PLAN.md) · [PHASE-1-UNIFIED-PERMIT-FOUNDATION.md](./PHASE-1-UNIFIED-PERMIT-FOUNDATION.md)

## Summary

New Permit no longer uses the six-type chooser. Every draft starts as General Work. Work Activities drive `PermitClassificationModel.Resolve` offline; `permits.PermitType` stores the primary specialty; `permit_classifications` hold the full set; specialty modules activate as a union; inactive module answers are retained; archive supports MATCH_ANY / MATCH_ALL.

## Out of scope (Phase 3+)

- Full published `permit_rules` conditional field engine
- Working at Heights structured platform/fall-protection catalog
- Final policy for Entry ↔ Confined Space and Line Break ↔ Opening & Blinding
- Equipment selection auto-fill of description/area hint beyond tag
