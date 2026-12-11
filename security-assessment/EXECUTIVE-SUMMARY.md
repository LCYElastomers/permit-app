# Executive Summary — Security Assessment

**Application:** LCY Permit Control  
**Assessment date:** 2026-11-11  
**Repository branch / commit:** `main` / `fd3909a1cb484d4f4f41dfda5024b64ecf457f11`  
**Assessment type:** Read-only source and configuration review with non-destructive local automated tests  

## Application purpose

Permit Control is an offline-first desktop application for plant permit-to-work. Field tablets and leadership desktops store work locally, then synchronize with a plant API when Plant Link is verified ready. The system handles operational safety permits, user roles, PIN-gated approvals, and printable PDF records.

## Assessment purpose

Provide management and auditors with an evidence-based view of security posture, confirmed controls, gaps, and prioritized remediation—without claiming certification or guaranteed security.

## Scope

- Tauri + React desktop client
- Rust local SQLite layer
- ASP.NET Core API and domain/infrastructure libraries
- Dependency lockfiles and available native audits
- In-repository documentation and configuration

## Out of scope (examples)

Production systems, live plant networks, identity-provider consoles, firewall/reverse-proxy configs, destructive or load testing, legal/privacy certification, and social engineering.

## Methods used

Repository inventory; threat modeling; manual secure-code review across authentication, authorization, desktop, API, crypto, logging, and supply chain; `npm test`, `dotnet test`, `cargo test`, `npm run build`, `npm audit`, `dotnet list package --vulnerable`; new client security unit tests under `tests/security/`.

## Overall security posture

The product shows **strong domain-level safety design** in several places: Argon2id PIN hashing, role checks on many lifecycle commands, parameterized SQL, sanitized API errors, Plant Link readiness gating for the official client, and careful local SQLite transaction handling.

However, the **Plant Link API currently exposes multiple high-impact operations without authentication**, and **Windows identity is client-asserted**, allowing a uniquely mapped account to receive a bearer session **without a PIN**. On a reachable plant API, these issues dominate residual risk.

This assessment does **not** certify the application as secure or compliant.

## Positive controls observed

- Offline-first design that does not block field work on API health
- PIN policy with lockout, weak-PIN rejection, and Argon2id
- Session tokens stored hashed server-side with expiry
- Generic client-facing API error messages
- Local file storage path traversal protections for export keys
- PDF download filename sanitization in Tauri
- Sync readiness gated to Plant Link `ready` in the client
- Substantial domain unit tests for capability and PIN behavior

## Findings by severity

| Severity | Count |
| --- | --- |
| Critical | 1 |
| High | 4 (3 confirmed code gaps + 1 potential vulnerable transitive package) |
| Medium | 7 |
| Low | 5 |
| Informational | 5 |

## Most important risks

1. **SEC-CRIT-001:** Spoofable Windows username can mint a session without PIN.  
2. **SEC-HIGH-002 / SEC-HIGH-001 / SEC-HIGH-003:** Unauthenticated sync push, permit reads, and PDF export/download.  
3. **Shared-device and offline data exposure** (SQLite/session token) if tablets are lost or shared without endpoint controls.

## Important limitations

Source-code-focused review; no production access; TLS termination and network segmentation not verified; `cargo-audit` and formal SBOM tooling not available; git history only sampled; working tree was dirty at assessment time.

## Immediate actions

1. Restrict network exposure of the API until authentication gaps are closed.  
2. Stop issuing sessions from unauthenticated client-supplied Windows usernames (require PIN or real Windows/Entra proof).  
3. Require authentication/authorization on sync push, permit reads, PDF export/download, and area writes.  
4. Add server-side logout revocation.  
5. Investigate and upgrade the reported `System.Security.Cryptography.Pkcs` transitive advisories.

## Management decisions needed

- Acceptable Plant Link network trust model until Entra ID is delivered  
- Endpoint encryption / tablet loss policy for offline SQLite  
- Whether seeded real personnel names may appear in non-production databases  
- Timeline and ownership for removing committed `publish-linux` binaries  

## Conclusion

No critical finding was left undocumented. Confirmed authentication and authorization gaps on the API should be treated as **release blockers for any environment where the API is reachable by more than a fully trusted host identity layer**. Passing unit tests and builds improve confidence in functional correctness but **do not** prove the system is free of vulnerabilities.
