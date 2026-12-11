# Architecture Inventory

Repository: permit-app  
Application: LCY Permit Control  
Assessment Date: 2026-11-11  
Branch: main  
Commit: fd3909a1cb484d4f4f41dfda5024b64ecf457f11  

This inventory supports `APPLICATION-ARCHITECTURE-OVERVIEW.md` with standardized component detail. It remains high level and does not enumerate every source file.

## Component Inventory

| ID | Component | Type | Technology | Purpose | Runs On | Data Store | Communicates With | Status |
|----|-----------|------|------------|---------|---------|------------|-------------------|--------|
| ARCH-001 | LCY Permit Control Desktop App | Desktop client | Tauri 2 + React 19 + TypeScript + Vite + Rust | Primary operator interface and offline working system | Windows tablets/desktops | Local SQLite; sessionStorage | Permit Control API; OS account env | Confirmed |
| ARCH-002 | React UI Shell and Screens | Presentation | React/TypeScript | Navigation, forms, operational lists, admin UI, Plant Link status | Tauri WebView | Uses services only | Native invoke layer; API client | Confirmed |
| ARCH-003 | Client Application Services | Business/integration logic | TypeScript services | Identity bootstrap, Plant Link monitor, sync coordination, draft/push, PDF request helpers | Client WebView | Reads/writes via invoke and REST | ARCH-002, ARCH-004, ARCH-006 | Confirmed |
| ARCH-004 | Tauri Native / Rust Store | Native data access | Rust, rusqlite, Tauri commands | Own SQLite lifecycle, migrations, local commands, Windows account read | Client process | `permit-control.sqlite` | ARCH-002/003; filesystem app-data | Confirmed |
| ARCH-005 | Local SQLite Working Database | Data store | SQLite | Durable drafts, events, outbox, sync state, cached catalogs | Client device | File DB | ARCH-004 only | Confirmed |
| ARCH-006 | Permit Control API | Backend API | ASP.NET Core (.NET 9) | Health/ready, identity, users, admin, areas, lifecycle, sync push, PDF export | API host process | PostgreSQL; file root | Desktop clients; DB; files | Confirmed |
| ARCH-007 | PermitControl.Domain | Domain library | C# /.NET 9 | Entities, classifications, safety transitions, PIN policy, capabilities | API process | None directly | Used by Infrastructure/API | Confirmed |
| ARCH-008 | PermitControl.Application | Application contracts | C# /.NET 9 | Request/response contracts and ports (storage, DB availability, sync interfaces) | API process | None directly | API + Infrastructure | Confirmed |
| ARCH-009 | PermitControl.Infrastructure | Infrastructure | C# / EF Core / Npgsql / PDFsharp | Persistence, directory/admin services, sync, PDF render/export, file storage | API process | PostgreSQL; filesystem | Domain/Application; DB; files | Confirmed |
| ARCH-010 | PostgreSQL Plant Database | Central database | PostgreSQL | Authoritative plant permits, identity, catalogs, export metadata | Database server (External host) | PostgreSQL | ARCH-006/009 only | Confirmed tech / External host |
| ARCH-011 | Server File Storage | File store | Local filesystem abstraction | PDF bytes and intended attachment bytes | API host path | Files under configured root | PDF export / future uploads | Confirmed / Partial attachments |
| ARCH-012 | Plant Link Connectivity Monitor | Background client process | TypeScript timer/probe | Probe health then readiness; publish Plant Link state | Client | Sync/contact timestamps in SQLite | ARCH-006 health endpoints | Confirmed |
| ARCH-013 | Sync Coordinator + Outbox Push | Synchronization | TypeScript + API sync push | Refresh catalogs and push pending local events when READY | Client (+ server accept) | SQLite outbox; PostgreSQL on accept | ARCH-005, ARCH-006, ARCH-010 | Confirmed |
| ARCH-014 | Identity and PIN Directory | Identity subsystem | ASP.NET + Argon2id + sessions | Map Windows account, issue bearer sessions, verify PINs, roles/qualifications | API + client UX | PostgreSQL users/credentials/sessions; client sessionStorage token | Desktop app; Windows account hint | Confirmed |
| ARCH-015 | PDF Export Pipeline | Document generation | PDFsharp + file storage + export tables | Generate printable permit PDFs from plant data | API host | PostgreSQL metadata + filesystem bytes | Connected desktop client | Confirmed |
| ARCH-016 | Sample/Mock Presentation Data | Transitional UI data | TypeScript mock module | Station samples and some incomplete reference screens | Client memory | None durable | Selected screens/store | Confirmed |
| ARCH-017 | Developer Tooling Surface | Dev support | Vite port 3000; Swagger in Development; local API 5080 | Local development and API exploration | Developer workstation | Local config | Local API/UI | Confirmed |
| ARCH-018 | Internal CA Material (deployment folder) | Trust artifact | Certificate file present | Appears related to internal TLS trust for plant endpoint | Distribution/ops (External use) | File in repo `deployment/` | Client trust stores (External) | External / Not fully verifiable |

## External Dependency Inventory

| ID | System | Purpose | Direction | Protocol | Required | Status |
|----|--------|---------|-----------|----------|----------|--------|
| EXT-001 | Permit Control API hostname (`https://permit-control.local` default) | Plant connectivity target | Client → API | HTTPS REST | Conditional | Confirmed |
| EXT-002 | PostgreSQL server | Authoritative data | API → DB | SQL/Npgsql | Critical for plant mode | Confirmed |
| EXT-003 | API host filesystem / storage root | Binary document storage | API ↔ files | Local FS APIs | Important for PDF | Confirmed |
| EXT-004 | Windows signed-in account | Identity mapping hint | OS → client | Environment variables | Partial | Confirmed |
| EXT-005 | DNS / internal name resolution | Resolve plant API host | Client → DNS | DNS | Important for connected mode | External |
| EXT-006 | TLS / certificate infrastructure | Encrypt and trust plant HTTPS | Client ↔ API | TLS | Important for connected mode | External |
| EXT-007 | Microsoft Entra ID | Future auth provider | N/A today | OIDC/OAuth (future) | No today | Documented future |
| EXT-008 | Email/SMS gateways | Notification delivery | Not active | N/A | No | Preferences only |
| EXT-009 | Active Directory LDAP/API | Directory protocol services | Not implemented | N/A | No | Not demonstrated |

## Data Store Inventory

| ID | Data Store | Technology | Scope | Persistence | Purpose | Status |
|----|------------|------------|-------|-------------|---------|--------|
| DATA-001 | `permit-control.sqlite` | SQLite | Per device | Persistent | Offline working store and outbox | Confirmed |
| DATA-002 | PostgreSQL `permit_control` (configurable name) | PostgreSQL | Plant shared | Persistent | Authoritative plant record | Confirmed |
| DATA-003 | Server file root | Filesystem | API host | Persistent | PDF/export and intended attachments | Confirmed / Partial |
| DATA-004 | WebView `sessionStorage` token | Browser storage API | Per UI session | Temporary | Bearer session token | Confirmed |
| DATA-005 | In-memory mock permits/templates | TypeScript module | Client process | Temporary | Non-authoritative samples | Confirmed |
| DATA-006 | Application/config settings | JSON + environment | Deployed environments | Persistent config | DB/API/file settings | Confirmed |
| DATA-007 | Client native logs | Tauri log plugin | Client device | Unknown retention | Operational diagnostics | Confirmed existence / Unknown path |
| DATA-008 | API application logs | ASP.NET logging | API host | Unknown retention | Operational diagnostics | Confirmed existence / External sink |

## Communication Inventory

| ID | Source | Destination | Purpose | Protocol | Encrypted | Required | Status |
|----|--------|-------------|---------|----------|-----------|----------|--------|
| COM-001 | React UI | Rust/Tauri commands | Local persistence and account read | Local IPC | N/A | Yes for durable local mode | Confirmed |
| COM-002 | Rust store | SQLite file | Read/write working data | SQL | N/A | Yes for durable local mode | Confirmed |
| COM-003 | Desktop app | API `/api/v1/health` and `/health/ready` | Plant Link determination | HTTPS/HTTP JSON | Yes expected in prod | Conditional | Confirmed |
| COM-004 | Desktop app | API identity endpoints | Session bootstrap/confirm/PIN | HTTPS JSON + Bearer | Yes expected in prod | Conditional | Confirmed |
| COM-005 | Desktop app | API sync push | Submit queued permit events | HTTPS JSON | Yes expected in prod | Conditional | Confirmed |
| COM-006 | Desktop app | API permits/admin/areas/exports | Connected operations | HTTPS JSON | Yes expected in prod | Conditional | Confirmed |
| COM-007 | API | PostgreSQL | Persistence and readiness | Npgsql/SQL | Unknown | Critical for ready API | Confirmed |
| COM-008 | API | File storage root | Write/read PDF bytes | Filesystem | N/A | Conditional | Confirmed |
| COM-009 | Developer UI | Vite/API localhost | Development only | HTTP | No | No | Confirmed |

## Background Process Inventory

| ID | Process | Trigger | Purpose | Input | Output | Dependencies | Status |
|----|---------|---------|---------|-------|--------|--------------|--------|
| BG-001 | Plant Link monitor | Start/timer/manual/foreground | Determine API readiness | Health/ready responses | Plant Link snapshot | API reachability | Confirmed |
| BG-002 | SyncCoordinator cycle | READY / outbox / sync-now | Catalog refresh + outbox push | Local outbox; API | Updated SQLite; plant accepts | Plant Link READY; API; DB | Confirmed |
| BG-003 | On-demand PDF generation | Client export request | Create permit PDF | Permit id / export type | File + metadata | API, DB, file root | Confirmed |
| BG-004 | Server scheduled worker | N/A | N/A | N/A | N/A | N/A | Not Applicable |
| BG-005 | Email/SMS dispatcher | N/A | N/A | Preference data only | None sent from UI | N/A | Not Applicable (not implemented) |

## Deployment Artifact Inventory

| ID | Artifact | Produced By | Contents | Target Environment | Status |
|----|----------|-------------|----------|---------------------|--------|
| DEP-001 | Vite UI build output (`build/`) | `npm run build` | Static frontend bundle consumed by Tauri | Packaged into desktop app | Confirmed |
| DEP-002 | Tauri application bundle/installer | `npm run tauri` / Tauri CLI | LCY Permit Control desktop app (v0.1.0 in tauri.conf) | Windows client devices | Confirmed packaging intent; External distribution process |
| DEP-003 | `PermitControl.Api` publish output | `dotnet publish` | ASP.NET Core API binaries (Linux publish folder present) | API host | Confirmed artifact presence; External hosting model |
| DEP-004 | EF Core migrations / SQL scripts | Source under `server/` | Schema evolution for PostgreSQL | Database deployment process | Confirmed scripts; External apply process |
| DEP-005 | Domain unit test assemblies | `dotnet test` | Non-DB domain tests | CI/dev machines | Confirmed |
| DEP-006 | Frontend unit tests | `npm test` / Vitest | Client logic tests | CI/dev machines | Confirmed |
| DEP-007 | Internal CA certificate file | Stored under `deployment/` | Trust material candidate | Device/trust stores (External) | Present; operational use External |

## Version Snapshot (Repository Evidence)

| Area | Evidence | Value |
|------|----------|-------|
| npm package name/version | `package.json` | `permit-app` / `0.0.0` |
| Tauri product name/version | `src-tauri/tauri.conf.json` | LCY Permit Control / `0.1.0` |
| Bundle identifier | `src-tauri/tauri.conf.json` | `com.lcygroup.permitcontrol` |
| React | `package.json` | ^19.3.1 |
| Tauri JS/CLI | `package.json` | ^2.12.4 |
| Tauri Rust crate | `src-tauri/Cargo.toml` | 2.12.5 |
| API target framework | `PermitControl.Api.csproj` | net9.0 |
| EF Core / Npgsql | Infrastructure csproj | 9.0.16 / 9.0.4 |
| Argon2 library | Domain csproj | Isopoh.Cryptography.Argon2 2.0.0 |
| PDFsharp | Infrastructure csproj | 6.2.1 |

## Inventory Notes

1. Documentation under `docs/` is useful but not always current relative to implementation. Inventory prioritizes code, manifests, and configuration. Example: older architecture notes stating sync push is unimplemented are superseded by the current sync push controller and client push services; sync **pull** remains unimplemented.
2. Some UI lists still include station-sample/mock data alongside plant records. Treat mock data as non-authoritative presentation residue.
3. Production infrastructure (hosts, certificates in use, backups, monitoring sinks, installer distribution) is outside repository verification scope.
