# Application Architecture Overview

# Architecture Summary

Application: LCY Permit Control  
Repository: permit-app  
Application Type: Desktop installed application; offline-first client/server hybrid; tablet-capable operational application; API/service (plant backend)  
Primary Business Purpose: Create, review, authorize, activate, suspend, and close plant permit-to-work records for field and leadership users  
Primary Users: Field operators on rugged Windows tablets; shift supervisors / permit authorizers; safety and craft receivers; administrators; leadership viewers  
Primary Interface: Installed Tauri desktop shell (React UI) with desktop and field/tablet compositions  
Primary Runtime: Windows desktop client (Tauri/WebView); ASP.NET Core (.NET 9) API process for plant synchronization  
Primary Framework: React 19 + TypeScript + Vite (UI); Tauri 2 / Rust (native shell and local store); ASP.NET Core (API)  
Primary Database: PostgreSQL (authoritative plant record)  
Local Storage: SQLite file `permit-control.sqlite` in the Windows app-data directory; in-session browser `sessionStorage` for the API bearer token  
Authentication: Windows signed-in account mapping to a Permit Control user directory, plus application PIN for sensitive actions; opaque bearer session tokens  
Primary Hosting/Execution Location: Client runs on installed Windows workstations/tablets; API and PostgreSQL are expected on internal plant infrastructure resolving `https://permit-control.local` (**EXTERNAL / NOT VERIFIABLE** for exact hosts)  
Major External Systems: PostgreSQL; Windows account environment on the client; local plant API hostname; server filesystem for generated PDF/attachment bytes  
Offline Capability: Yes (primary field workflows save locally; Plant Link sync is conditional)  
Primary Network Dependencies: Reachability of the Permit Control API at the configured plant host (default `https://permit-control.local`); PostgreSQL for API readiness and plant-record operations  
Deployment Method: Tauri packaged desktop application; ASP.NET Core API publish artifact (repository includes a Linux publish output). Exact production installer/service packaging is **EXTERNAL / NOT VERIFIABLE**.  
Background Processing: Client-side Plant Link health probing and sync coordinator cycles; no dedicated server background worker or scheduler identified in the repository  
Major Data Inputs: Permit draft content, hazard/control/PPE selections, area catalog, user/PIN/session actions, lifecycle actions (submit, authorize, accept, activate, suspend, close)  
Major Data Outputs: Local SQLite permits/events/outbox; plant PostgreSQL permit records and events; generated PDF export metadata and files; UI operational lists and status  
Primary Availability Dependencies: Local SQLite for offline operation; Plant Link API + PostgreSQL for identity, plant lists, sync push, administration, and PDF generation  
Architecture Confidence: MEDIUM  
Repository Branch: main  
Repository Commit: fd3909a1cb484d4f4f41dfda5024b64ecf457f11  
Assessment Date: 2026-11-11  

## Executive Summary

LCY Permit Control is a plant permit-to-work application used to prepare and manage work permits such as General Work and related specialty classifications. Operators and supervisors use it to draft permits, capture hazards and controls, submit work for review, authorize and activate permits, hold suspended work, and administer users and reference catalogs. Field use is designed around rugged Windows tablets (including portrait layouts), while leadership and administration use the same installed application in a denser desktop layout.

This is not a browser-hosted business application as the primary operating model. The user-facing product is an installed desktop application built with Tauri: a React user interface inside a native Windows shell, with a Rust layer that owns the local SQLite working database. A separate ASP.NET Core API provides the plant record, identity sessions, administration, PDF generation, and synchronization endpoints. The desktop application remains usable for local draft work when the API is unreachable.

Primary processing for day-to-day field entry occurs on the client device. Local saves write to SQLite first and do not wait for the network. When the application verifies that the plant API is healthy and ready (“Plant Link READY”), it can refresh reference data, open identity sessions, push pending local create/submit events, load plant permit lists, and request PDF exports. Authoritative plant records are intended to reside in PostgreSQL behind the API. Generated PDF bytes and future attachment bytes are intended for a server filesystem root configured for the API.

Users interact only through the installed Permit Control shell. They are not expected to open Swagger, browse to the API hostname for operational work, or depend on general internet connectivity. Internet access is treated as distinct from Plant Link connectivity. The API is expected to be available on an internal name (`https://permit-control.local` by default). Exact production hosts, certificates, reverse proxies, backups, and service management exist outside this repository and require operational confirmation.

## Application Purpose and Scope

### Primary business purpose

**CONFIRMED (inferred from domain language and product naming, supported by workflows in code and docs):** Provide a controlled permit-to-work system for plant operations so work can be scoped, reviewed, authorized, activated, suspended, and closed with durable local and plant records.

### Primary users

**CONFIRMED from role and UI structure:**

- Field requesters / craft users creating and updating drafts on tablets
- Permit authorizers, shift supervisors, craft receivers, and safety roles performing lifecycle actions
- Administrators managing users, roles, qualifications, and catalogs
- Viewers / leadership using Command Center and operational lists

### Major business functions

**CONFIRMED:**

- Create and save General Work (and related permit-type) drafts offline
- Capture hazards, controls, PPE, exclusions, and workflow step state
- Submit permits for review and push create/submit events to the plant API when Plant Link is ready
- Review pending, active, and suspended plant permits
- Authorize, accept, activate, suspend, reauthorize, and close permits through API lifecycle endpoints when connected and authenticated
- Administer users, roles, qualifications, and reference catalogs
- Generate printable PDF representations of synchronized permits
- Maintain a local area catalog cache for New Permit selection

### Important workflows

**CONFIRMED:**

1. New Permit six-step workflow: Scope → Hazards → Controls → Permit Details → Review → Authorization readiness
2. Save Draft to local SQLite (with outbox for later sync)
3. Plant Link probe → sync cycle (area refresh + outbox push)
4. Identity bootstrap from Windows account, with optional user selection + PIN confirmation
5. Lifecycle actions requiring session and, for sensitive actions, PIN
6. PDF export/download when Plant Link is ready

### General information handled

**CONFIRMED at a high level:** permit headers and job descriptions; plant area associations; hazards/controls/PPE; participant/approval attribution; user directory profiles and role assignments; PIN credential metadata (hashes on server, never returned); session tokens; generated PDF metadata and hashes; local sync/outbox state.

### Systems the application supports or interacts with

**CONFIRMED:** Permit Control API; PostgreSQL plant database; local SQLite; Windows signed-in account environment variables; server filesystem for exports/attachments.  
**INFERRED / FUTURE (documented, not fully operationalized):** Microsoft Entra ID as a later `auth_provider`; SMS/email notification delivery (preferences are stored; sending is not performed from the profile screen).

## Architecture at a Glance

Actual layered model:

```text
Field / leadership users on Windows tablets and desktops
        ↓
Presentation / Interface — Tauri shell + React UI
        ↓
Application / Business Logic — React services + domain rules in .NET Domain / API handlers
        ↓
Data / Integration Layer — Tauri IPC to SQLite; HTTPS REST to Permit Control API
        ↓
Database / Files / External Systems — Local SQLite; PostgreSQL; server filesystem; Windows account context
```

### USER / CALLING SYSTEM

- **Purpose:** Human operators and supervisors perform permit work.
- **Technology:** Windows workstation or Getac-class rugged tablet.
- **What enters:** Touch/keyboard actions, PIN entry, form values.
- **What leaves:** Visual permit status, lists, drafts, confirmation messages.

### PRESENTATION / INTERFACE

- **Purpose:** Present operational screens and capture input.
- **Technology:** React 19, TypeScript, Vite-built UI hosted in Tauri WebView.
- **Major components:** Shell navigation, Field Home / Command Center, New Permit, drafts/pending/active/suspended lists, detail/authorization panels, administration/users/profile screens.
- **What enters:** User gestures and form data; device/Plant Link status; local and plant permit records.
- **What leaves:** Invoke commands to the native store; HTTPS API calls through client services.

### APPLICATION / BUSINESS LOGIC

- **Purpose:** Enforce permit workflow, local save rules, sync coordination, identity bootstrap, and server-side lifecycle/safety rules.
- **Technology:** TypeScript services in the client; C# domain and infrastructure services in the API solution.
- **Major components:** SyncCoordinator / Plant Link monitor; local draft/push services; Identity provider; ASP.NET controllers; Domain safety transitions, directory, capabilities, sync services.
- **What enters:** Validated UI actions and API requests.
- **What leaves:** Persisted local changes, sync payloads, authorized plant-record updates, PDF generation requests.

### DATA / INTEGRATION LAYER

- **Purpose:** Isolate persistence and external communication.
- **Technology:** Tauri commands + `rusqlite`; `fetch` REST/JSON client; EF Core + Npgsql; local file storage abstraction.
- **What enters:** Commands/queries and HTTP bodies.
- **What leaves:** SQLite mutations/reads; PostgreSQL transactions; filesystem writes for exports.

### DATABASE / FILES / EXTERNAL SYSTEMS

- **Local SQLite:** Device working store.
- **PostgreSQL:** Authoritative plant record.
- **Server filesystem:** PDF/export and intended attachment bytes.
- **Windows account environment:** Identity hint for session mapping.
- **Plant API DNS/TLS endpoint:** Connectivity boundary for synchronization.

## Logical Architecture Diagram

```mermaid
flowchart TB
  users[Field and leadership users]
  devices[Windows tablets and desktops]
  ui[Tauri desktop app<br/>React UI]
  rust[Rust native layer<br/>Tauri commands]
  sqlite[(Local SQLite<br/>permit-control.sqlite)]
  api[Permit Control API<br/>ASP.NET Core]
  pg[(PostgreSQL<br/>plant record)]
  files[Server filesystem<br/>PDF and attachment bytes]
  winacct[Windows signed-in account<br/>USERNAME / USERDOMAIN]

  users --> devices
  devices --> ui
  ui -->|Local IPC invoke| rust
  rust -->|SQL| sqlite
  ui -->|HTTPS REST JSON<br/>only after Plant Link READY| api
  winacct -->|Account hint| rust
  rust -->|Account to UI| ui
  api -->|EF Core / SQL| pg
  api -->|Local file write/read| files
```

## User Interaction

### How users access the application

**CONFIRMED:** Users launch an installed desktop application titled **LCY Permit Control** (Tauri product). Operational work is performed inside that shell.

### Device / workstation requirements

**CONFIRMED / INFERRED:**

- Windows clients are the demonstrated target (Windows account reading, `%APPDATA%` SQLite path, Getac tablet design notes).
- Field portrait and landscape compositions target rugged tablets; desktop composition targets leadership screens.
- Minimum window sizing is configured in Tauri (approximately 1024×680; default 1440×900).

### Browser requirements

**Not Applicable** as the primary access path. The UI is packaged in the Tauri WebView. Developers may run the Vite UI locally during development; that is not the intended field operating model.

### Installed-client requirements

**CONFIRMED:** Tauri-bundled application with identifier `com.lcygroup.permitcontrol`. Local SQLite must be creatable in the app-data directory for durable offline work.

### Authentication experience

**CONFIRMED:**

1. Application starts and shows local UI without waiting for the API.
2. Background Plant Link probe runs.
3. When Plant Link is READY, the client reads the Windows account and requests an identity session.
4. Unique mapped enabled user → session token issued.
5. Unmapped/ambiguous account → user selection + PIN confirmation.
6. Sensitive lifecycle and administration actions require an active PIN.
7. Bearer token is retained in `sessionStorage` for the UI session.

Offline draft preparation does not verify a PIN against the server.

### Major user roles identifiable from the repository

**CONFIRMED:** `SUPER_ADMIN`, `ADMIN`, `REQUESTER`, `PERMIT_AUTHORIZER`, `SHIFT_SUPERVISOR`, `CRAFT_RECEIVER`, `SAFETY`, `VIEWER`, `CLOSED_PERMIT_REVIEWER`.

### Direct interaction with other systems

**CONFIRMED:** Users do not operate PostgreSQL, Swagger, or the API host as part of normal work. The client talks to the API on their behalf when Plant Link is ready.

### Offline operation

**CONFIRMED:** Yes for local draft creation/update and reading cached areas (after at least one successful catalog sync). Plant identity, plant lists, push acknowledgement, PDF generation, and administration require Plant Link readiness (and usually a valid session).

## Major Application Components

### LCY Permit Control Desktop Application

Purpose: Primary operator interface and offline working system.  
Technology: Tauri 2, React 19, TypeScript, Vite, Rust.  
Runs On: Windows tablet/desktop client.  
Communicates With: Local SQLite via Tauri commands; Permit Control API via HTTPS.  
Data Handled: Permit drafts, local events/outbox, cached areas/catalogs, session token, UI state.  
Architecture Status: Confirmed

### React Presentation and Client Services

Purpose: Screens, navigation, Plant Link monitoring, sync coordination, API wrappers, identity UX.  
Technology: React/TypeScript.  
Runs On: Inside the Tauri WebView.  
Communicates With: Native invoke layer; HTTPS API client.  
Data Handled: Forms, lists, Plant Link status, sync progress notices.  
Architecture Status: Confirmed

### Rust / Tauri Native Layer

Purpose: Open and migrate SQLite; expose local persistence and Windows account commands; application logging plugin.  
Technology: Rust, `rusqlite` (bundled SQLite), Tauri.  
Runs On: Client process.  
Communicates With: React via IPC; SQLite file; OS environment for account hint.  
Data Handled: Local database file and command payloads.  
Architecture Status: Confirmed

### Permit Control API (`PermitControl.Api`)

Purpose: Plant-facing HTTP API for health, identity, users, administration, areas, permit lifecycle, sync push, and PDF exports.  
Technology: ASP.NET Core on .NET 9.  
Runs On: Server process (local development on `http://localhost:5080`; production host **EXTERNAL**).  
Communicates With: PostgreSQL; local file storage; desktop clients over HTTPS/HTTP.  
Data Handled: Plant permits, users, sessions, catalogs, export metadata.  
Architecture Status: Confirmed

### Domain and Infrastructure Libraries

Purpose: Business entities, safety transition rules, directory/PIN policy, EF Core persistence, sync, PDF rendering, file storage.  
Technology: .NET class libraries (`PermitControl.Domain`, `.Application`, `.Infrastructure`).  
Runs On: Inside the API process.  
Communicates With: Controllers and PostgreSQL/filesystem.  
Data Handled: Domain models and persistence mappings.  
Architecture Status: Confirmed

### PostgreSQL Plant Database

Purpose: Authoritative plant record for permits, events, users, credentials, sessions, catalogs, exports.  
Technology: PostgreSQL via Npgsql / EF Core.  
Runs On: Database server (**EXTERNAL** location).  
Communicates With: API only (desktop never opens PostgreSQL).  
Data Handled: Plant operational and identity data.  
Architecture Status: Confirmed as technology; External for production instance details

### Local SQLite Working Store

Purpose: Device-local durable working database and sync outbox.  
Technology: SQLite.  
Runs On: Client device app-data directory.  
Communicates With: Rust store only.  
Data Handled: Local permits, events, outbox, sync state, cached reference areas/catalogs.  
Architecture Status: Confirmed

### Server File Storage

Purpose: Store generated PDF bytes and intended attachment bytes outside PostgreSQL.  
Technology: Local filesystem abstraction (`IFileStorage` / `LocalFileStorage`).  
Runs On: API host filesystem path from configuration.  
Communicates With: PDF export service.  
Data Handled: Export files and metadata keys; attachment bytes planned.  
Architecture Status: Confirmed for PDF path skeleton; Partial for attachment upload (not fully wired)

### Sample / Mock Presentation Data

Purpose: Provide station-sample permits and some reference screens while live plant lists/catalogs mature.  
Technology: In-memory TypeScript mock module.  
Runs On: Client UI.  
Communicates With: Selected screens/store only.  
Data Handled: Non-authoritative sample permits/templates/contractors/assets.  
Architecture Status: Confirmed (transitional presentation aid, not plant system of record)

## Application Layers

### Presentation Layer

**Present.** Tauri-hosted React UI with desktop sidebar and field bottom-navigation compositions. Responsible for operator interaction, Plant Link status display, local-save messaging, and administration screens. Does not embed SQL or PostgreSQL connection details.

### Business Logic Layer

**Present in two places:**

1. **Client:** draft save rules, sync coordinator behavior, Plant Link gating, presentation/readiness helpers.
2. **Server:** permit lifecycle, safety transitions, directory/PIN rules, capabilities, sync acceptance, PDF generation from plant data.

Domain rules that must be authoritative for plant records are implemented in the .NET Domain/Infrastructure layers.

### Data Access Layer

**Present.**

- Client: Rust `LocalDatabase` using SQL through `rusqlite`; React never opens the database path directly.
- Server: EF Core with PostgreSQL provider; health/readiness probes; file storage for export content.

### Integration Layer

**Present.** HTTPS JSON REST between desktop client and API; sync push of selected permit events; area/catalog refresh; identity session endpoints. No ERP/MES connector or SMTP integration is implemented as an active runtime dependency in this repository.

## Data Architecture

### Local SQLite (`permit-control.sqlite`)

- Technology: SQLite  
- Local or remote: Local to each device  
- Purpose: Offline working store and durable outbox  
- Types of information: local permits, events, outbox, sync state, cached areas/catalogs, schema migrations  
- Access: Tauri/Rust only  
- Persistence: Durable across application restarts  
- Configuration source: App-data directory derived from bundle id `com.lcygroup.permitcontrol`  
- Backup responsibility: **UNKNOWN** / client-device operational practice  
- Status: Confirmed

### PostgreSQL (`permit_control` by configuration example)

- Technology: PostgreSQL  
- Local or remote: Remote to the desktop client; local or remote relative to the API host  
- Purpose: Authoritative plant record  
- Types of information: users/roles/credentials/sessions; areas/equipment/contractors; permits/events/approvals/modules; exports metadata; sync receipts  
- Access: API via EF Core/Npgsql only  
- Persistence: Durable server database  
- Configuration source: `PERMIT_DB_*` environment variables or `PermitDatabase` / connection-string configuration  
- Backup responsibility: **EXTERNAL / NOT VERIFIABLE**  
- Status: Confirmed technology; External for production operations

### Server filesystem (`PERMIT_FILE_ROOT` / `FileStorage:Root`)

- Technology: Local filesystem  
- Local or remote: On API host (path may be local disk or mounted storage — **EXTERNAL**)  
- Purpose: PDF export bytes and intended attachment content  
- Access: API file-storage service  
- Persistence: Durable files; PostgreSQL stores metadata/hashes/keys  
- Configuration source: Environment/config  
- Status: Confirmed for design and PDF generation path; attachment upload incomplete

### Client session storage

- Technology: WebView `sessionStorage`  
- Purpose: Hold opaque API bearer token for the UI session  
- Persistence: Temporary for the WebView session  
- Status: Confirmed

### In-memory mock data

- Technology: TypeScript module  
- Purpose: Station samples / incomplete reference screens  
- Persistence: Temporary / non-authoritative  
- Status: Confirmed

## Primary Data Flow

### Normal connected lifecycle (high level)

1. User launches the installed desktop application.
2. UI renders immediately from local state/SQLite availability; Plant Link probe starts in the background.
3. User creates or edits a permit draft in New Permit.
4. Save Draft commits locally to SQLite (permit row, creation event on first save, outbox row) without calling the API.
5. When Plant Link becomes READY, identity bootstrap may map the Windows account to a Permit Control session.
6. Sync coordinator refreshes the area catalog from the API into SQLite, then attempts to push pending create/submit/revision outbox items.
7. On accepted push, the API assigns/returns plant permit identity/number facts; the client acknowledges the outbox item locally.
8. Connected users load plant lists and perform lifecycle actions (submit/authorize/accept/activate/suspend/close) through authenticated API calls.
9. PDF export requests are sent with a permit id; the API renders from PostgreSQL plant data, stores file bytes, records export metadata/hash, and returns download metadata to the client.

### Offline / degraded alternate flow

1. If health/readiness fails, Plant Link is UNREACHABLE or API_ONLINE (not READY).
2. Local draft save and local reads continue if SQLite is available.
3. Outbox rows remain pending; no acknowledgement occurs without server acceptance.
4. Identity, plant lists, administration, and PDF generation that require the API remain unavailable or limited.
5. When Plant Link returns to READY, a new sync cycle may start; unacknowledged rows are retried according to coordinator rules. HTTP 400/409 style rejections can move a row to attention rather than endless retry.

### Import / export alternate flows

- **Export:** Server-generated PDF (print/snapshot). Final archive path is reserved/not fully available.
- **Import:** No general external file import pipeline identified.
- **Pull sync:** API pull endpoint exists but returns not-implemented (`501`) in the current repository state.

## Authentication and Identity

This section describes architecture only.

### Whether authentication exists

**Yes (CONFIRMED)** for plant API identity/session and role-gated actions. Local offline drafting does not depend on a verified server PIN.

### How users appear to authenticate

1. Desktop native layer reports Windows `USERNAME` / `USERDOMAIN`.
2. Client posts that account to `/api/v1/identity/sessions`.
3. Unique enabled directory match issues a session; otherwise the user selects an identity and confirms with PIN.
4. Subsequent API calls send `Authorization: Bearer <token>`.
5. Sensitive actions require PIN verification against server-stored Argon2id hashes.

### Local vs external identity

- **Application identity store:** PostgreSQL user directory (**CONFIRMED**).
- **Windows account:** Used as a mapping hint from the signed-in OS account (**CONFIRMED**). This is not a full Active Directory/LDAP protocol integration in code.
- **Microsoft Entra ID:** Documented as a future `auth_provider` value (**INFERRED / NOT IMPLEMENTED** as a live provider in this repository).

### Session / token mechanism

**CONFIRMED:** Opaque bearer token. Server stores a hash of the token in `user_sessions`, not the raw token and not the PIN. Client keeps the raw token in `sessionStorage`.

### User-role model

**CONFIRMED:** Explicit roles assigned to users; capability checks use roles (with super-admin breadth and limited safety equivalences). Job title alone does not grant roles.

### Service identities

**UNKNOWN / NOT EVIDENT** as distinct machine identities beyond the API’s database credentials and process identity.

### Local / offline identity behavior

**CONFIRMED:** App launches and local work continue without Plant Link. Server session establishment waits for READY. Existing token may be revalidated when connectivity returns.

### External authentication dependencies

- Windows signed-in account environment on the client device: **IMPORTANT** for seamless mapping, with PIN selection fallback.
- Entra ID: **NOT REQUIRED** today.
- Active Directory as a protocol dependency: **Not demonstrated** beyond OS account name mapping.

## External Systems and Integrations

| System | Purpose | Direction | Technology/protocol | Information exchanged | Required for normal operation | Availability impact if unavailable | Status |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Permit Control API host (`permit-control.local` default) | Plant sync, identity, lifecycle, admin, PDF | Client → API | HTTPS REST/JSON | Sessions, permits, catalogs, exports | Partial (offline drafts work without it) | No plant sync/identity/PDF/admin; local drafts continue | Confirmed |
| PostgreSQL | Authoritative plant data | API → DB | SQL via EF Core/Npgsql | Plant records, users, events | Critical for API readiness and plant functions | API readiness fails; plant features unavailable | Confirmed |
| Server filesystem | PDF/attachment bytes | API ↔ Files | Local filesystem APIs | Export files, intended attachments | Partial (needed for PDF content) | PDF generation/download impacted | Confirmed / Partial |
| Windows account context | Identity mapping hint | OS → Desktop app | Environment variables | Domain/username | Partial | User may need manual selection + PIN when connected | Confirmed |
| General Internet | Not used as Plant Link signal | N/A | N/A | N/A | No | Should not by itself enable sync | Confirmed design |
| Email / SMS gateways | Future notices | Not active | Preferences only | Contact preferences | No | Preferences can be saved; messages are not sent from UI | Confirmed non-sending |
| Microsoft Entra ID | Future auth provider | Not implemented | OIDC/OAuth (future) | N/A | No today | N/A | Documented future |
| Active Directory / LDAP service API | Directory protocol integration | Not implemented as AD API | N/A | N/A | No | N/A | Not demonstrated |

Ordinary npm/NuGet packages are dependencies, not external business systems, and are omitted here.

## Network and Communication Architecture

| Source | Destination | Purpose | Protocol | Port | Encrypted | Required | Verification Status |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Desktop app | Permit Control API | Health, ready, identity, sync, permits, admin, PDF | HTTPS (default production URL scheme) | Not explicitly fixed in repo | Yes expected for production URL; Unknown at TLS termination | Conditional | Confirmed destination pattern; External for infra |
| Developer desktop | Local API | Development | HTTP | 5080 (launch profile) | No (local http profile) | No (dev only) | Confirmed |
| Vite dev UI | Local Vite server | UI hot reload | HTTP | 3000 | No | Dev only | Confirmed |
| API | PostgreSQL | Persistence and readiness | PostgreSQL wire protocol via Npgsql | 5432 example / configurable | Unknown | Critical for ready plant API | Confirmed config shape; External for prod TLS |
| API | File root | Read/write export bytes | Local filesystem | N/A | N/A | Conditional | Confirmed |
| React UI | Rust layer | Local DB operations / Windows account | Tauri local IPC | N/A | N/A (in-process/local) | Yes for durable local store | Confirmed |

Infrastructure outside the repository (DNS for `permit-control.local`, certificates including any internal CA such as the certificate file present under `deployment/`, reverse proxies, firewalls) determines real network topology (**EXTERNAL / NOT VERIFIABLE**).

## Local Storage and Client-Side Data

| Item | Location / nature | Persistence |
| --- | --- | --- |
| `permit-control.sqlite` | `%APPDATA%\com.lcygroup.permitcontrol\` on Windows (Tauri app-data) | Persistent |
| SQLite tables (`local_permits`, `local_permit_events`, `outbox`, `sync_state`, `reference_areas`, catalogs, migrations) | Inside SQLite file | Persistent |
| Session bearer token | WebView `sessionStorage` | Temporary (session) |
| Native logs | Tauri log plugin output (**exact path External/Unknown**) | Persistent or rolling unknown |
| Mock/sample permits | In-memory module | Temporary / non-authoritative |
| Downloaded PDF content | Handled as client download bytes when requested; no durable offline PDF renderer | Temporary / Unknown beyond download handling |
| Server attachment uploads from client | Not implemented as an active path | Not Applicable today |

Local data unavailable is treated as a distinct failure from Plant Link offline.

## Offline and Synchronization Model

### What works without network / without Plant Link

- Application launch and navigation
- Local draft create/update when SQLite is available
- Reading previously cached area catalog
- Viewing local drafts and local status/outbox pending indicators

### What is stored locally

- Working permit state, local events, outbox queue, sync coordinator state, cached reference data

### What operations are queued

- Pending outbox operations for permit create/submit (and related pushable revision/submission flows implemented in client push services)

### What requires connectivity (Plant Link READY)

- Identity session establishment/validation against the API
- Area/catalog refresh from plant
- Outbox push acknowledgement
- Plant permit list/detail lifecycle actions
- Administration against plant catalogs/users
- PDF generation from plant records

### Reconnection / synchronization

- Separate Plant Link monitor probes health then readiness on an interval (about 30 seconds after prior probe completes; 5-second request timeouts).
- SyncCoordinator runs on READY transitions, outbox creation while READY, or explicit sync-now request.
- One sync cycle at a time; loss of READY aborts the in-flight cycle without acknowledging unconfirmed work.

### Conflict handling

- Safety transition rules reject unsafe stale/terminal transitions on the server side.
- Sync push uses event ids as idempotency keys; duplicates can return prior acceptance facts.
- Client maps certain HTTP failures to outbox `ATTENTION` versus deferred retry/`BACKOFF`.
- Full bidirectional pull/merge is not implemented.

### Authoritative system after reconnection

- PostgreSQL plant record behind the API is the authoritative plant system of record.
- Device SQLite remains the working store for unsynced local work.

## Major Technology Dependencies

### Runtime

- Windows client OS for installed app
- .NET 9 for API
- Rust toolchain / Tauri runtime for desktop native layer

### Framework

- ASP.NET Core 9
- Tauri 2.12.x
- React 19.3.x
- Vite 8.x
- TypeScript ~6.x

### Database

- SQLite via `rusqlite` 0.32 (bundled)
- PostgreSQL via `Npgsql.EntityFrameworkCore.PostgreSQL` 9.0.4 / EF Core 9.0.16

### Frontend

- React DOM, IBM Plex font packages, Tauri JS API

### Backend

- Swashbuckle (Development Swagger)
- PDFsharp 6.2.1 for PDF rendering
- Isopoh.Cryptography.Argon2 2.0.0 for PIN hashing

### Desktop Platform

- Tauri bundling (`productName` LCY Permit Control, version 0.1.0)

### Authentication

- Application user directory + PIN + bearer sessions
- Windows account environment mapping

### Integration

- HTTPS REST JSON to plant API
- Local filesystem storage abstraction

### Build/Packaging

- npm / package-lock
- Cargo / Cargo.lock
- `dotnet` SDK / solution `PermitControl.sln`
- Vitest, ESLint
- Domain.Tests (xUnit-style .NET test project present)
- No repository-local CI workflow files identified

### External Services

- Plant PostgreSQL and API hosting environment (**EXTERNAL**)

## Deployment Architecture

### What gets deployed

1. **Desktop client:** Tauri-packaged LCY Permit Control application (UI bundle + native shell). Application version in Tauri config: `0.1.0`. npm package version remains `0.0.0` (template value).
2. **API:** ASP.NET Core `PermitControl.Api` (repository contains a `server/publish-linux` publish output, indicating Linux publish is practiced).
3. **Database schema:** EF migrations and SQL scripts under `server/`.
4. **Optional trust material:** Internal CA certificate file under `deployment/` (presence confirmed; operational use **EXTERNAL**).

### Where it runs

- Client: installed on Windows tablets/desktops.
- API/DB/files: internal plant infrastructure (**EXTERNAL** exact hosts).

### Configuration required

- Client API base URL (`VITE_PERMIT_API_URL` or default `https://permit-control.local`)
- API database settings (`PERMIT_DB_*` or config section)
- API file root (`PERMIT_FILE_ROOT` / `FileStorage:Root`)
- ASP.NET environment settings

### Supporting services required

- DNS/name resolution for API host
- TLS for HTTPS plant endpoint (**EXTERNAL**)
- PostgreSQL availability for ready state

### Persistent storage required

- Client SQLite file
- PostgreSQL data directory
- API file storage root

### External infrastructure required

- Hosting for API process, database server, certificate/trust chain, and device installation channel (**EXTERNAL / NOT VERIFIABLE**)

Deployment approval cadence and production service manager (Windows service, systemd, reverse proxy, etc.) are not fully specified in-repo.

## Environment and Configuration

### How settings are supplied

- Environment variables (primary for database and file root)
- `appsettings.json` / `appsettings.Development.json`
- Optional connection string configuration
- Vite/Tauri build-time env for API URL (`VITE_PERMIT_API_URL`)
- `.env.example` documents local placeholders (no production secrets reproduced here)

### Major configuration categories

- Database connectivity
- API base URL / Plant Link target
- File storage root
- ASP.NET logging levels / AllowedHosts
- Development Swagger enablement via environment
- CORS origins for local UI/Tauri dev hosts

Secrets such as database passwords are expected from environment or protected configuration and are not embedded as production values in the reviewed source.

## Background and Automated Processing

### Client Plant Link monitor

- Trigger: application start, timer after prior probe, manual connect, foreground/network notes
- Purpose: determine Plant Link state
- Input: health and readiness HTTP responses
- Output: Plant Link snapshot for UI and sync gating
- Dependencies: API reachability

### Client SyncCoordinator cycle

- Trigger: READY transition, outbox creation while READY, sync-now request
- Purpose: refresh reference catalog and push pending outbox items
- Input: local outbox / cached store; API responses
- Output: updated SQLite catalog/outbox/sync state; plant records on acceptance
- Dependencies: Plant Link READY, API, PostgreSQL (via API)

### Server-side scheduled workers / cron

- **Not Applicable** as a distinct implemented worker service in this repository.

### PDF generation

- Trigger: on-demand API request from connected client
- Purpose: create printable permit PDF
- Input: plant permit id / export type
- Output: filesystem PDF + `permit_exports` metadata
- Dependencies: PostgreSQL + file root

## Logging and Operational Visibility

### Client

- Tauri plugin logging (`Info` in debug builds, `Warn` in release builds)
- Local persistence failures logged with operation category codes
- UI shows Plant Link state and local-data availability, not raw SQL/provider errors

### API

- ASP.NET Core logging configuration in appsettings
- Exception handler logs database failures as warnings and unexpected errors as errors
- Responses avoid returning connection strings, PIN/hashes, or provider error details

### Health checks

- `GET /api/v1/health` — process liveness / configuration flag (no DB open)
- `GET /api/v1/health/ready` — PostgreSQL connectivity check

### Audit logging

- Credential/PIN related audit constructs exist in the domain/data model (non-sensitive result codes)
- Permit events/approvals provide operational history attribution
- This is application/operational audit architecture, not a claim of complete security audit coverage

### External monitoring

- **UNKNOWN / EXTERNAL** (no APM/SIEM integration identified in repository)

## Build and Release Model

```text
Developer Source
        ↓
Build (npm / Cargo / dotnet)
        ↓
Testing (Vitest, .NET Domain.Tests)
        ↓
Package/Artifact (Vite build output, Tauri bundle, API publish)
        ↓
Deployment (device install + API/DB hosting — External)
```

- Build tooling: npm scripts (`dev`, `build`, `test`, `tauri`), Cargo/Tauri, `dotnet` solution builds
- Package managers: npm, Cargo, NuGet
- Main client build: `npm run build` then Tauri packaging; API via `dotnet publish` (Linux publish output present)
- Tests: Vitest; `PermitControl.Domain.Tests`
- CI/CD system: **Not present** as GitHub Actions/Azure Pipelines files in this repository (**UNKNOWN** if external CI exists elsewhere)
- Artifacts: UI `build/` dist, Tauri installers/bundles, `PermitControl.Api` publish output
- Release/promotion process: **EXTERNAL / NOT VERIFIABLE**

## Major Trust Boundaries

1. **User → Desktop Application**  
   Operators enter permit and PIN data into a local installed app. Boundary protects OS user actions from becoming unmediated database writes.

2. **Desktop Application → Local SQLite**  
   Only the native layer performs SQL. UI cannot directly address the database file path.

3. **Desktop Application → Permit Control API**  
   HTTPS JSON calls carry session tokens and permit/sync payloads only after Plant Link readiness checks. This separates offline device state from plant authority.

4. **API → PostgreSQL**  
   Server-side persistence and identity verification occur here. Desktop never crosses this boundary directly.

5. **API → Server Filesystem**  
   Binary PDF/attachment content is separated from relational metadata.

6. **Offline Storage → Central Database**  
   Outbox acknowledgement marks the transition of local intent into plant-accepted facts. Unacknowledged local rows are not plant authority.

7. **Windows Account Context → Application Identity**  
   OS account is a mapping hint, not by itself a permit lifecycle authorization credential; PIN/session checks remain application-controlled for sensitive actions.

## Operational Dependencies

| Dependency | Classification | If unavailable |
| --- | --- | --- |
| Local SQLite / app-data filesystem | CRITICAL for durable field entry | Local store unavailable; app can show failure state; memory is not treated as a substitute DB |
| Desktop application install/runtime | CRITICAL | Users cannot operate Permit Control |
| Permit Control API (Plant Link) | IMPORTANT | Offline local drafts continue; plant sync/identity/PDF/admin unavailable |
| PostgreSQL | CRITICAL for plant API readiness and plant functions; IMPORTANT relative to offline client drafting | Ready probe fails; plant endpoints degrade |
| Server file root | IMPORTANT for PDF content | Metadata/PDF generation/download impacted |
| Windows account mapping | OPTIONAL/IMPORTANT | Connected login may require manual user selection + PIN |
| General Internet | OPTIONAL / not required for Plant Link | No direct architectural requirement for sync |
| Email/SMS delivery | OPTIONAL | Preferences only; no send path from profile UI |
| DNS/TLS for `permit-control.local` | IMPORTANT for connected mode | Plant Link remains unreachable despite other network access |

## Key Architectural Characteristics

| Characteristic | Answer | Notes |
| --- | --- | --- |
| Web Based | Partial | UI tech is web-based inside Tauri; not a primary browser-hosted deployment |
| Desktop Installed | Yes | |
| Mobile/Tablet Capable | Yes | Field tablet compositions; Windows rugged tablets |
| Offline Capable | Yes | |
| Central Database | Yes | PostgreSQL |
| Local Database | Yes | SQLite |
| API Present | Yes | |
| External API Dependency | Partial | Depends on the plant Permit Control API; no third-party SaaS API required for core flows |
| File Share Dependency | Partial | Server local filesystem/root; not demonstrated as SMB share specifically |
| Active Directory Dependency | Partial | Uses Windows account names; no AD/LDAP API integration demonstrated |
| Microsoft Entra ID Dependency | No | Future option documented |
| Email Integration | Partial | Contact/preferences stored; sending not implemented in UI flow |
| Background Processing | Partial | Client timers/coordinator; no server worker service |
| Scheduled Processing | No | No cron/scheduled job system identified |
| Cloud Dependency | No / Unknown | No cloud platform required by repository design; production hosting External |
| Internet Dependency | No | Explicitly distinguished from Plant Link |
| Internal Network Dependency | Yes | For Plant Link connected features |
| Import Capability | Partial / Unknown | No general external import pipeline identified |
| Export Capability | Yes | PDF export |
| Role-Based Access | Yes | |
| Audit Logging | Partial | Events/approvals/credential audits exist; broader security audit platform External/Unknown |
| Containerized | No | No Dockerfile/compose found |
| CI/CD Present | No / Unknown | No in-repo pipeline definitions found |
| Legacy Technology Present | No | Modern Tauri/React/.NET 9 stack |

## Items Requiring External Confirmation

| Item | What the repository shows | What remains unknown | Likely confirmer |
| --- | --- | --- | --- |
| Production API host topology | Default client target `https://permit-control.local`; local dev on port 5080 | Actual servers, VIP, reverse proxy, load balancer | Infrastructure / IT |
| TLS termination and certificates | HTTPS default; internal CA file present under `deployment/` | Who terminates TLS, cert lifecycle, trust deployment to tablets | Infrastructure / Cybersecurity |
| Production PostgreSQL instance | Config keys and EF migrations | Hostnames, HA, permissions, backups, retention | Database Administrator / Infrastructure |
| File storage backing | Configurable root path | Local disk vs NAS, permissions, capacity, backup | Infrastructure / Application Owner |
| Desktop distribution channel | Tauri bundle configuration | SCCM/Intune/manual install, code signing, update mechanism | IT / Application Owner |
| API process hosting | Linux publish artifact present | systemd/Windows service/IIS/container orchestration | Infrastructure |
| Network segmentation / firewall rules | Architectural Plant Link concept only | Allowed ports/paths between tablets and API/DB | Cybersecurity / Network |
| Identity operations at plant | Windows account mapping + PIN directory | Whether accounts are domain-joined, GPO constraints, shared tablets procedures | Identity Administrator / IT / Application Owner |
| Entra ID future state | Documented possible provider | Timeline and integration design | Identity Administrator / Application Owner |
| Monitoring and alerting | Health/ready endpoints and app logs | Central logging, SIEM, on-call alerts | IT / Cybersecurity |
| Disaster recovery | Durable SQLite + PostgreSQL design | RPO/RTO, restore drills, device-loss procedures | Application Owner / IT / DBA |
| Production configuration values | Example/placeholder env docs | Actual secret storage location and rotation | Application Owner / Infrastructure |
| CI/CD outside repository | No in-repo workflows | Whether builds run in external pipelines | Application Owner / IT |
| Completeness of live vs mock UI data | Mock/station samples still referenced in places | Which screens are production-authoritative at go-live | Application Owner |

These unknowns are verification limits of repository evidence, not findings of deficiency.

## Architecture Conclusion

LCY Permit Control is an offline-first, installed desktop permit-to-work application with a supporting plant API. It is designed for field tablets and leadership desktops as two compositions of one product, not as a browser workflow and not as separate apps with divergent rules.

It executes primarily on the Windows client for day-to-day data entry, with plant authority and identity services executing in an ASP.NET Core API process. Local working data lives in a per-device SQLite database under the application’s app-data directory. Authoritative plant data is intended to live in PostgreSQL, with generated document bytes on a server filesystem path.

Users interact through the installed LCY Permit Control shell. When the plant API is verified ready, the client synchronizes reference data and pending outbox work, establishes sessions from the Windows account plus PIN controls, and performs connected lifecycle and administration functions. Users are not expected to operate the database or API host directly.

The most important architectural dependencies are the local SQLite working store for field continuity, and Plant Link (API plus PostgreSQL) for identity, synchronization, plant lists, administration, and PDF generation. General internet connectivity is intentionally not treated as plant connectivity.

Information moves from operator input into local durable storage first, then across HTTPS into the plant API/outbox acknowledgement path when Plant Link is ready. Plant-side lifecycle actions and exports read and write the central record rather than trusting a screen capture or client-authored PDF body.

Production hosting details—exact servers, certificates, backups, device software distribution, and monitoring—cannot be verified from this repository alone and must be confirmed with IT, infrastructure, database, identity, and application-owner stakeholders.
