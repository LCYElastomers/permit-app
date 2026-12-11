# Security Test Plan

| Field | Value |
| --- | --- |
| Assessment date | 2026-11-11 |
| Branch / commit | `main` / `fd3909a1cb484d4f4f41dfda5024b64ecf457f11` |

## Principles

- Prefer repository-native tests and isolated lab environments.
- Do not run destructive, DoS, password-spray, or production tests.
- New automated security tests must not require production code changes to “pass.”

## Automated tests executed this assessment

| Test ID | Objective | Method | Location / command | Expected | Result |
| --- | --- | --- | --- | --- | --- |
| SEC-TEST-001 | HTTPS API default | Vitest | `tests/security/apiDefaults.test.ts` | Default `https://permit-control.local` | Pass |
| SEC-TEST-002 | Bounded API timeout | Vitest | same | 5000 ms | Pass |
| SEC-TEST-003 | Bearer only in sessionStorage | Vitest | `tests/security/sessionTokenStorage.test.ts` | No localStorage use | Pass |
| SEC-TEST-004 | Sync only when Plant Link ready | Vitest | `tests/security/plantLinkGate.test.ts` | Only `ready` | Pass |
| SEC-TEST-100 | Frontend regression suite | Vitest | `npm test` | Existing tests pass | Pass (135; +4 security) |
| SEC-TEST-101 | Domain PIN/capability rules | `dotnet test` | Domain.Tests | Pass | Pass (113) |
| SEC-TEST-102 | SQLite/PDF name unit tests | `cargo test` | src-tauri | Pass | Pass (32) |
| SEC-TEST-103 | Production frontend build | `npm run build` | root | Succeeds | Pass |
| SEC-TEST-104 | npm dependency audit | `npm audit` | root | Report advisories | Completed (findings) |
| SEC-TEST-105 | NuGet vulnerable packages | `dotnet list package --vulnerable` | Api csproj | Report advisories | Completed (findings) |
| SEC-TEST-106 | ESLint | `npm run lint` | root | Quality signal | Failed (non-security lint) |

## Recommended lab-only API tests (not executed against plant systems)

| Test ID | Objective | Threat | Preconditions | Steps (lab) | Expected secure result | Related finding |
| --- | --- | --- | --- | --- | --- | --- |
| SEC-MAN-001 | Unauthenticated permit list denied | T-02 | Local API + DB | `GET /api/v1/permits` without auth | 401 | SEC-HIGH-001 |
| SEC-MAN-002 | Unauthenticated sync push denied | T-03 | Local API + DB | `POST /api/v1/sync/push` sample body | 401 | SEC-HIGH-002 |
| SEC-MAN-003 | Unauthenticated PDF export denied | T-04 | Local API + DB + files | Create/download export | 401 | SEC-HIGH-003 |
| SEC-MAN-004 | Spoofed Windows session rejected | T-01 | Local API + mapped user | POST sessions with another user’s username | No bearer / requires PIN or IWA | SEC-CRIT-001 |
| SEC-MAN-005 | Area create requires admin | T-05 | Local API | POST `/areas` without auth | 401/403 | SEC-MED-001 |
| SEC-MAN-006 | Viewer cannot authorize | AuthZ | Seeded roles | Authorize as VIEWER | 403 / capability-required | Domain tests partially cover |
| SEC-MAN-007 | Logout revokes bearer | T-07 | Authed session | Logout then reuse token | 401 | SEC-MED-003 |
| SEC-MAN-008 | PIN lockout | Brute force | Lab user | 5 bad PINs | pin-locked | Covered in Domain.Tests |
| SEC-MAN-009 | SQL injection treated as data | Injection | Lab | Malicious strings in job description sync | Stored/rejected safely; no SQL exec | Parameterization review + lab |
| SEC-MAN-010 | Storage key traversal | Path traversal | Lab file root | Attempt `../` keys | Rejected | Code review positive |
| SEC-MAN-011 | TLS required on Plant Link | T wiretap | Staging | Intercept HTTP deploy | Fail closed / redirected | SEC-MED-007 |

## Recommended desktop tests

| Test ID | Objective | Notes |
| --- | --- | --- |
| SEC-MAN-020 | CSP presence in packaged app | After CSP remediation |
| SEC-MAN-021 | SQLite file ACL / BitLocker | IT endpoint standard |
| SEC-MAN-022 | PDF open rejects non-PDF bytes | Partially unit-tested in Rust |
| SEC-MAN-023 | Shared tablet second-user access | Session + OS login policy |

## Tests intentionally not run

Denial-of-service, password spraying, production exploitation, load testing, social engineering, physical theft simulation beyond design analysis.
