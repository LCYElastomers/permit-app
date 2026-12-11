# Repository Inventory

| Field | Value |
| --- | --- |
| Assessment date | 2026-11-11 |
| Repository path | `C:\Cursor Projects\LCY Apps\permit-app` |
| Repository / package name | `permit-app` |
| Application name | LCY Permit Control |
| Branch | `main` |
| Commit | `fd3909a1cb484d4f4f41dfda5024b64ecf457f11` |
| Working tree | Dirty at assessment time (local modifications present) |
| Evidence | `git rev-parse`, `git status`, package manifests, `docs/ARCHITECTURE.md` compared with source |

## System description

Permit Control is an **offline-first, installed Tauri desktop application** used for plant permit-to-work workflows on Getac rugged tablets (including portrait) and desktop leadership screens. Operators prepare General Work and related permits locally in SQLite. When Plant Link (`https://permit-control.local`) is verified ready, the client synchronizes with an **ASP.NET Core API** that stores the authoritative plant record in **PostgreSQL** and can generate PDF exports on the server filesystem.

The root `README.md` is still a Vite template and is **not** an accurate product description. Product behavior is documented primarily in `docs/ARCHITECTURE.md`, `docs/SYNC.md`, `docs/DESIGN.md`, and the implementation under `src/`, `src-tauri/`, and `server/`. Some documentation still understates implemented sync/PDF features relative to current code.

## Primary users and roles

| Actor | Purpose |
| --- | --- |
| Field operators / requesters | Draft, submit, and work against permits on tablets |
| Permit authorizers / supervisors | Authorize, suspend, closeout, readiness corrections |
| Safety / closed-permit reviewers | Review and safety-related actions |
| Administrators / super administrators | User directory, catalogs, form configuration |
| Plant Link API service account / host | Serves PostgreSQL-backed plant record (deployment outside this review) |

Roles are modeled as `AppRole` values (for example `SUPER_ADMIN`, `ADMIN`, `REQUESTER`, `PERMIT_AUTHORIZER`, `SHIFT_SUPERVISOR`, `CRAFT_RECEIVER`, `SAFETY`, `VIEWER`, `CLOSED_PERMIT_REVIEWER`) with capability helpers in `server/PermitControl.Domain/Capabilities.cs`.

## Significant components

| Component | Version / stack | Purpose | Security relevance | Evidence source |
| --- | --- | --- | --- | --- |
| React UI | React 19.3.x, TypeScript, Vite 8 | Desktop WebView UI | XSS surface, sessionStorage token, role-gated UI | `package.json`, `src/` |
| Tauri 2 shell | tauri 2.12.x, identifier `com.lcygroup.permitcontrol` | Native host, SQLite, Windows account read, PDF open | IPC bridge, CSP, local file/DB exposure | `src-tauri/tauri.conf.json`, `src-tauri/src/lib.rs` |
| Local SQLite | rusqlite 0.32 bundled | Offline working store | At-rest confidentiality, tampering, injection | `src-tauri/src/store.rs` |
| PermitControl.Api | ASP.NET Core / .NET 9 | Plant Link HTTP API | Authn/z, CORS, Swagger, error handling | `server/PermitControl.Api/` |
| PermitControl.Domain | .NET 9 class library | PIN policy, lifecycle rules, sync acceptance | Authorization logic correctness | `server/PermitControl.Domain/` |
| PermitControl.Infrastructure | EF Core 9, Npgsql, PDFsharp, Argon2 | Persistence, sync, PDF, directory | SQL, file storage, crypto | `server/PermitControl.Infrastructure/` |
| PostgreSQL | External (configured via env) | Authoritative plant DB | Credentials, network exposure | `.env.example`, `DependencyInjection.cs` |
| Local file storage | `PERMIT_FILE_ROOT` | PDF/export bytes | Path traversal (mitigated in code), access control | `LocalFileStorage.cs` |
| Vitest / xUnit / cargo test | vitest 5, xUnit domain tests, Rust tests | Automated verification | Quality evidence, not security proof | `tests/`, `Domain.Tests`, `src-tauri` |
| publish-linux | Prebuilt API output | Packaged server binaries | Supply-chain / symbol leakage | `server/publish-linux/` |

## Languages, package managers, and build tools

- TypeScript / React — `npm` / `package-lock.json`
- Rust — `cargo` / `Cargo.lock`
- C# / .NET 9 — NuGet via SDK-style projects
- SQL — SQLite migrations under `src-tauri/src/migrations/`; PostgreSQL scripts/migrations under `server/`
- Build: `npm run build`, `tauri`, `dotnet build/test`
- No Dockerfile, Kubernetes, Terraform, or CI workflow files were found in-repo

## Authentication and authorization (as implemented)

- Intended model: Windows account mapping plus Permit Control PIN; future Entra ID noted in architecture docs but not implemented.
- API session: opaque bearer token; server stores hash; 12-hour expiry.
- Many mutating lifecycle/admin operations require session + role + PIN.
- Several high-impact endpoints do **not** require a session (see findings).

## Integrations and APIs

- Plant Link base URL default: `https://permit-control.local` (`VITE_PERMIT_API_URL` override)
- Health: `GET /api/v1/health`, `GET /api/v1/health/ready`
- Identity, users, administration, permits lifecycle, sync push, areas, PDF exports
- External internet connectivity is intentionally **not** used as a sync signal

## Data handled (practical)

Operational permit content, plant area catalogs, user directory attributes (names, Windows usernames, job titles, contact preferences), PIN credential metadata/hashes, session hashes, PDF exports, local outbox events, audit-ish credential and admin events. No payment card processing observed.

## Tests and security tooling present

| Tooling | Present? | Notes |
| --- | --- | --- |
| Frontend unit tests | Yes | Vitest under `tests/` |
| Domain unit tests | Yes | `PermitControl.Domain.Tests` |
| Rust store tests | Yes | `src-tauri` |
| ESLint | Yes | Failing on current tree (quality) |
| npm audit | Available | Ran; moderate devDependency findings |
| dotnet vulnerable package list | Available | Ran; transitive Pkcs advisories |
| cargo-audit | Not installed | Documented recommendation only |
| CI security scanners / SBOM | Not found | No workflows |
| New security unit tests | Added | `tests/security/*.test.ts` |

## Documentation related to security / operations

- `docs/ARCHITECTURE.md`, `docs/SYNC.md`, `docs/DATA-MODEL.md`, `docs/DESIGN.md`, `docs/PERMIT-MODULES.md`
- `.cursor/rules/desktop-architecture.mdc` (offline-first / Plant Link rules)
- No dedicated incident-response or backup runbook found in-repo
