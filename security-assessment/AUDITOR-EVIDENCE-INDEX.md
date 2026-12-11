# Auditor Evidence Index

Assessment date: 2026-11-11 · Commit `fd3909a1cb484d4f4f41dfda5024b64ecf457f11`

| Evidence ID | Title | Related control | Related finding | Source | Date collected | Collection method | Sanitization | Demonstrates | Limitations |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| EVID-001 | Git identity | Document control | — | `git rev-parse` / status | 2026-11-11 | Shell | Paths only | Branch/commit under review; dirty tree | Snapshot in time |
| EVID-002 | Vitest results | CTL-TEST-01 / RES | — | `evidence/test-results-vitest.txt` | 2026-11-11 | `npm test` | No secrets | Frontend unit pass | Not authz proof |
| EVID-003 | Domain test results | CTL-AUTH-02 / AUTHZ-01 | — | `evidence/test-results-dotnet.txt` | 2026-11-11 | `dotnet test` | No secrets | PIN/capability domain rules | Not HTTP auth |
| EVID-004 | Rust test results | CTL-INJ-04 / RES-01 | — | `evidence/test-results-rust.txt` | 2026-11-11 | `cargo test` | No secrets | SQLite/PDF name tests | Not CSP/ACLs |
| EVID-005 | Build results | Build integrity | — | `evidence/build-results.txt` | 2026-11-11 | `npm run build` | No secrets | Frontend builds | Bundle secret review limited |
| EVID-006 | npm audit | CTL-SUP-03 | SEC-LOW-001 | `evidence/dependency-audit-npm.txt` | 2026-11-11 | `npm audit` | Advisory IDs only | DevDep moderate findings | Runtime relevance limited |
| EVID-007 | NuGet vulnerable list | CTL-SUP-03 | SEC-HIGH-004 | `evidence/dependency-audit-dotnet.txt` | 2026-11-11 | dotnet list vulnerable | Advisory IDs | Transitive Pkcs advisories | Reachability Potential |
| EVID-008 | cargo-audit unavailable | CTL-SUP-02 | SEC-INFO-004 | `evidence/dependency-audit-rust.txt` | 2026-11-11 | Command attempt | — | Tool missing | Rust CVEs not scanned |
| EVID-009 | ESLint summary | Code quality | — | `evidence/static-analysis-summary.txt` | 2026-11-11 | `npm run lint` | — | Lint failures | Not mapped as vulns |
| EVID-010 | Secret scan summary | CTL-SEC-01/02 | — | `evidence/secret-scan-summary.txt` | 2026-11-11 | Manual/repo search | Values redacted | Placeholders only observed | History not exhaustive |
| EVID-011 | Authentication review | CTL-AUTH-* | SEC-CRIT-001, MED-002/003 | `evidence/authentication-review.txt` | 2026-11-11 | Code review | Redacted | Session/PIN design + spoof gap | No live exploit |
| EVID-012 | Authorization review | CTL-AUTHZ-* | SEC-HIGH-001..003, MED-001 | `evidence/authorization-review.txt` | 2026-11-11 | Code review | — | Unauthenticated endpoints | No plant traffic |
| EVID-013 | Configuration review | CTL-CFG/API/WEB | SEC-MED-004/006/007 | `evidence/configuration-review.txt` | 2026-11-11 | Config review | — | CORS/CSP/Swagger/publish-linux | Edge TLS unknown |
| EVID-014 | Data protection review | CTL-DESK-03/CRYPTO | SEC-MED-005 | `evidence/data-protection-review.txt` | 2026-11-11 | Code review | — | At-rest/transit observations | Device policy unknown |
| EVID-015 | Logging review | CTL-LOG-* | — | `evidence/logging-review.txt` | 2026-11-11 | Code review | — | Sanitized errors; audit gaps | SIEM unknown |
| EVID-016 | Git history sample | Supply chain | SEC-MED-006 | `evidence/git-history-review.txt` | 2026-11-11 | Sampled git | — | publish-linux tracked; .env ignored | Not full history |
| EVID-017 | Security unit tests | CTL-TEST-01 | — | `evidence/test-results-security-unit.txt` + `tests/security/*` | 2026-11-11 | Vitest | Token fixture redacted label | Client secure defaults | Server gaps remain |
| EVID-018 | SBOM note | SBOM | SEC-INFO-005 | `evidence/sbom-summary.txt` | 2026-11-11 | Tooling check | — | No formal SBOM | Install deferred |
| EVID-019 | Architecture docs | Inventory | SEC-INFO-002 | `docs/ARCHITECTURE.md` etc. | 2026-11-11 | Doc vs code | — | Intended design | Some drift |
| EVID-020 | Identity controller source | CTL-AUTH-04 | SEC-CRIT-001 | `server/PermitControl.Api/Controllers/IdentityController.cs` | 2026-11-11 | Direct read | — | Open/confirm endpoints | — |
| EVID-021 | DirectoryService OpenWindows | CTL-AUTH-04 | SEC-CRIT-001 | `DirectoryService.cs` | 2026-11-11 | Direct read | — | Auto IssueAsync on map | — |
| EVID-022 | Sync controller | CTL-AUTHZ-03 | SEC-HIGH-002 | `ApiControllers.cs` SyncController | 2026-11-11 | Direct read | — | Push without token | — |
| EVID-023 | Permit lifecycle reads | CTL-AUTHZ-02 | SEC-HIGH-001 | `PermitLifecycleController.cs` | 2026-11-11 | Direct read | — | GET without token | — |
| EVID-024 | PDF export controller | CTL-AUTHZ-04 | SEC-HIGH-003 | `PermitExportsController.cs` | 2026-11-11 | Direct read | — | Export without token | — |
| EVID-025 | Tauri CSP config | CTL-WEB-01 | SEC-MED-004 | `src-tauri/tauri.conf.json` | 2026-11-11 | Direct read | — | `"csp": null` | Runtime WebView behavior not instrumented |
| EVID-026 | PinPolicy crypto | CTL-CRYPTO-01 | — | `PinPolicy.cs` | 2026-11-11 | Direct read | — | Argon2id + session RNG | — |
| EVID-027 | LocalFileStorage | CTL-FILE-01 | — | `LocalFileStorage.cs` | 2026-11-11 | Direct read | — | Key regex + root jail | — |
| EVID-028 | Findings register | All fails | All SEC-* | `FINDINGS-REGISTER.md` | 2026-11-11 | Assessment | Redacted | Structured findings | — |
| EVID-029 | Control matrix | All | Linked | `SECURITY-CONTROL-MATRIX.md` | 2026-11-11 | Assessment | — | Control results | Confidence noted |
| EVID-030 | Threat model | Risk | T-01.. | `THREAT-MODEL.md` | 2026-11-11 | Assessment | — | Plausible threats | Not quantified actuarially |
