# Synchronization Service Structural Cleanup Plan

Status: Closed (2026-12-17). The maintainer accepted [final closure](../../../docs/maintenance/final-closure-report.md) and Retired the [parent protocol](../../../docs/maintenance/cleanup-plan.md). Approved decisions are preserved. Implementation is recorded in the implementation report and the simplification report. This plan does not authorize a new cleanup pass.  
Scope: `sync-service/` only, under the [repository cleanup protocol](../../../docs/maintenance/cleanup-plan.md).  
Baseline: [codebase assessment](codebase-assessment.md), commit `c9caaf1bdb14d8c09ec5fef8107601f83f52f1d8`.

## 1. Approved decision register

All 15 decisions were approved by the maintainer. Approval authorizes only behavior-preserving cleanup within the stated conditions.

| ID | Approved direction | Cleanup disposition |
|---|---|---|
| SS-DEC-001 | Retain Worker concrete engine and Sync coordination ownership | Retain |
| SS-DEC-002 | Retain ambient tenant runtime; prefer explicit context long term | Defer redesign |
| SS-DEC-003 | Align Worker managed namespaces | Conditional on compatibility |
| SS-DEC-004 | Align Wizard folders and namespaces | Conditional on resource/bootstrapper compatibility |
| SS-DEC-005 | Defer cross-project SID/ACL consolidation | Retain copies |
| SS-DEC-006 | Remove only proven-safe unused code | Conditional |
| SS-DEC-007 | Rename engine, first-sync and photo async symbols | Conditional on compatibility |
| SS-DEC-008 | Seal eligible test classes by default | Conditional |
| SS-DEC-009 | Remove obsolete nested installer workflow after proof | Preserve active CI; conditional removal |
| SS-DEC-010 | Plan separate high-priority NuGet remediation | No dependency changes |
| SS-DEC-011 | Preserve credential fallback now; prefer tenant credentials subject to policy verification | Defer behavioral change |
| SS-DEC-012 | Align C# conventions with backend | Apply approved standards |
| SS-DEC-013 | Organize transport contracts within Worker | No new assembly/backend dependency |
| SS-DEC-014 | Preserve operational contracts | Mandatory |
| SS-DEC-015 | Establish MSI/Bundle compilation baseline where available | Mandatory attempt when safe; disclose blockers |

## 2. Execution batches

| Batch | Work | Verification gate |
|---|---|---|
| SS-B00 | Record branch/SHA/status; establish managed, safe-test, audit and package baseline | Record actual commands, identities, warnings, failures, exclusions and tooling gaps |
| SS-B01 | Align architecture and tenant documentation with actual behavior; distinguish target from implementation; correct inaccurate test guidance | Documentation evidence; no active workflow behavior changes |
| SS-B02 | File naming, imports, formatting, interface placement, intentional model grouping | Managed build and relevant safe tests; no generated/resource/SQL changes |
| SS-B03 | Safe encapsulation and eligible production/test sealing | Inheritance, test discovery, reflection and consumers; comparable builds/tests |
| SS-B04 | Approved engine, first-sync and photo method renames | DI, logging categories, test references, unchanged sync/background behavior |
| SS-B05 | Worker namespace mapping and alignment | Assembly/service identity, reflection, resources, logging, managed tests and packaging checks |
| SS-B06 | Wizard folder/namespace mapping and alignment | WinForms partial/resource discovery, global usings, bootstrapper/WiX compatibility, safe Wizard tests and packaging checks |
| SS-B07 | Organize Worker HTTP transport models; proven-safe removal including obsolete nested workflow | Type inventory, wire compatibility, consumer review, packaging, tooling and active CI unchanged |
| SS-B08 | Final managed, safe test, audit, compatibility and packaging verification | Compare with B00; report unverified areas and remaining exceptions |

Plan actual file-level changes before source implementation. Use small independently verifiable subgroups for B05–B07; if a task is blocked, document it and continue independent authorized work. Do not treat a successful build as proof of behavior equivalence.

## 3. Specific safeguards

- Keep `SyncScheduler`, `CoreDatabase(IConfiguration)` and test stand-ins (`NoOpSyncEngine`, `AllowAllTenantSyncEligibility`, `NoOpPersonPhotoSyncOrchestrator`) because existing tests use them. `UserLicenseActivation` and `CreateDefault` factories are only candidates after licensing, consumer, reflection, test and packaging proof; public surface removals require compatibility verification and separate approval if uncertain.
- Compare nested `sync-service/.github/workflows/installer.yml` against active root workflow and external tooling. Preserve unique documentation where useful. Remove only if proven obsolete; do not transfer behavior into active CI. Root workflow changes beyond explicitly approved comments require separate authorization. If root comment corrections are not authorized under scope, record them instead.
- Before namespace changes, inventory type-name-dependent log categories, resources, reflection, DI, serialized type identities and installer entry points. Preserve observable identifiers where required; defer unsafe renames rather than adding unauthorized shims.
- Before transport relocation, classify actual DTOs and dependencies, inspect consumers and capture comparable serialization evidence. Keep wire names, defaults, nullability, enums, routes, status/error behavior and validation unchanged. Do not modify backend/mobile sources.
- Preserve .NET 10, package versions, SQL scripts and grants, service/install identity, ProgramData/IPC contracts and all existing sync semantics. Do not change license behavior, AsyncLocal lifetime, photo scheduling, Cloud fallback, customer-default-currency processing or SID/ACL policies.

## 4. Verification baseline and safety

Assessment reports Debug/Release managed builds successful (8 NU1902/NU1903 warnings), Manager Release build successful, safe test counts Worker 162, Sync 15, Wizard 159, Management 21 (357 total; zero failures). NuGet audit failed on transitive `System.Security.Cryptography.Pkcs` 9.0.11 (GHSA-846f-f764-76mx and GHSA-2fmv-rv2c-59x7). Re-establish baseline at implementation start; historical results are not fresh evidence.

Use existing CI commands with safe equivalent filters. Exclude `PersonPhotoSqlServerWorkflowTests` and `LifecycleIntegrationTests` unless isolated resources and separate authorization are established. Unset opt-in variables are not sufficient proof of safety. Never access production data, install services, execute provisioning scripts or modify machine state. Inspect package build scripts before execution; only compile/package artifacts using local isolated resources, without installation, signing with production credentials, publishing or remote workflow dispatch. MSI/Bundle compilation was not established in the assessment; attempt baseline and final compilation if safe tooling/inputs are available, otherwise explicitly report the gap. Compare published layout and package identity where possible. Do not claim install/upgrade verification from compilation alone.

## 5. Deferred work and exit criteria

Maintain root known-issues register without overwriting concurrent additions. Keep vulnerability remediation planning separate and high priority; do not upgrade packages here. Other deferred work includes tenant runtime redesign, background photo lifetime investigation, credential policy verification, security helper consolidation, SQL/installer behavior changes, persistent history and existing test gaps.

Ready for acceptance when eligible tasks are complete, no new known regressions exist, protected contracts and operational identity are unchanged, deferred and blocked tasks are documented, and actual managed/test/package results and verification gaps are reported. Preserve historical assessment. Keep cleanup protocol and AGENTS references active until maintainer-approved ecosystem-wide completion; then remove temporary references from root and project AGENTS files and retire the cleanup plans.
