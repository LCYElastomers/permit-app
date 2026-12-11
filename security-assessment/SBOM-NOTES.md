# SBOM Notes

| Field | Value |
| --- | --- |
| Assessment date | 2026-11-11 |
| SBOM status | **Not generated** (tooling not installed / not wired; assessment rules forbid unapproved installs) |
| Format | N/A (recommended: CycloneDX JSON) |
| Generation tool | N/A this run |
| Generation command | See recommended commands below |
| Scope intended | npm production+dev, NuGet server solution, Rust `src-tauri` |
| Included ecosystems (inventory only) | npm (`package-lock.json`), crates (`Cargo.lock`), NuGet (`*.csproj` + restore graph) |
| Excluded components | OS packages, WebView2 runtime, PostgreSQL server, certificates, plant network appliances, committed `publish-linux` binary contents as a package SBOM (should be build artifacts, not SBOM inputs) |
| Known limitations | Lockfile inventory ≠ authenticated vulnerability intelligence; transitive reachability still requires analysis |
| Relationship to dependency scans | npm audit and `dotnet list package --vulnerable` were run; cargo-audit was unavailable |
| Recommended maintenance frequency | Every release and at least monthly for dependency advisories |

## Difference: package list vs formal SBOM

A lockfile lists resolved versions for builds. A formal SBOM (CycloneDX/SPDX) adds structured component identity, supplier metadata, dependency relationships, and often hashes for attestation and auditor ingestion. This assessment used lockfiles and native audits as **SBOM precursors**, not substitutes.

## Recommended commands (documentation only)

```text
npx --yes @cyclonedx/cyclonedx-npm --output-file security-assessment/evidence/sbom-npm.cdx.json
dotnet tool install --global CycloneDX  # only if approved
dotnet CycloneDX server/PermitControl.sln -o security-assessment/evidence
cargo install cargo-cyclonedx            # only if approved
cargo cyclonedx --manifest-path src-tauri/Cargo.toml
```

Evidence pointer: `security-assessment/evidence/sbom-summary.txt`
