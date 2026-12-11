# Remediation Plan

Assessment date: 2026-11-11 · Commit `fd3909a1cb484d4f4f41dfda5024b64ecf457f11`

Assumptions: One primary engineering team familiar with the codebase; plant network changes may need IT change control; Entra ID is a larger program.

## 1. Immediate actions (0–7 days)

| Action ID | Related finding | Recommended action | Reason | Risk reduced | Proposed owner | Dependencies | Operational caution | Estimated effort | Target timeframe | Verification method | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| REM-001 | SEC-CRIT-001, SEC-HIGH-* | Restrict Plant Link API reachability to trusted hosts/segments; disable unnecessary exposure | Containment while code fixes land | Critical/High exploit window | Network / plant IT | Change window | Do not break tablet sync paths without communication | Low–Medium | 0–3 days | Network evidence / ACL review | Proposed |
| REM-002 | SEC-CRIT-001 | Disable auto session issuance on `POST /identity/sessions` until identity proof exists; require PIN confirm for all sessions | Stops spoofed username login | Account takeover | API identity owner | Client UX change | Communicate PIN prompt for previously mapped auto-login | Medium | 0–7 days | SEC-MAN-004 | Proposed |
| REM-003 | SEC-HIGH-002 | Require bearer session (and role) on sync push; bind `UserId` to session user | Stops unauthenticated plant writes | Permit integrity | Sync owner | Client already has token when online | Ensure offline queue still works once online with auth | Medium | 0–7 days | SEC-MAN-002 | Proposed |
| REM-004 | SEC-HIGH-001, SEC-HIGH-003, SEC-MED-001 | Require auth on permit GET, PDF export/download, area mutations | Stops anonymous read/write | Confidentiality/integrity | API owner | Client token plumbing | Health endpoints stay public | Low–Medium | 0–7 days | SEC-MAN-001/003/005 | Proposed |

## 2. Near-term actions (8–30 days)

| Action ID | Related finding | Recommended action | Reason | Risk reduced | Proposed owner | Dependencies | Operational caution | Estimated effort | Target timeframe | Verification method | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| REM-010 | SEC-MED-003 | Implement logout that sets `RevokedAt` | Closes shared-tablet token reuse | Session abuse | API + UI | REM-002 | Handle offline logout gracefully | Low | 8–30 days | SEC-MAN-007 | Proposed |
| REM-011 | SEC-MED-002 | Stop returning full enabled user roster from unauthenticated bootstrap | Reduces targeting/enumeration | Privacy + attack prep | Identity | UX for user selection | May need search-by-code with rate limit | Medium | 8–30 days | Manual lab | Proposed |
| REM-012 | SEC-MED-004 | Set a strict Tauri CSP | XSS defense in depth | Desktop XSS impact | Desktop | Vite asset compatibility | Test packaged builds | Medium | 8–30 days | SEC-MAN-020 | Proposed |
| REM-013 | SEC-MED-006 | Remove `server/publish-linux` from version control; publish via controlled pipeline | Supply-chain hygiene | Artifact misuse | DevOps | Alternate artifact storage | Do not delete last known good without backup | Low | 8–30 days | gitignore + CI artifact | Proposed |
| REM-014 | SEC-HIGH-004 | Investigate Pkcs advisories; upgrade NuGet graph; re-scan | Close potential vuln | Supply chain | Server deps | PDFsharp compatibility | Regression-test PDF export | Medium | 8–30 days | `dotnet list package --vulnerable` | Proposed |
| REM-015 | SEC-MED-007, SEC-LOW-002 | Document and enforce HTTPS + tighten AllowedHosts for deployed API | Prevent cleartext/mis-host | Wire exposure | Infra + API | Certs for permit-control.local | Keep local HTTP for pure localhost debug only | Low–Medium | 8–30 days | Deploy checklist | Proposed |
| REM-016 | SEC-LOW-005 | Tighten Windows domain matching for auto-map | Reduce ambiguous maps | Auth bypass assist | Identity | Directory data quality | Validate multi-domain plants | Low | 8–30 days | Unit tests | Proposed |

## 3. Planned improvements (31–90 days)

| Action ID | Related finding | Recommended action | Reason | Risk reduced | Owner | Effort | Timeframe | Verification | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| REM-020 | SEC-LOW-004, SEC-INFO-004/005 | Add CI: tests, npm/dotnet audit, cargo-audit, secret scan, SBOM | Continuous assurance | Process gaps | DevOps | Medium | 31–90 | Pipeline green evidence | Proposed |
| REM-021 | SEC-LOW-001 | Upgrade eslint/typescript-eslint minimatch chain | Dev supply chain | Low | Frontend | Low | 31–90 | npm audit | Proposed |
| REM-022 | SEC-LOW-003 | API rate limits on identity endpoints | Brute force / enum | Low–Med | API | Low–Med | 31–90 | Lab | Proposed |
| REM-023 | SEC-MED-005 | Endpoint BitLocker/policy + evaluate SQLCipher/DPAPI | Stolen device | Med | IT + Desktop | High | 31–90 | Policy evidence | Proposed |
| REM-024 | SEC-INFO-002/003 | Align docs; wire or replace PermitAuthorization policies | Auditor clarity | Info/process | Eng | Medium | 31–90 | Doc review | Proposed |
| REM-025 | Multiple | Add automated API authz tests in isolated TestServer | Prevent regression | High gaps | API QA | Medium | 31–90 | CI tests | Proposed |

## 4. Longer-term (>90 days)

| Action ID | Related finding | Recommended action | Status |
| --- | --- | --- | --- |
| REM-030 | SEC-AUTH-05 / architecture | Deliver Microsoft Entra ID (or equivalent) as `auth_provider` | Proposed |
| REM-031 | Desktop update channel | Code-signed updater with signature verification | Proposed |
| REM-032 | Logging | Central security monitoring for auth failures and privileged lifecycle events | Proposed |
| REM-033 | Pentest | Independent plant-lab penetration test after REM-002..004 | Proposed |

## 5. Accepted or deferred risks

None formally accepted by management in this document. Candidates requiring explicit acceptance if not fixed: offline SQLite plaintext on encrypted devices only; health endpoints unauthenticated; intentional offline draft without PIN.

## 6. Items requiring management decision

- Network trust model for Plant Link prior to Entra  
- Whether real employee names may remain in seed data (SEC-INFO-001)  
- Budget/timeline for tablet encryption and possible SQLCipher  
- Acceptance of residual offline-device risk  

## 7. Items requiring other teams / vendors

- Plant firewall / DNS for `permit-control.local` (IT)  
- PostgreSQL service account least privilege (DBA)  
- Certificate issuance/rotation (PKI)  
- Privacy/legal review of personnel directory handling (Legal/HR)  
- NuGet/PDF library vendor fixed versions (Engineering + vendor advisories)  
