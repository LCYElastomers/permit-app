# Security Assessment Report — LCY Permit Control

## 1. Document control

| Field | Value |
| --- | --- |
| Document title | Security Assessment Report |
| Application | LCY Permit Control (`permit-app`) |
| Assessment date | 2026-11-11 |
| Branch | `main` |
| Commit | `fd3909a1cb484d4f4f41dfda5024b64ecf457f11` |
| Assessment type | Read-only repository assessment with non-destructive local tests |
| Classification | Internal — security assessment |
| Related package | See files under `security-assessment/` |

## 2. Executive overview

Permit Control is an offline-first Tauri desktop permit-to-work system with a .NET Plant Link API. Domain PIN and role controls are meaningfully implemented for many safety actions, but the API currently allows **session issuance from client-supplied Windows usernames without PIN**, and allows **unauthenticated permit reads, sync writes, and PDF export**. See `EXECUTIVE-SUMMARY.md`.

This report does **not** certify security, compliance, or fitness for production without remediation and environmental controls.

## 3. Application overview

- **Clients:** React UI inside Tauri 2 on Windows tablets/desktops  
- **Local store:** SQLite via Rust (`permit-control.sqlite` in AppData)  
- **Server:** ASP.NET Core 9 API + PostgreSQL + filesystem exports  
- **Users:** Operators, authorizers, supervisors, safety, admins  
- **Data:** Operational permits, catalogs, directory attributes, PIN/session material, PDFs  

Inventory detail: `REPOSITORY-INVENTORY.md`.

## 4. Assessment objectives

Complete discovery, classification, threat modeling, control review, automated testing, findings validation, remediation planning, and auditor evidence packaging per the engagement instructions.

## 5. Scope

Repository contents for desktop client, Tauri layer, server solution, docs, lockfiles, and local test execution.

## 6. Out-of-scope items

Production systems; external live APIs; destructive/DoS/load tests; social engineering; physical security; legal compliance determinations; installing unapproved global scanners; modifying production application behavior (assessment created documentation and non-destructive security unit tests only).

## 7. Assessment standards and references

Used as guidance where relevant: NIST SSDF (SP 800-218), OWASP ASVS / Top 10 / API Top 10, OWASP Desktop App Security Top 10, CIS Controls (high level), CWE, CVSS (selective), Tauri security guidance.

**Not applicable / limited:** full MASVS mobile program (no separate mobile binary), Kubernetes/CIS container benchmarks (no K8s/Docker manifests), PCI DSS (no card data).

## 8. Assessment methodology

1. Inventory and doc-vs-code comparison  
2. Data classification observations  
3. STRIDE-style threat model  
4. Manual review of authn/z, injection, desktop, API, crypto, logging, supply chain, CI  
5. Native automated tests and audits  
6. Added `tests/security/*` unit tests  
7. Finding validation and remediation mapping  
8. Evidence packaging under `security-assessment/evidence/`

## 9. Repository and architecture summary

Offline-first desktop writes SQLite first; Plant Link sync only after health+ready probes to the configured API base (default `https://permit-control.local`). API is the only PostgreSQL interface. See architecture docs and `THREAT-MODEL.md`.

**Doc drift:** root README is still a Vite template; some sync docs understate implemented push/PDF features.

## 10. Data classification observations

| Observed data type | Source | Storage | Transmission | Likely sensitivity | Existing protection | Verification | Open question |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Permit working state | UI / SQLite | Local SQLite | Sync push JSON when ready | Confidential operational/safety | AppData ACLs; no DB crypto observed | Code | Device encryption policy? |
| Authoritative permits | API / PG | PostgreSQL | HTTPS intended | Confidential | App authz incomplete on reads | Code | DB TDE/backups? |
| PDF exports | API renderer | Server filesystem | Download API | Confidential | Key regex; **no auth** on download | Code | Who may print? |
| Directory names / Windows IDs | Seed / admin | PG + API | Identity JSON | Internal / personnel | Admin APIs gated; bootstrap enum gap | Code | HR approval for seeds? |
| PIN hashes | Enrollment | PG | PIN in JSON body to API | Authentication secret | Argon2id; TLS assumed | Code | PIN in logs at proxy? |
| Session bearer | Login | sessionStorage + PG hash | Authorization header | Authentication secret | Hash at rest; client storage | Code | Logout revoke? |
| Health status | Probe | Transient | GET health/ready | Low | Minimal body | Code | OK |

No formal legal classification scheme was found in-repo.

## 11. Threat model summary

Highest risks: spoofable Windows session bootstrap (T-01), unauthenticated sync (T-03), unauthenticated permit/PDF disclosure (T-02/T-04), shared/stolen tablet local data (T-09). Full register: `THREAT-MODEL.md`.

## 12. Tests performed

See `SECURITY-TEST-PLAN.md` and `TEST-RESULTS.md`.

## 13. Test results

| Test ID | Security objective | Test method | Result | Evidence | Finding ID |
| --- | --- | --- | --- | --- | --- |
| SEC-TEST-001 | HTTPS default | Vitest | Pass | EVID-017 | — |
| SEC-TEST-002 | Timeout bound | Vitest | Pass | EVID-017 | — |
| SEC-TEST-003 | sessionStorage token | Vitest | Pass | EVID-017 | — |
| SEC-TEST-004 | Plant Link sync gate | Vitest | Pass | EVID-017 | — |
| SEC-TEST-100 | Frontend suite | Vitest | Pass | EVID-002 | — |
| SEC-TEST-101 | Domain suite | dotnet | Pass | EVID-003 | — |
| SEC-TEST-102 | Rust suite | cargo | Pass | EVID-004 | — |
| SEC-TEST-103 | Build | npm run build | Pass | EVID-005 | — |
| SEC-TEST-104 | npm audit | audit | Advisories | EVID-006 | SEC-LOW-001 |
| SEC-TEST-105 | NuGet vulns | dotnet list | Advisories | EVID-007 | SEC-HIGH-004 |
| SEC-TEST-106 | ESLint | lint | Fail (quality) | EVID-009 | — |
| SEC-MAN-* | API authz | Lab manual | Not executed | plan | SEC-CRIT/HIGH/MED |

## 14. Security control results

| Result | Count |
| --- | --- |
| Pass | 18 |
| Pass with observation | 11 |
| Partial | 7 |
| Fail | 12 |
| Not applicable | 7 |
| Not tested | 4 |
| Unable to verify | 8 |

Detail: `SECURITY-CONTROL-MATRIX.md`.

## 15. Findings summary

| Finding ID | Title | Severity | Status | Affected component | Recommended priority |
| --- | --- | --- | --- | --- | --- |
| SEC-CRIT-001 | Client-asserted Windows identity issues session without PIN | CRITICAL | Confirmed | Identity API | Immediate |
| SEC-HIGH-001 | Permit GET APIs unauthenticated | HIGH | Confirmed | Permit API | Immediate |
| SEC-HIGH-002 | Sync push unauthenticated | HIGH | Confirmed | Sync API | Immediate |
| SEC-HIGH-003 | PDF export/download unauthenticated | HIGH | Confirmed | Export API | Immediate |
| SEC-HIGH-004 | Transitive Pkcs package advisories | HIGH (advisory) | Potential | NuGet graph | Near-term investigate |
| SEC-MED-001 | Areas API unauthenticated | MEDIUM | Confirmed | Areas API | Near-term |
| SEC-MED-002 | User enumeration via session open | MEDIUM | Confirmed | Identity | Near-term |
| SEC-MED-003 | Logout does not revoke server session | MEDIUM | Confirmed | Sessions | Near-term |
| SEC-MED-004 | Tauri CSP null | MEDIUM | Confirmed | Desktop | Near-term |
| SEC-MED-005 | Local SQLite / token weak at-rest protection | MEDIUM | Confirmed | Desktop | Planned + IT |
| SEC-MED-006 | publish-linux binaries in git | MEDIUM | Confirmed | Repo artifacts | Near-term |
| SEC-MED-007 | HTTPS not enforced in API host code | MEDIUM | Confirmed / env UTV | API hosting | Near-term |
| SEC-LOW-001 | npm minimatch via eslint | LOW | Likely | DevDeps | Planned |
| SEC-LOW-002 | AllowedHosts `*` | LOW | Confirmed | API config | Planned |
| SEC-LOW-003 | No HTTP rate limiting | LOW | Confirmed | API | Planned |
| SEC-LOW-004 | No CI security workflows | LOW | Confirmed | DevOps | Planned |
| SEC-LOW-005 | Weak domain matching | LOW | Confirmed | Identity | Near-term |
| SEC-INFO-001 | Identifiable seed personnel | INFORMATIONAL | Confirmed | DirectorySeed | Management |
| SEC-INFO-002 | Documentation drift | INFORMATIONAL | Confirmed | Docs | Planned |
| SEC-INFO-003 | Unused auth policy stubs | INFORMATIONAL | Confirmed | API | Planned |
| SEC-INFO-004 | cargo-audit missing | INFORMATIONAL | Confirmed | Tooling | Planned |
| SEC-INFO-005 | No formal SBOM | INFORMATIONAL | Confirmed | Supply chain | Planned |

**Totals:** Critical 1 · High 4 · Medium 7 · Low 5 · Informational 5

## 16. Detailed findings

See `FINDINGS-REGISTER.md` (authoritative detailed text, evidence, and remediation notes).

## 17. Positive security practices

- Offline-first field continuity without blocking on API health  
- Argon2id PIN hashing, lockout, weak PIN denylist  
- Session token hashing and expiry  
- Role-gated domain commands for many lifecycle actions  
- Parameterized SQLite and EF queries observed  
- Export storage key jail and PDF filename sanitization  
- Client Plant Link readiness gate before sync  
- Generic API error responses to clients  
- `.env` gitignore with placeholder examples  

## 18. Dependency and supply-chain review

- Lockfiles present for npm and Cargo; NuGet restore graph available  
- npm: moderate minimatch via eslint toolchain (SEC-LOW-001)  
- NuGet: Pkcs 8.0.1 advisories Potential (SEC-HIGH-004)  
- cargo-audit not installed (SEC-INFO-004)  
- Committed publish output (SEC-MED-006)  
- Formal SBOM not generated (`SBOM-NOTES.md`)

## 19. Authentication and authorization review

**Confirmed strengths:** PIN crypto/policy; many mutations require session+role(+PIN); admin catalog access checks ADMIN capability.

**Confirmed failures:** Windows username spoof → session; unauthenticated permit read, sync push, PDF export, area write; client logout without server revoke; user roster disclosure on bootstrap.

Evidence: EVID-011, EVID-012, EVID-020–024.

## 20. Data protection review

Intended HTTPS client default; server launch profile HTTP; SQLite plaintext in profile; sessionStorage bearer; Argon2id for PINs; PDF SHA-256 recorded. Device encryption and PG encryption Unable to verify.

## 21. Logging and auditability review

Credential and some admin audits exist. Unauthenticated privileged endpoints cannot attribute a user. No SIEM integration in-repo. Client-facing errors are sanitized.

## 22. Build and deployment review

No CI workflows found. Manual builds succeed. Swagger limited to Development. Deployment TLS/hosting Unable to verify. publish-linux artifacts tracked in git.

## 23. Operational resilience review

Strong local transactional draft/outbox behavior (Rust tests). Sync idempotency logic exists but lacks authentication. Backup/restore of PostgreSQL not evidenced in-repo. Stress testing not performed.

## 24. Remediation priorities

Follow `REMEDIATION-PLAN.md`: contain network exposure; fix session bootstrap; authenticate sync/reads/exports/areas; then logout revoke, CSP, artifact cleanup, dependency upgrades, CI/SBOM, Entra roadmap.

## 25. Residual risk

Even after fixing API authn/z gaps, residual risks include stolen/shared tablets with offline SQLite, malicious code in the WebView process, compromised dependencies, insider DB access, and operational PIN sharing. Management should explicitly accept or mitigate offline-device risk.

## 26. Limitations

See `ASSESSMENT-LIMITATIONS.md`.

## 27. Conclusion

Within the tested repository scope, **one critical and multiple high-severity authorization/authentication gaps are confirmed by source evidence**. Positive domain controls and passing unit tests are real but insufficient to offset unauthenticated Plant Link API surfaces. No claim is made that all vulnerabilities have been found.

## 28. Auditor evidence index

See `AUDITOR-EVIDENCE-INDEX.md` (EVID-001–EVID-030).

## 29. Appendices

- A. `REPOSITORY-INVENTORY.md`  
- B. `THREAT-MODEL.md`  
- C. `SECURITY-CONTROL-MATRIX.md`  
- D. `FINDINGS-REGISTER.md`  
- E. `SECURITY-TEST-PLAN.md` / `TEST-RESULTS.md`  
- F. `REMEDIATION-PLAN.md`  
- G. `SBOM-NOTES.md`  
- H. `ASSESSMENT-LIMITATIONS.md`  
- I. `security-assessment/evidence/*`  
- J. Added tests: `tests/security/*.test.ts`  
