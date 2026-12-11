# Assessment Limitations

Assessment date: 2026-11-11 · Commit `fd3909a1cb484d4f4f41dfda5024b64ecf457f11`

| Limitation | Present? | Effect on confidence |
| --- | --- | --- |
| Source-code-only review | Yes | High for code defects; low for runtime misconfig |
| No production access | Yes | Cannot confirm deployed versions, secrets, or exposure |
| No cloud-console access | Yes | IAM/logging/retention unverified |
| No identity-provider configuration access | Yes | Entra/AD hardening unverified; Windows auth proof absent in API |
| No firewall / reverse-proxy access | Yes | TLS, WAF, IP allowlists Unable to verify |
| No database server configuration access | Yes | PG roles, encryption-at-rest, backups unverified |
| No runtime penetration test | Yes | Exploit chaining and environmental bypasses untested |
| No destructive testing | Yes | By design; resilience under abuse unproven |
| No load testing | Yes | DoS susceptibility not measured |
| No social-engineering testing | Yes | Human factors out of scope |
| No physical security review | Yes | Tablet custody controls out of scope |
| No legal compliance determination | Yes | Not a GDPR/HIPAA/etc. opinion |
| No formal privacy assessment | Yes | PII observations are technical only |
| No independent code-signing verification | Yes | Installer authenticity unverified |
| No external vendor assessment | Yes | PDFsharp/Isopoh/Tauri vendors not audited here |
| Missing production credentials | Yes | Prevented live auth testing (also intentional) |
| Missing local PostgreSQL for API integration tests | Yes | HTTP authz tests remain recommended lab items |
| Unable to install scanning tools (`cargo-audit`, CycloneDX, gitleaks) | Yes | Incomplete supply-chain/history coverage |
| Incomplete git history review | Yes | Historical secret leaks may be missed |
| Generated / third-party binaries | Yes | `publish-linux` reviewed as artifact risk, not fully reverse-engineered |
| Dirty working tree at assessment time | Yes | Some findings reflect current files beyond clean HEAD; auditors should re-baseline on a release tag |
| Mobile ASVS/MASVS deep dive | Partial | Tablet is same desktop app; platform MDM not reviewed |
| CVSS precision | Partial | Assigned only where exposure assumptions are stated |

These limitations mean **absence of a finding is not evidence of absence of risk**, especially for deployment, network, and identity infrastructure outside the repository.
