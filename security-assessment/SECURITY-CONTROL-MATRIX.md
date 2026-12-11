# Security Control Matrix

Assessment date: 2026-11-11 · Commit `fd3909a1cb484d4f4f41dfda5024b64ecf457f11`

Result values: Pass | Pass with observation | Partial | Fail | Not applicable | Not tested | Unable to verify  
Confidence: High | Medium | Low

## Totals

| Result | Count |
| --- | --- |
| Pass | 18 |
| Pass with observation | 11 |
| Partial | 7 |
| Fail | 12 |
| Not applicable | 7 |
| Not tested | 4 |
| Unable to verify | 8 |

---

| Control ID | Security area | Control objective | Applicability | Review method | Evidence | Result | Finding ID | Confidence | Responsible component | Recommended next action |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| CTL-AUTH-01 | Authentication | Strong PIN storage | Yes | Code review | PinPolicy Argon2id | Pass | — | High | Domain | Maintain parameters; document rotation |
| CTL-AUTH-02 | Authentication | PIN lockout / weak PIN rejection | Yes | Code + domain tests | DirectoryTests; PinPolicy | Pass | — | High | Domain | Keep; add HTTP rate limit |
| CTL-AUTH-03 | Authentication | Session token entropy + hashed storage | Yes | Code review | SessionTokens; UserSessions | Pass with observation | SEC-MED-003 | High | Domain/API | Add revoke-on-logout |
| CTL-AUTH-04 | Authentication | Windows identity proof before session | Yes | Code review | OpenWindowsAsync | Fail | SEC-CRIT-001 | High | Identity API | Redesign bootstrap |
| CTL-AUTH-05 | Authentication | MFA / Entra SSO | Partial (future) | Docs vs code | ARCHITECTURE.md | Partial | SEC-INFO-003 | Medium | Identity roadmap | Deliver Entra plan |
| CTL-AUTH-06 | Authentication | Offline auth for drafts | Yes | Design review | Offline draft without PIN (documented) | Pass with observation | — | High | Desktop | Keep intentional; label residual risk |
| CTL-AUTHZ-01 | Authorization | Role checks on lifecycle mutations | Yes | Code + tests | DirectoryService; DirectoryTests | Pass with observation | — | High | Domain | Ensure all HTTP entry points call them |
| CTL-AUTHZ-02 | Authorization | Permit read requires auth | Yes | Code review | List/Get permits | Fail | SEC-HIGH-001 | High | API | Require session |
| CTL-AUTHZ-03 | Authorization | Sync push requires auth | Yes | Code review | SyncController | Fail | SEC-HIGH-002 | High | API | Require session/device |
| CTL-AUTHZ-04 | Authorization | PDF export requires auth | Yes | Code review | PermitExportsController | Fail | SEC-HIGH-003 | High | API | Require session |
| CTL-AUTHZ-05 | Authorization | Area write requires auth | Yes | Code review | AreasController | Fail | SEC-MED-001 | High | API | Apply policies |
| CTL-AUTHZ-06 | Authorization | UI hiding is not sole control | Yes | Trace UI→API | Screens vs open endpoints | Fail | SEC-HIGH-* | High | Product | Close server gaps |
| CTL-INJ-01 | Injection | Parameterized SQLite | Yes | Code review | store.rs params! | Pass | — | High | Tauri store | Maintain |
| CTL-INJ-02 | Injection | EF LINQ / parameterized PG | Yes | Code review | DirectoryService queries | Pass with observation | — | Medium | Infrastructure | Keep avoiding raw SQL |
| CTL-INJ-03 | Injection | Catalog executable content filter | Yes | Code review | CatalogRules.ContainsExecutable | Pass with observation | — | Medium | Domain | Not a full XSS/SQL control |
| CTL-INJ-04 | Injection | Path traversal on PDF names | Yes | Rust tests | pdf_download_name tests | Pass | — | High | Tauri | Maintain |
| CTL-INJ-05 | Injection | Storage key path escape | Yes | Code review | LocalFileStorage.Resolve | Pass | — | High | Infrastructure | Maintain |
| CTL-API-01 | API | CORS not wildcard origin | Yes | Config review | Program.cs local-ui | Pass with observation | — | High | API | Review tauri origin needs |
| CTL-API-02 | API | Generic error responses | Yes | Code review | Exception handler | Pass | — | High | API | Add security event logging |
| CTL-API-03 | API | Rate limiting | Yes | Config review | None configured | Fail | SEC-LOW-003 | High | API/infra | Add limits |
| CTL-API-04 | API | Swagger only in Development | Yes | Code review | Program.cs | Pass | — | High | API | Ensure non-Development hosting |
| CTL-API-05 | API | Health endpoints unauthenticated | Yes | Design | HealthController | Pass with observation | — | High | API | Keep minimal disclosure |
| CTL-WEB-01 | Web | CSP | Partial (WebView) | Config | tauri CSP null | Fail | SEC-MED-004 | High | Tauri | Set CSP |
| CTL-WEB-02 | Web | Security headers (HSTS etc.) | Partial | Repo review | Not in app | Unable to verify | SEC-MED-007 | Low | Reverse proxy | Verify at edge |
| CTL-DESK-01 | Desktop | Capability least privilege | Yes | Config | capabilities/default.json | Pass with observation | — | Medium | Tauri | Continuously review commands |
| CTL-DESK-02 | Desktop | Local DB location not beside EXE | Yes | Docs + code | app_data_dir | Pass | — | High | Tauri | Maintain |
| CTL-DESK-03 | Desktop | Local DB encryption | Yes | Code review | No SQLCipher | Fail | SEC-MED-005 | High | Desktop/IT | Endpoint encryption + evaluate DB crypto |
| CTL-DESK-04 | Desktop | Update signing | Yes | Config search | No updater config found | Unable to verify | — | Low | Release eng | Document update channel |
| CTL-DB-01 | Database | Secrets not hard-coded live | Yes | Secret scan | CHANGE_ME placeholders | Pass with observation | — | High | Config | Keep .env out of git |
| CTL-DB-02 | Database | SQLite WAL + FK | Yes | Code | store.rs pragmas | Pass | — | High | Tauri | Maintain |
| CTL-DB-03 | Database | PG least privilege | Yes | — | Not reviewed live | Unable to verify | — | Low | DBA | Verify role grants |
| CTL-SEC-01 | Secrets | .env gitignored | Yes | .gitignore | Rules present | Pass | — | High | Repo | Maintain |
| CTL-SEC-02 | Secrets | No live secrets in tree (sampled) | Yes | Scan | evidence/secret-scan | Pass with observation | — | Medium | Repo | Add gitleaks CI |
| CTL-CRYPTO-01 | Crypto | PIN Argon2id | Yes | Code | PinPolicy | Pass | — | High | Domain | Periodic param review |
| CTL-CRYPTO-02 | Crypto | TLS in transit | Yes | Client default HTTPS; server HTTP profile | config + launchSettings | Partial | SEC-MED-007 | Medium | Infra | Enforce TLS at deploy |
| CTL-LOG-01 | Logging | Client errors sanitized | Yes | Program.cs | Generic JSON | Pass | — | High | API | — |
| CTL-LOG-02 | Logging | Privileged action auditability | Partial | Code | Audits for PIN/admin; missing for open endpoints | Partial | SEC-HIGH-*; logging-review | Medium | API | Authn + audit all privileged routes |
| CTL-LOG-03 | Logging | SIEM / retention | Yes | Repo | Not present | Unable to verify | — | Low | Ops | Define operational logging |
| CTL-FILE-01 | Files | Export key validation | Yes | Code | LocalFileStorage regex | Pass | — | High | Infrastructure | — |
| CTL-FILE-02 | Files | Attachment malware scan | No (uploads not implemented) | Docs/code | Not built | Not applicable | — | High | Future uploads | Design when adding uploads |
| CTL-SUP-01 | Supply chain | npm lockfile | Yes | package-lock | Present | Pass | — | High | Frontend | — |
| CTL-SUP-02 | Supply chain | Cargo.lock | Yes | Cargo.lock | Present | Pass | — | High | Tauri | Run cargo-audit |
| CTL-SUP-03 | Supply chain | Vulnerable package monitoring | Partial | npm/dotnet audit | Advisories found | Partial | SEC-LOW-001; SEC-HIGH-004 | Medium | Eng | Patch + CI |
| CTL-SUP-04 | Supply chain | No committed publish outputs | Yes | git ls-files | publish-linux tracked | Fail | SEC-MED-006 | High | DevOps | Remove artifacts |
| CTL-CICD-01 | Build | Automated CI security gate | Yes | Workflow search | None found | Fail | SEC-LOW-004 | High | DevOps | Add pipelines |
| CTL-CICD-02 | Build | Branch protection | Yes | — | Console not accessible | Unable to verify | — | Low | Git admin | Provide evidence separately |
| CTL-CFG-01 | Config | Safe defaults without DB | Yes | Controllers 503 | database-not-configured | Pass | — | High | API | — |
| CTL-CFG-02 | Config | AllowedHosts restriction | Yes | appsettings | `*` | Fail | SEC-LOW-002 | High | API | Restrict |
| CTL-PRIV-01 | Privacy | Minimize PII in logs | Partial | Review | Types logged; PINs not logged in UI | Partial | SEC-INFO-001 | Medium | Eng/Privacy | Review seed & logging |
| CTL-PRIV-02 | Privacy | Legal compliance determination | Yes | Scope | Out of scope | Not applicable | — | High | Legal | Separate assessment |
| CTL-RES-01 | Resilience | Offline draft durability | Yes | Rust tests | store tests | Pass | — | High | Desktop | — |
| CTL-RES-02 | Resilience | Sync idempotency | Yes | Domain tests | duplicate acceptance | Pass with observation | SEC-HIGH-002 | High | Sync | Add auth on push |
| CTL-RES-03 | Resilience | Backup/restore of PG | Yes | — | Not in repo | Unable to verify | — | Low | Ops | Document backups |
| CTL-MOB-01 | Mobile packaging | Separate mobile app | No | Inventory | Tablet is same Tauri app | Not applicable | — | High | — | — |
| CTL-LEGACY-01 | Legacy Access/VBA | Legacy stack present | No | Inventory | Not found | Not applicable | — | High | — | — |
| CTL-CLOUD-01 | Cloud IAM | Cloud console config | Yes | — | Not in repo | Unable to verify | — | Low | Cloud ops | Separate review |
| CTL-NET-01 | Network segmentation | Plant Link isolation | Yes | — | Assumed, not tested | Unable to verify | SEC-CRIT-001 | Low | Network | Provide diagram/evidence |
| CTL-SSDF-01 | SSDF | Secure develop practices evidence | Partial | Tests + gaps | Mixed | Partial | multiple | Medium | Eng mgmt | Formalize SSDF tasks |
| CTL-OWASP-DA | Desktop Top 10 coverage | Map DA1–DA10 | Yes | This matrix | Partial coverage | Partial | multiple | Medium | Sec eng | Track DA gaps |
| CTL-TEST-01 | Verification | Security unit tests exist | Yes | tests/security | 4 tests pass | Pass | — | High | Eng | Expand server auth tests in lab |
| CTL-NA-PENTEST | Runtime pentest | Live exploitation | Yes | Scope | Not performed | Not tested | — | High | — | Schedule isolated pentest |
| CTL-NA-LOAD | Load/DoS testing | Stress | Yes | Scope | Not performed | Not tested | — | High | — | — |
| CTL-NA-SOCIAL | Social engineering | Phishing | Yes | Scope | Not performed | Not tested | — | High | — | — |
| CTL-NA-PHYSICAL | Physical security | Facility | Yes | Scope | Not performed | Not tested | — | High | — | — |
| CTL-NA-CARD | PCI DSS | Card data | No | Inventory | No card processing | Not applicable | — | High | — | — |
| CTL-NA-K8S | Kubernetes hardening | K8s | No | Inventory | No manifests | Not applicable | — | High | — | — |
| CTL-NA-DOCKER | Container hardening | Docker | No | Inventory | No Dockerfile | Not applicable | — | High | — | — |
