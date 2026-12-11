# Test Results

Assessment date: 2026-11-11  
Branch / commit: `main` / `fd3909a1cb484d4f4f41dfda5024b64ecf457f11`  
Working directory: repository root unless noted  

## Summary table

| Test ID | Security objective | Test method | Result | Evidence | Finding ID |
| --- | --- | --- | --- | --- | --- |
| SEC-TEST-001 | HTTPS Plant Link default | Vitest | Pass | `evidence/test-results-security-unit.txt` | — |
| SEC-TEST-002 | API timeout bound | Vitest | Pass | same | — |
| SEC-TEST-003 | Session token not in localStorage | Vitest | Pass | same | — |
| SEC-TEST-004 | Sync only when ready | Vitest | Pass | same | — |
| SEC-TEST-100 | Frontend unit suite | Vitest `npm test` | Pass (135+4) | `evidence/test-results-vitest.txt` | — |
| SEC-TEST-101 | Domain unit suite | `dotnet test` | Pass (113) | `evidence/test-results-dotnet.txt` | — |
| SEC-TEST-102 | Rust unit suite | `cargo test` | Pass (32) | `evidence/test-results-rust.txt` | — |
| SEC-TEST-103 | Frontend production build | `npm run build` | Pass | `evidence/build-results.txt` | — |
| SEC-TEST-104 | npm audit | `npm audit` | Completed — advisories | `evidence/dependency-audit-npm.txt` | SEC-LOW-001 |
| SEC-TEST-105 | NuGet vulnerable packages | `dotnet list package --vulnerable` | Completed — advisories | `evidence/dependency-audit-dotnet.txt` | SEC-HIGH-004 |
| SEC-TEST-106 | ESLint | `npm run lint` | Fail (quality) | `evidence/static-analysis-summary.txt` | — (not a security finding) |
| SEC-TEST-107 | cargo-audit | not installed | Unable to run | `evidence/dependency-audit-rust.txt` | SEC-INFO-004 |
| SEC-MAN-* | Live API authz cases | Manual lab | Not executed | SECURITY-TEST-PLAN.md | SEC-CRIT/HIGH/MED |

## Command log (sanitized)

### Vitest (full)

- Command: `npm test`
- Date/time: 2026-11-11 ~11:42 local
- Exit code: 0
- Summary: 22 files / 135 tests passed (before adding security tests); later security suite 3 files / 4 tests passed
- Demonstrates: Client workflow and helper correctness
- Does not demonstrate: API authentication or production hardening

### Domain tests

- Command: `dotnet test server\PermitControl.Domain.Tests\PermitControl.Domain.Tests.csproj`
- Exit code: 0
- Summary: 113 passed
- Demonstrates: PIN/capability/sync acceptance domain rules
- Does not demonstrate: HTTP middleware authentication

### Rust tests

- Command: `cargo test --manifest-path src-tauri\Cargo.toml`
- Exit code: 0
- Summary: 32 passed
- Demonstrates: Local persistence and PDF name sanitization
- Does not demonstrate: OS ACL or CSP effectiveness

### Build

- Command: `npm run build`
- Exit code: 0
- Demonstrates: Typecheck + Vite production bundle

### npm audit

- Exit code: 1 (advisories present)
- 10 moderate, minimatch via eslint toolchain

### dotnet vulnerable packages

- Exit code: 0
- Reports `System.Security.Cryptography.Pkcs` 8.0.1 High/Moderate advisories

### ESLint

- Exit code: 1
- 69 errors / 1 warning — treated as code quality, not mapped to CVE findings

## Tests that passed

SEC-TEST-001, 002, 003, 004, 100, 101, 102, 103.

## Tests that failed / incomplete

- SEC-TEST-106 ESLint failed (quality).
- SEC-TEST-104/105 completed with vulnerability advisories (security supply-chain signals).
- SEC-TEST-107 could not run.
- All SEC-MAN-* lab API tests intentionally not run against plant/production systems.

## Interpretation

Automated green builds/tests increase confidence in implemented domain rules and offline persistence. They **do not** contradict confirmed authentication/authorization findings identified by manual review.
