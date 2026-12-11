# Findings Register

| Field | Value |
| --- | --- |
| Assessment date | 2026-11-11 |
| Branch / commit | `main` / `fd3909a1cb484d4f4f41dfda5024b64ecf457f11` |
| Totals | Critical 1 · High 4 (3 confirmed endpoint/auth gaps + 1 potential transitive advisory) · Medium 7 · Low 5 · Informational 5 |

---

## SEC-CRIT-001 — Client-asserted Windows identity issues bearer session without PIN

| Field | Content |
| --- | --- |
| Severity | CRITICAL |
| Validation status | Confirmed |
| CWE | CWE-287 Improper Authentication; CWE-290 Authentication Bypass by Spoofing |
| OWASP | A07:2021 Identification and Authentication Failures; API2 Broken Authentication; DA2 |
| Affected component | Plant Link identity bootstrap |
| Affected file / lines | `server/PermitControl.Api/Controllers/IdentityController.cs` ~12–17; `server/PermitControl.Infrastructure/Directory/DirectoryService.cs` ~14–32, ~566–572; `src/services/identity.tsx` ~67–80; `src-tauri/src/lib.rs` `current_windows_account` |
| Plain-language description | The API trusts a Windows username sent by the caller. If that name uniquely matches a user, it returns a full login token without asking for the PIN. |
| Technical description | `OpenWindowsAsync` normalizes client-supplied domain/username, and on a single enabled match calls `IssueAsync`, creating a hashed session token with 12-hour expiry. There is no Kerberos/Negotiate/Entra assertion validation. Seeded Super Admin `bobby.fitzgerald` is a unique map candidate. |
| Evidence | `evidence/authentication-review.txt`; code paths above; domain tests document mapped OpenWindows success without PIN (`DirectoryTests`). |
| Reproduction / verification | With database configured and a uniquely mapped user: `POST /api/v1/identity/sessions` with that username and observe `kind=mapped` + session token. **Not executed against production; proposed for isolated lab only.** |
| Preconditions | API reachable; PostgreSQL configured; target user enabled and uniquely mapped |
| Likely attack / failure scenario | Plant-LAN attacker impersonates an authorizer or Super Admin, then performs admin or non-PIN-gated operations, or enrolls/uses PIN flows as that user where allowed by state. |
| Business impact | Unauthorized plant identity; potential unsafe permit administration; audit attribution falsehood |
| Existing mitigating controls | Unique-match requirement; PIN still required for many lifecycle actions; sessions hashed at rest; intended plant-local network |
| Likelihood | High when API is network-reachable without additional controls |
| Recommended remediation | Do not issue sessions from client-supplied usernames alone. Prefer integrated Windows auth / Entra tokens, or always require PIN (or platform-attested identity) before `IssueAsync`. Treat mapped auto-login as local OS proof only if enforced by the server/host, not JSON fields. |
| Suggested owner | API / identity engineering |
| Suggested priority | Immediate (0–7 days containment) |
| Remediation complexity | Medium–High |
| Verification test after remediation | Unauthenticated POST with arbitrary username must not return a usable bearer; mapped login requires cryptographic proof or PIN |
| Residual risk | Shared Windows accounts and stolen interactive sessions remain |
| Related findings | SEC-MED-002, SEC-MED-003, SEC-HIGH-001..003 |
| Auditor note | Architecture docs describe Windows account + PIN; implementation auto-issues token on map without PIN. |
| Limitations | Production network segmentation and mutual TLS were not verified |

**CVSS 3.1 (provisional):** 8.8 `AV:A/AC:L/PR:N/UI:N/S:U/C:H/I:H/A:H` — assumes adjacent plant network access without auth. Adjust if API is strongly isolated.

---

## SEC-HIGH-001 — Permit list and detail APIs require no authentication

| Field | Content |
| --- | --- |
| Severity | HIGH |
| Validation status | Confirmed |
| CWE | CWE-306 Missing Authentication for Critical Function |
| OWASP | API1 Broken Object Level Authorization / API2; A01 Broken Access Control |
| Affected component | Permit read API |
| Affected file / lines | `PermitLifecycleController.cs` ~11–24; `DirectoryService.ListPermitsAsync` / `GetPermitAsync` ~269–283 |
| Plain-language description | Anyone who can reach the API can list and read permit records when the database is configured. |
| Technical description | Controllers return directory permit views without reading `Authorization`. Service methods accept no token. |
| Evidence | `evidence/authorization-review.txt` |
| Reproduction | Lab only: `GET /api/v1/permits` without Authorization header after DB configured |
| Preconditions | Database configured; API reachable |
| Likely attack / failure scenario | Disclosure of job descriptions, areas, equipment, lifecycle status |
| Business impact | Confidential operational/safety information exposure |
| Mitigations | Plant-local hosting assumption; readiness required for client use (not for raw HTTP clients) |
| Likelihood | High if API exposed on LAN |
| Remediation | Require valid session; apply role-based filtering |
| Owner | API engineering |
| Priority | Immediate / near-term |
| Complexity | Low–Medium |
| Verification | Unauthenticated GET returns 401 |
| Residual risk | Over-broad authenticated roles |
| Related | SEC-CRIT-001, SEC-HIGH-003 |
| Auditor note | UI may hide data; server does not enforce |
| Limitations | No live exploit against plant systems performed |

**CVSS:** not assigned precisely for deployment exposure; severity based on code reachability.

---

## SEC-HIGH-002 — Sync push accepts permit create/submit/revise without authentication

| Field | Content |
| --- | --- |
| Severity | HIGH |
| Validation status | Confirmed |
| CWE | CWE-306; CWE-345 Insufficient Verification of Data Authenticity |
| OWASP | API2; API1; A01 |
| Affected component | `POST /api/v1/sync/push` |
| Affected file / lines | `ApiControllers.cs` `SyncController`; `GeneralWorkSync.PushAsync` |
| Plain-language description | Devices can push permit creation and related events without proving who they are. |
| Technical description | Sync validates payload shape/idempotency and writes PostgreSQL permits/events with no session/device credential check. Client-supplied `UserId` is not bound to an authenticated principal. |
| Evidence | `evidence/authorization-review.txt`; `GeneralWorkSync.cs` |
| Reproduction | Lab: POST valid push body without Authorization |
| Preconditions | Database configured |
| Scenario | Attacker inserts false permits or submissions into plant record |
| Business impact | Integrity failure of permit-to-work system of record |
| Mitigations | Structural validation; duplicate event handling; Plant Link readiness for official client |
| Likelihood | High on reachable API |
| Remediation | Require authenticated device/user; bind actor; reject unbound user IDs |
| Owner | Sync engineering |
| Priority | Immediate |
| Complexity | Medium |
| Verification | Unauthenticated push returns 401; authenticated wrong role rejected |
| Related | SEC-CRIT-001, T-03 |
| Auditor note | Domain unit tests prove acceptance rules, not authentication |
| Limitations | Isolation of plant network not verified |

---

## SEC-HIGH-003 — PDF export create and download require no authentication

| Field | Content |
| --- | --- |
| Severity | HIGH |
| Validation status | Confirmed |
| CWE | CWE-306 |
| OWASP | API1; DA3 Sensitive Data Exposure |
| Affected component | Permit PDF export |
| Affected file / lines | `PermitExportsController.cs` entire controller |
| Plain-language description | Permit PDFs can be generated and downloaded without logging in. |
| Technical description | Create and content endpoints check DB/storage availability and export type only. |
| Evidence | `evidence/authorization-review.txt`; positive path traversal controls in `LocalFileStorage` are separate |
| Reproduction | Lab: POST export then GET content by export id |
| Preconditions | DB + file root configured; permit exists |
| Scenario | Bulk harvesting of controlled documents if export IDs/permit IDs obtainable or enumerable |
| Business impact | Disclosure of authorizing/historical permit documents |
| Mitigations | GUID identifiers; storage key regex; FINAL_ARCHIVE blocked |
| Likelihood | Medium–High |
| Remediation | Authenticate; authorize; consider short-lived download tokens |
| Owner | Documents / API |
| Priority | Immediate / near-term |
| Complexity | Low–Medium |
| Verification | 401 without session; authorized user limited to permitted set |
| Related | SEC-HIGH-001 |
| Auditor note | Client requires Plant Link ready; raw HTTP does not |

---

## SEC-MED-001 — Area catalog endpoints lack authentication

| Field | Content |
| --- | --- |
| Severity | MEDIUM |
| Validation status | Confirmed |
| CWE | CWE-306 |
| OWASP | API1/API2 |
| Affected component | `/api/v1/areas` |
| Affected file / lines | `AreasController.cs`; comments acknowledge future `[Authorize]` |
| Description | GET lists areas; POST creates areas without auth |
| Evidence | Controller source; `PermitAuthorization` reserved only |
| Impact | Reference data integrity / reconnaissance |
| Remediation | Enforce read/write policies |
| Owner | API |
| Priority | Near-term |
| Complexity | Low |
| Related | SEC-INFO-003 |

---

## SEC-MED-002 — Session open can enumerate enabled users

| Field | Content |
| --- | --- |
| Severity | MEDIUM |
| Validation status | Confirmed |
| CWE | CWE-200 |
| OWASP | API3 / A01 |
| Affected component | Identity bootstrap choices |
| Affected file / lines | `DirectoryService.OpenWindowsAsync` choices query; `identity.tsx` `loadChoices` |
| Description | Non-unique or empty mapping returns list of enabled users (id, code, display name, job title) |
| Impact | Aids targeted impersonation (with SEC-CRIT-001) and privacy exposure |
| Remediation | Require authenticated admin for directory listing; return opaque challenge instead of full roster |
| Owner | Identity |
| Priority | Near-term |
| Complexity | Medium |

---

## SEC-MED-003 — Client logout does not revoke server session

| Field | Content |
| --- | --- |
| Severity | MEDIUM |
| Validation status | Confirmed |
| CWE | CWE-613 Insufficient Session Expiration |
| OWASP | A07; DA2 |
| Affected component | Session lifecycle |
| Affected file / lines | `identity.tsx` `clearSession`; `UserSession.RevokedAt` never set on logout path found |
| Description | Clearing UI session drops sessionStorage only; bearer remains valid until `ExpiresAt` |
| Impact | Shared tablet / XSS token theft window after perceived logout |
| Remediation | Add logout API that sets `RevokedAt`; call it from client |
| Owner | Identity |
| Priority | Near-term |
| Complexity | Low |

---

## SEC-MED-004 — Tauri Content Security Policy is disabled

| Field | Content |
| --- | --- |
| Severity | MEDIUM |
| Validation status | Confirmed |
| CWE | CWE-1021 / XSS defense gap |
| OWASP | A05 Security Misconfiguration; DA6 |
| Affected component | Tauri security config |
| Affected file / lines | `src-tauri/tauri.conf.json` `"csp": null` |
| Description | CSP is explicitly null, removing a WebView XSS mitigation layer |
| Impact | Increases impact of any future XSS in the React UI toward IPC abuse |
| Mitigations | Capability set limited to `core:default`; no shell plugin |
| Remediation | Define strict CSP appropriate for Vite-built assets |
| Owner | Desktop engineering |
| Priority | Near-term |
| Complexity | Medium |

---

## SEC-MED-005 — Local SQLite and session token lack strong at-rest protection

| Field | Content |
| --- | --- |
| Severity | MEDIUM |
| Validation status | Confirmed (design) |
| CWE | CWE-311 Missing Encryption of Sensitive Data |
| OWASP | DA3; A02 Cryptographic Failures |
| Affected component | Offline store / WebView session |
| Affected file / lines | `store.rs` app_data sqlite; `plantDirectory.ts` sessionStorage |
| Description | Permit drafts and catalogs are plaintext in the user profile DB; bearer token is in WebView sessionStorage |
| Impact | Stolen/shared tablet disclosure; malware under same user |
| Mitigations | AppData location; sessionStorage vs localStorage; offline-first product requirement |
| Remediation | Enforce device encryption; evaluate SQLCipher/DPAPI; prefer OS credential storage for tokens |
| Owner | Desktop + IT endpoint management |
| Priority | Planned (31–90 days) with IT policy immediate |
| Complexity | Medium–High |
| Residual risk | Offline apps always have some device-loss exposure |

---

## SEC-MED-006 — Published API binaries and PDBs committed under `server/publish-linux`

| Field | Content |
| --- | --- |
| Severity | MEDIUM |
| Validation status | Confirmed |
| CWE | CWE-540 / supply-chain hygiene |
| OWASP | A08 Software and Data Integrity Failures |
| Affected component | Repository artifacts |
| Affected file / lines | `server/publish-linux/**` (~359 tracked paths) |
| Description | Built DLLs/PDBs are stored in source control, enlarging attack surface for reverse engineering and accidental stale-deploy use |
| Impact | Symbol leakage; confusion between source and deployed bits |
| Remediation | Remove from git; publish via CI artifacts; add to `.gitignore` |
| Owner | Platform / DevOps |
| Priority | Near-term |
| Complexity | Low |

---

## SEC-MED-007 — API host does not enforce HTTPS in application code

| Field | Content |
| --- | --- |
| Severity | MEDIUM |
| Validation status | Confirmed (code); TLS termination Unable to verify |
| CWE | CWE-319 |
| OWASP | DA7; A02 |
| Affected component | `PermitControl.Api` hosting |
| Affected file / lines | `Program.cs` (no HTTPS redirection/HSTS); `launchSettings.json` HTTP profile |
| Description | Application relies on external HTTPS for Plant Link; repo default run profile is HTTP localhost |
| Impact | Misdeployment could expose bearer tokens/PINs on the wire |
| Remediation | Document required TLS termination; add HTTPS redirection in non-dev; monitor |
| Owner | Infrastructure + API |
| Priority | Near-term |
| Complexity | Low (app) / Medium (infra) |

---

## SEC-LOW-001 — npm audit moderate findings limited to lint toolchain

| Field | Content |
| --- | --- |
| Severity | LOW |
| Validation status | Likely (runtime impact limited) |
| CWE | CWE-1035 / dependency |
| OWASP | A06 Vulnerable Components; DA9 |
| Component | `minimatch` via `eslint` / `typescript-eslint` |
| Evidence | `evidence/dependency-audit-npm.txt` (GHSA-g3hv-75wg-m249) |
| Description | Moderate DoS advisory in developer dependency chain |
| Remediation | Upgrade eslint stack when compatible; do not force-break blindly |
| Owner | Frontend tooling |
| Priority | Planned |
| Complexity | Low |

---

## SEC-HIGH-004 — Transitive `System.Security.Cryptography.Pkcs` 8.0.1 advisories

| Field | Content |
| --- | --- |
| Severity | HIGH (advisory severity); **validation status Potential** for exploitability in this app |
| Validation status | Potential |
| CWE | Vendor advisories GHSA-846f-f764-76mx / GHSA-2fmv-rv2c-59x7 |
| OWASP | A06; DA9 |
| Component | Transitive via Infrastructure / PDFsharp graph |
| Evidence | `evidence/dependency-audit-dotnet.txt` |
| Description | `dotnet list package --vulnerable` reports High/Moderate advisories on Pkcs 8.0.1 |
| Business impact | Depends on vulnerable code path reachability (PDF signing/CMS). Not confirmed used for attacker-controlled CMS parsing. |
| Remediation | Upgrade dependency graph to fixed versions; re-scan; analyze PDFsharp usage |
| Owner | Server dependencies |
| Priority | Near-term investigation |
| Complexity | Medium |
| Auditor note | Advisory ≠ confirmed exploitable vulnerability in Permit Control without reachability analysis |

---

## SEC-LOW-002 — `AllowedHosts` is wildcard

| Field | Content |
| --- | --- |
| Severity | LOW |
| Validation status | Confirmed |
| CWE | CWE-16 |
| OWASP | A05 |
| File | `appsettings.json` `AllowedHosts: *` |
| Remediation | Restrict to plant hostnames when hosting model allows |
| Owner | API |
| Priority | Planned |
| Complexity | Low |

---

## SEC-LOW-003 — No HTTP-layer rate limiting for authentication endpoints

| Field | Content |
| --- | --- |
| Severity | LOW |
| Validation status | Confirmed |
| CWE | CWE-307 |
| OWASP | A07 |
| Description | PIN lockout exists in domain policy, but ASP.NET rate limiting is not configured; session-open enumeration not rate-limited |
| Remediation | Add rate limits / reverse-proxy controls on identity routes |
| Owner | API / infra |
| Priority | Planned |
| Complexity | Low–Medium |

---

## SEC-LOW-004 — No CI/CD security scanning workflows in repository

| Field | Content |
| --- | --- |
| Severity | LOW |
| Validation status | Confirmed |
| CWE | process gap |
| OWASP | SSDF / A08 |
| Description | No GitHub Actions/Azure pipeline definitions found for tests, audit, or secret scan |
| Remediation | Add gated pipelines for test + dependency + secret scanning |
| Owner | DevOps |
| Priority | Planned |
| Complexity | Medium |

---

## SEC-LOW-005 — Windows domain matching treats null/empty domain as match

| Field | Content |
| --- | --- |
| Severity | LOW |
| Validation status | Confirmed |
| CWE | CWE-287 |
| File | `Capabilities.cs` `WindowsAccounts.DomainMatches` |
| Description | If request domain is null, or stored domain is empty, domain check passes |
| Impact | Broadens mapping opportunities; interacts with SEC-CRIT-001 |
| Remediation | Require explicit domain binding for auto-map; reject ambiguous accounts |
| Owner | Identity |
| Priority | Near-term with SEC-CRIT-001 |
| Complexity | Low |

---

## SEC-INFO-001 — Directory seed includes identifiable employee names and usernames

| Field | Content |
| --- | --- |
| Severity | INFORMATIONAL |
| Validation status | Confirmed |
| File | `DirectorySeed.cs` |
| Description | Seed data embeds real-looking personnel identifiers useful for targeting if DB seeded from this source |
| Remediation | Use synthetic seeds for non-production; control production directory separately |
| Owner | Product / HR coordination |
| Priority | Management decision |

---

## SEC-INFO-002 — Security-relevant documentation drift

| Field | Content |
| --- | --- |
| Severity | INFORMATIONAL |
| Validation status | Confirmed |
| Description | Root README is Vite template; `docs/SYNC.md` still states push returns 501 while code implements push |
| Remediation | Update docs to match enforcement reality |
| Owner | Engineering docs |
| Priority | Planned |

---

## SEC-INFO-003 — ASP.NET authorization policies reserved but not applied

| Field | Content |
| --- | --- |
| Severity | INFORMATIONAL |
| Validation status | Confirmed |
| File | `PermitAuthorization.cs`; comments on `AreasController` |
| Description | Policy names exist without `AddAuthorization` / `[Authorize]` wiring |
| Remediation | Implement framework authn/z or document intentional custom model and close endpoint gaps |
| Related | SEC-MED-001, SEC-HIGH-* |

---

## SEC-INFO-004 — `cargo-audit` unavailable during assessment

| Field | Content |
| --- | --- |
| Severity | INFORMATIONAL |
| Validation status | Confirmed |
| Evidence | `evidence/dependency-audit-rust.txt` |
| Remediation | Install cargo-audit in controlled toolchain; scan `Cargo.lock` in CI |

---

## SEC-INFO-005 — Formal SBOM not generated

| Field | Content |
| --- | --- |
| Severity | INFORMATIONAL |
| Validation status | Confirmed |
| Evidence | `evidence/sbom-summary.txt` |
| Remediation | Generate CycloneDX for npm, NuGet, and crates on release cadence |
