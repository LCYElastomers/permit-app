# Threat Model — LCY Permit Control

| Field | Value |
| --- | --- |
| Assessment date | 2026-11-11 |
| Branch / commit | `main` / `fd3909a1cb484d4f4f41dfda5024b64ecf457f11` |
| Method | Architecture review + STRIDE-style scenarios grounded in implemented code |
| Status | Repository-based; not a live red-team exercise |

## Assets

| Asset | Why valuable |
| --- | --- |
| Authoritative permits in PostgreSQL | Safety and work authorization record |
| Local SQLite drafts / outbox | Field work continuity; may contain incomplete or pending safety data |
| PDF exports | Controlled document representations of permit status |
| User directory and roles | Privilege assignment for plant work |
| PIN hashes / session hashes | Authentication material |
| Plant area / catalog configuration | Integrity of selectable work locations and form rules |
| Windows workstation / tablet | Host for offline data and WebView session |

## Trust boundaries

1. **Operator ↔ Tauri WebView UI** — untrusted input; UI role gates are not enforcement.
2. **WebView ↔ Rust commands** — IPC allowlist (`capabilities/default.json` + custom commands).
3. **Desktop app ↔ Plant Link API** — network boundary; intended HTTPS to `permit-control.local`.
4. **API ↔ PostgreSQL / file root** — server secrets and least privilege (deployment not verified).
5. **Online sync ↔ offline store** — outbox acknowledgement must not invent plant authority.
6. **Mapped Windows identity claim ↔ API** — currently a **weak boundary** because identity is client-asserted.

## Entry points

- Tauri UI forms, pickers, PIN entry
- Tauri commands (`current_windows_account`, SQLite commands, `open_permit_pdf`)
- HTTP API controllers under `/api/v1/*`
- Local SQLite file on disk
- Server export filesystem under `PERMIT_FILE_ROOT`
- Seed/admin configuration and published binaries in repo

## Privileged operations

- Issue/authorize/accept/activate/suspend/close permits
- User create/disable/role change / PIN reset
- Catalog and form publish
- Sync push creating plant permits
- PDF generation and download
- Area creation

## Realistic threat actors

Unauthenticated plant-LAN user; authenticated operator exceeding role; shared-tablet peer; malware under interactive user; stolen Getac; attacker with repo access; compromised dependency; misconfigured API host; insider with DB access.

## STRIDE threat register

| ID | Asset / function | Attack scenario | Existing control | Evidence | Likelihood | Business impact | Risk | Treatment | Verification |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| T-01 | API sessions | Attacker POSTs a known Windows username to `/identity/sessions` and receives a bearer token without PIN | Unique mapping gate only; no cryptographic Windows proof | `DirectoryService.OpenWindowsAsync`; `IdentityController` | High if API reachable | Account takeover, including seeded Super Admin | Critical | Require proof-of-possession of Windows identity or always require PIN; prefer IWA/Entra | Confirmed in code |
| T-02 | Permit confidentiality | Unauthenticated `GET /permits` lists plant permits | Database must be configured; no authz | `PermitLifecycleController`, `ListPermitsAsync` | High if API reachable | Disclosure of work/safety plans | High | Require session + least privilege | Confirmed |
| T-03 | Permit integrity | Unauthenticated `POST /sync/push` creates/submits/revises permits | Validation/idempotency only | `SyncController`, `GeneralWorkSync` | High if API reachable | False plant record / unsafe authorization basis | High | Authenticate and authorize device/user; bind actor | Confirmed |
| T-04 | Controlled documents | Unauthenticated PDF create/download | Export-type checks; storage-key regex | `PermitExportsController`, `LocalFileStorage` | Medium-High | Leak of permit documents | High | Require authz; short-lived download auth | Confirmed |
| T-05 | Area catalog | Unauthenticated area create | Name/id validation | `AreasController` | Medium | Reference-data integrity loss | Medium | Require admin authz | Confirmed |
| T-06 | User privacy | Empty/unmapped open returns enabled user directory choices | Enabled-only filter | `OpenWindowsAsync` choices query | Medium | User enumeration / targeting | Medium | Limit disclosure; require authenticated admin for directory listing | Confirmed |
| T-07 | Session lifecycle | User clears UI session; server token remains valid until expiry | 12h expiry; hash at rest | `clearSession` client-only; `RevokedAt` unused on logout | Medium | Stolen token reuse after “logout” | Medium | Server revoke on logout; idle timeout | Confirmed |
| T-08 | WebView XSS → native | Injected script calls Tauri commands | CSP null; capability `core:default`; custom commands still exposed to WebView | `tauri.conf.json` CSP; `lib.rs` handlers | Medium | Local data tampering / PDF write | Medium | Set strict CSP; minimize commands; validate all IPC | Confirmed config |
| T-09 | Stolen tablet | Copy `%APPDATA%` SQLite | Windows profile ACLs only; no DB encryption observed | `store.rs` path + open | Medium | Offline draft disclosure | Medium | Full-disk encryption policy; SQLCipher/DPAPI evaluation | Code + design |
| T-10 | Supply chain | Vulnerable transitive package or committed publish binaries | Lockfiles present; no CI audit gate | npm/dotnet audit; `publish-linux` | Medium | Build/runtime compromise | Medium | Pin/upgrade; stop committing publish output; CI audits | Partial |
| T-11 | Spoofing (S) | Client spoofs Windows account fields | See T-01 | See T-01 | High | See T-01 | Critical | See T-01 | Confirmed |
| T-12 | Tampering (T) | Mutate outbox/SQLite to push false events | Sync validation; server acceptance rules | Domain tests + `GeneralWorkAcceptance` | Medium | Bad plant data if push unauthenticated (T-03) | High combined with T-03 | Authn on push + server actor binding | Confirmed |
| T-13 | Repudiation (R) | Unauthenticated actions leave no user attribution | Credential/admin audits exist for authenticated paths | Logging review | High for open endpoints | Weak investigation trail | Medium | Authn + audit every privileged API | Confirmed |
| T-14 | Information disclosure (I) | Error handler leakage | Generic client errors | `Program.cs` exception handler | Low | Limited | Low | Keep; add security logging | Pass with observation |
| T-15 | Denial of service (D) | PIN brute force / oversized sync | Domain lockout; no HTTP rate limit; assessment did not stress-test | `PinPolicy` | Medium | Lockouts / API strain | Low-Medium | API rate limits; WAF/reverse proxy | Partial |
| T-16 | Elevation (E) | Role change without PIN fails; create user without PIN may succeed for admin session | PIN on some admin ops; not all | `DirectoryService` create vs set roles | Medium given T-01 | Privilege expansion | High with T-01 | PIN step-up for all admin mutations; fix T-01 | Confirmed |

## Human approval points

PIN re-entry is required for many safety transitions (authorize, accept, activate, suspend, closeout, sensitive admin PIN ops). Offline draft save intentionally does **not** verify a PIN.

## External / local dependencies

- Windows account environment variables via Tauri
- PostgreSQL connectivity
- Server filesystem
- WebView2 / OS PDF handler (`open` crate)
- npm, crates.io, NuGet ecosystems
