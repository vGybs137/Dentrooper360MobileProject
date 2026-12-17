# Synchronization Service Structural Standardization Implementation Plan

## 1. Document information

| Field | Value |
| --- | --- |
| Document | Synchronization service structural standardization implementation plan |
| Status | Historical. Execution is recorded in the implementation report. Not an authorization for new work. |
| Scope | `sync-service` only |
| Authority | Approved engineering standards and SS-DEC-001–015 override historical assessment recommendations |
| Approval | Maintainer authorized start of implementation; this plan is the execution record |
| Governing docs | Root `AGENTS.md`, `docs/engineering/principles.md`, `docs/maintenance/cleanup-plan.md`, `docs/maintenance/known-issues.md`; `sync-service/AGENTS.md`, `.editorconfig`, `docs/engineering/architecture.md`, `docs/engineering/coding-standards.md`, `docs/engineering/project-structure.md`, `docs/maintenance/cleanup-plan.md`, `docs/maintenance/codebase-assessment.md` |
| Source | Approved synchronization-service structural standardization plan, adapted for execution |
| Deliverable of this document | Actionable SS-B00–SS-B08 plan with a progress tracker |
| Final report | `sync-service/docs/maintenance/implementation-report.md` (written in SS-B08) |
| Assessment baseline | Commit `c9caaf1bdb14d8c09ec5fef8107601f83f52f1d8` (historical evidence only; SS-B00 re-establishes the live baseline). `sync-service/AGENTS.md` and `.editorconfig` now exist. |
| Planning inspection | Branch `refactor/codebase-standrization`, HEAD `70c45fbed38f695a8ae7c6b9e410c3417c3f55fc`, working tree clean at planning time. Planning inspection is not a substitute for SS-B00. Rename targets are not implemented. Worker namespaces still omit `.Worker`. Wizard UI still lives under `Wizard/`. `Clinic/Contracts` does not exist yet. |

Historical as of 2026-12-17. Later sentences that say not to retire the cleanup protocol describe this plan while it was running. The maintainer retired the protocol on 2026-12-17 by accepting `docs/maintenance/final-closure-report.md`. This plan is not an instruction to continue cleanup.

This plan executes the approved synchronization-service structural standardization in batches SS-B00–SS-B08. Work preserves observable behavior, operational contracts, and deferred defects. Batches run sequentially after this document is written. Do not commit, push, merge, or deploy. Do not retire the cleanup protocol or remove cleanup references from `AGENTS.md`.

## 2. Approved decisions

These decisions constrain every batch. Historical assessment recommendations apply only as qualified here.

| ID | Decision | Cleanup disposition |
| --- | --- | --- |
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

Additional cleanup-plan constraints that remain binding:

- Keep `SyncScheduler`, `CoreDatabase(IConfiguration)`, and test stand-ins (`NoOpSyncEngine`, `AllowAllTenantSyncEligibility`, `NoOpPersonPhotoSyncOrchestrator`) because existing tests use them. `UserLicenseActivation` and `CreateDefault` factories are removal candidates only after licensing, consumer, reflection, test, and packaging proof. Uncertain public-surface removals stay in place.
- Compare nested `sync-service/.github/workflows/installer.yml` against the active root workflow and external tooling. Preserve unique documentation where useful. Remove the nested workflow only if proven obsolete. Do not transfer nested behavior into active CI. Root workflow changes beyond explicitly approved comments require separate authorization. If root comment corrections are outside scope, record them.
- Before namespace changes, inventory type-name-dependent log categories, resources, reflection, DI, serialized type identities, and installer entry points. Preserve observable identifiers where required. Defer unsafe renames. Do not add unauthorized shims.
- Before transport relocation, classify actual DTOs and dependencies, inspect consumers, and capture comparable serialization evidence. Keep wire names, defaults, nullability, enums, routes, status/error behavior, and validation unchanged. Do not modify backend or mobile sources.
- Preserve .NET 10, package versions, SQL scripts and grants, service/install identity, ProgramData/IPC contracts, and existing sync semantics. Do not change license behavior, AsyncLocal lifetime, photo scheduling, Cloud fallback, customer-default-currency processing, or SID/ACL policies.
- Retain separate SID/ACL implementations (SS-DEC-005). Shared SID derivation is a future candidate only. Permission policies stay resource-specific. No shared Windows library is authorized.
- `TenantRuntimeAccessor` and its AsyncLocal scope stay during cleanup (SS-DEC-002). Explicit tenant execution context remains a deferred target. Background photo task lifetime remains an investigation, not a confirmed tenant leak. Do not replace ambient resolution or alter singleton registrations.
- Host configuration fallback stays (SS-DEC-011). Document actual Cloud credential resolution separately from intended policy. Do not change fallback.

## 3. Scope boundaries

In scope: documentation alignment, formatting and source organization, encapsulation, eligible sealing, approved engine/first-sync/photo naming, Worker namespace alignment, Wizard folder/namespace alignment, Worker HTTP transport organization, proven-safe unused-code removal, and final verification, all inside `sync-service`.

Out of scope for every batch:

- Bug or security fixes
- Sync algorithm, tenant execution, licensing, or credential-fallback changes
- .NET, SDK, dependency, or WiX version changes
- Service identity, installer identity, SQL scripts, permissions, provisioning, configuration formats, and IPC contracts
- New projects or unapproved patterns
- Deferred architecture: ambient tenant runtime redesign, SID/ACL consolidation, tenant DTO unification
- Backend or mobile edits
- Installer execution, SQL provisioning, service registration, and destructive machine operations
- Commits, pushes, merges, or deployment
- Retirement of the cleanup protocol or removal of cleanup references from `AGENTS.md`

Work stays inside `sync-service`, except newly discovered pre-existing findings recorded in `docs/maintenance/known-issues.md`. Recording a finding does not authorize remediation.

Protected identities to preserve:

- Worker assembly/executable `Dentrooper360SyncService` / `Dentrooper360SyncService.exe`
- `RootNamespace` `Dentrooper360SyncService`
- Service name `Dentrooper360SyncService`
- Wizard assembly/executable `Dentrooper360SyncService.Wizard`
- InternalsVisibleTo names
- Test project names
- MSI/Bundle output names and UpgradeCodes
- ProgramData paths
- IPC pipe `Dentrooper360SyncService.Management`
- JSON, SQL, and wire names

## 4. Execution model

1. This document is the approved execution plan and progress tracker.
2. Execute SS-B00 through SS-B08 sequentially. Routine re-approval is not required between batches.
3. If a high-risk subtask cannot establish equivalence, defer that subtask, record the reason, and continue independent authorized work.
4. After each batch:
   - Inspect the Git diff.
   - Verify architectural and operational compatibility.
   - Run the batch verification.
   - Compare results with the SS-B00 baseline.
   - Correct only regressions introduced by this work.
   - Update the tracker for that batch.
5. Preserve existing user and other-agent changes. Do not reset or overwrite unrelated work.
6. Do not claim a check passed without executing it or obtaining trustworthy evidence.

Allowed tracker statuses: `pending`, `in_progress`, `completed`, `blocked`, `deferred`.

```mermaid
flowchart TD
  B00[SS-B00 Baseline] --> B01[SS-B01 Docs]
  B01 --> B02[SS-B02 Organization]
  B02 --> B03[SS-B03 Encapsulation]
  B03 --> B04[SS-B04 Naming]
  B04 --> B05[SS-B05 Worker namespaces]
  B05 --> B06[SS-B06 Wizard organization]
  B06 --> B07[SS-B07 Transport and unused code]
  B07 --> B08[SS-B08 Final verification]
```

## 5. Verification commands

Run from `sync-service` unless noted. Use the same filters for every later comparison.

| Purpose | Command |
| --- | --- |
| SDK pin check | `dotnet --version` compared with root `global.json` (`10.0.402`, roll-forward disabled) |
| Debug build | `dotnet build Dentrooper360SyncService.slnx -c Debug --nologo` |
| Release build | `dotnet build Dentrooper360SyncService.slnx -c Release --nologo` |
| Worker safe tests | `dotnet test tests/Dentrooper360SyncService.Tests/Dentrooper360SyncService.Tests.csproj -c Release --nologo --filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"` |
| Sync tests | `dotnet test tests/Dentrooper360SyncService.Sync.Tests/Dentrooper360SyncService.Sync.Tests.csproj -c Release --nologo` |
| Wizard safe tests | `dotnet test tests/Dentrooper360SyncService.Wizard.Tests/Dentrooper360SyncService.Wizard.Tests.csproj -c Release --nologo --filter "FullyQualifiedName!~LifecycleIntegrationTests"` |
| Management tests | `dotnet test tests/Dentrooper360SyncService.Management.Tests/Dentrooper360SyncService.Management.Tests.csproj -c Release --nologo` |
| Manager Release | `dotnet build src/Dentrooper360SyncService.Manager/Dentrooper360SyncService.Manager.csproj -c Release --nologo` |
| Audit | `../.github/scripts/Invoke-NuGetVulnerabilityAudit.ps1 -Root . -OutputDirectory artifacts/audit` |
| MSI compile when tooling is available | `dotnet build src/Dentrooper360SyncService.Installer/Dentrooper360SyncService.Installer.wixproj -c Release --nologo` |
| Bundle compile when tooling and safe inputs are available | `dotnet build src/Dentrooper360SyncService.Bundle/Dentrooper360SyncService.Bundle.wixproj -c Release --nologo` |

Do not run `PersonPhotoSqlServerWorkflowTests` or `LifecycleIntegrationTests`. Do not execute installers, `Publish-Artifacts.ps1` against a live install, SQL provisioning, or service registration. Package compilation is allowed only as a local compile. Bundle build may download the Desktop Runtime redistributable if missing; that is packaging input retrieval, not installation. Signing must remain the existing optional path and must not use production credentials.

Historical assessment results, to be re-established rather than assumed: Debug/Release managed builds succeeded with NU1902/NU1903 for `System.Security.Cryptography.Pkcs` 9.0.11; safe tests 162 + 15 + 159 + 21; audit failed on GHSA-846f-f764-76mx and GHSA-2fmv-rv2c-59x7. A non-zero audit caused only by those known advisories is a baseline identity, not a cleanup regression.

Batch verification subsets:

- SS-B01: documentation review; no source build required unless docs generation is involved.
- SS-B02–SS-B04: Debug/Release managed builds, Manager Release, and safe tests for affected projects.
- SS-B05–SS-B07: the above plus MSI/Bundle compile when the SS-B00 package baseline succeeded.
- SS-B08: full SS-B00 command set, identity comparison, and `sync-service/docs/maintenance/implementation-report.md`.

## 6. SQL and lifecycle safety rules

`PersonPhotoSqlServerWorkflowTests` and `LifecycleIntegrationTests` stay excluded. Isolation is not established by dedicated resources, so the exclusion filters in section 5 apply to every later comparison.

Rules:

1. SS-B00 inspects `PersonPhotoSqlServerWorkflowTests` and `LifecycleIntegrationTests` and records the exclusion filters used for all later comparisons.
2. Do not run those classes unless isolated resources and separate authorization are established. Unset opt-in variables are not sufficient proof of safety.
3. Do not run database-destructive tests against an unverified SQL resource.
4. Do not access production resources.
5. Do not execute installers, provisioning scripts, or service registration. Do not modify machine state.
6. MSI/Bundle compilation is a local compile only. Do not claim install/upgrade verification from compilation alone.
7. If MSI/Bundle compilation cannot run safely, record the gap. Do not treat managed builds as installer verification.

Worker exclusion filter, recorded for later comparisons:

```text
--filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"
```

Wizard exclusion filter, recorded for later comparisons:

```text
--filter "FullyQualifiedName!~LifecycleIntegrationTests"
```

## 7. Overall acceptance criteria

The standardization is acceptable when:

- Eligible tasks are complete, or documented as deferred or blocked.
- No new known verification failures exist relative to the SS-B00 baseline.
- No intentional behavioral, contract, identity, SQL, installer, dependency, or deployment changes were made.
- Approved organization and standards are applied, or blocked groups are documented.
- Protected identities remain unchanged: service identity, InternalsVisibleTo, SQL scripts, IPC names, configuration formats, photo start still fire-and-forget, and Cloud fallback unchanged.
- Deferred findings, blockers, and verification limitations are recorded.
- Compatibility risks in section 17 were checked at the batches that introduce them.
- `sync-service/docs/maintenance/implementation-report.md` is written from executed verification.
- Installer compatibility is not declared from managed builds alone. MSI/Bundle compile results are disclosed separately from install/upgrade verification.
- The cleanup protocol remains Active, and `AGENTS.md` cleanup references remain in place. That was the state while this plan was running. The maintainer retired the root protocol on 2026-12-17.

Maintainers review completion. Sync-service-only completion does not retire the root cleanup protocol. That limit applied while this plan was the active execution record.

## 8. SS-B00 — Baseline verification

Status at plan write: pending. Depends on this approved plan.

Purpose: record the live managed, safe-test, audit, and MSI/Bundle compile baseline before source edits.

Tasks:

1. Record branch, HEAD, and working-tree status. Preserve existing changes.
2. Confirm current source still matches this inventory; note drift before edits.
3. Record SDK version against `global.json`.
4. Run Debug/Release solution builds, Manager Release build, four safe test commands, and the NuGet audit. Record exact commands, warning identities, pass/fail/skip counts, and audit findings.
5. Inspect `PersonPhotoSqlServerWorkflowTests` and `LifecycleIntegrationTests`. Isolation is not established by dedicated resources, so keep the exclusion filters in section 5 for all later comparisons.
6. Attempt MSI and Bundle compilation if WiX tooling and safe inputs are available. Record artifact names, versions, and failures. If compilation cannot run safely, record the gap. Do not treat managed builds as installer verification.
7. Record assembly names, executable names, versions, and InternalsVisibleTo identities for later comparison.

Planning-time inventory checkpoints to confirm before later edits:

- Rename targets are not implemented.
- Worker namespaces still omit `.Worker`.
- Wizard UI still lives under `Wizard/`.
- `Clinic/Contracts` does not exist yet.
- Assessment commit `c9caaf1bdb14d8c09ec5fef8107601f83f52f1d8` is historical. `sync-service/AGENTS.md` and `.editorconfig` now exist.

Acceptance: live baseline recorded with exclusions, warnings, failures, and tooling gaps. No source edits in this batch except writing/updating the plan tracker.

Verification: the commands in section 5. Record outcomes in the SS-B00 tracker entry.

## 9. SS-B01 — Documentation alignment

Status at plan write: pending. Depends on SS-B00.

Tasks:

1. Align [sync-service/docs/Synchronization-Service-Architecture.md](../Synchronization-Service-Architecture.md) with current implementation while marking remaining target-state statements as intended design:
   - Concrete engine lives in Worker and currently coordinates first sync, photos, pull, ack, and push.
   - Tenant handlers currently resolve the active tenant through `TenantRuntimeAccessor` AsyncLocal state. Explicit context remains a deferred target (SS-DEC-002).
   - `TenantSyncContext` currently carries customer, tenant code, and run id, without `CoreDatabaseContext`.
   - Run history is in-memory (`InMemorySyncStatusStore`).
   - License unavailability currently denies or skips according to implemented eligibility; do not describe unimplemented grace behavior as current.
2. Align [sync-service/docs/Tenant-Registry.md](../Tenant-Registry.md) with actual Cloud credential resolution: `TenantClinicSettingsResolver` uses a tenant Clinic API key when present and otherwise falls back to host `Clinic:ApiKey`. Keep ISSUE-023 deferred; do not change fallback behavior.
3. Correct inaccurate test guidance in [sync-service/tests/LifecycleTestMatrix.md](../../tests/LifecycleTestMatrix.md) only where it describes current commands or paths incorrectly. Do not change test execution.
4. Leave historical assessment text unchanged.
5. Do not edit root CI workflows. Comment drift in `.github/workflows/sync-service.yml` (SS-021) stays recorded; those files are outside `sync-service`.
6. Do not change nested workflow behavior in this batch.

Acceptance: operational docs distinguish current behavior from target design; no runtime, CI, or contract changes.

Verification: documentation review. No source build is required unless docs generation is involved.

## 10. SS-B02 — Formatting and source organization

Status at plan write: pending. Depends on SS-B01.

Tasks:

1. Extract person-photo interfaces into their own files, keeping names and members unchanged:
   - `IPersonPhotoSyncOrchestrator` from [PersonPhotoSyncOrchestrator.cs](../../src/Dentrooper360SyncService.Worker/Sync/Core/PersonPhotos/PersonPhotoSyncOrchestrator.cs)
   - `IPersonPhotoReader` from [SqlPersonPhotoReader.cs](../../src/Dentrooper360SyncService.Worker/Sync/Core/PersonPhotos/SqlPersonPhotoReader.cs)
   - `IPhotoSyncStateStore` from [FilePhotoSyncStateStore.cs](../../src/Dentrooper360SyncService.Worker/Sync/Core/PersonPhotos/FilePhotoSyncStateStore.cs)
2. Move `NoOpPersonPhotoSyncOrchestrator` to its own file. Keep the type; tests use it.
3. Split tightly coupled result records only when the file currently starts with the interface: `CoreAckSyncResult` and `CorePullSyncResult` may move to their own files. Keep names and members.
4. Keep intentional cohesive groups even when the filename matches the main type rather than the first declared type: `ClinicApiModels.cs`, `ClinicAuthModels.cs`, `ServiceDeployment.cs`, `LicenseEvaluation.cs`, `CoreFirstSyncState.cs`, `PersonPhotoBatchPlanner.cs`, `PhotoSyncState.cs`, `HostServiceConfig.cs`, `TenantModels.cs`, `InstallationDiagnostics.cs`, `ServiceLogCatalog.cs`, `SyncWindowsService.cs`, `ManagerWorkspace.cs`, `SyncStatusModels.cs`, `SetupRequest.cs`, `RuntimeCharacterizationTests.cs`, `ManagementIpcProtocol.cs`, `ManagerTheme.cs`.
5. Leave `ClinicApiModels.cs` and `ClinicAuthModels.cs` intact until SS-B07 transport organization.
6. Apply approved formatting only where needed: remove redundant usings, unused imports, trailing whitespace, and decorative comments with no useful information. Keep file-scoped namespaces, four-space indentation, Allman braces, and existing constructor styles. Do not mechanically convert constructors.
7. Do not edit generated, Designer, resource, SQL, WiX, or appsettings content except later authorized logging-filter updates in SS-B05.

Risks: accidental member or default changes while splitting files. Verify by comparing extracted members with originals.

Acceptance: interface files exist; cohesive groups remain; managed builds and relevant safe tests match SS-B00 identities.

Verification: Debug/Release managed builds, Manager Release, and safe tests for affected projects.

## 11. SS-B03 — Encapsulation and eligible type sealing

Status at plan write: pending. Depends on SS-B02.

Tasks:

1. Confirm production concrete types remain sealed. Do not seal static classes, interfaces, enums, or P/Invoke layout types.
2. Seal eligible unsealed test classes that have no inheritance, fixtures, or discovery requirement to remain unsealed:
   - Worker tests: `ClinicApiClientAuthTests`, `ClinicPullSyncEngineTests`, `CoreAuthSessionServiceTests`, `CoreFirstSyncSyncOrchestratorTests`, `CorePullAppointmentTests`, `CorePullPatientTests`, `CorePullPersonTests`, `CorePushSyncOrchestratorTests`, `FileCoreFirstSyncStateStoreTests`, `MultiTenantIsolationTests`, `PersistedSyncErrorTests`, `PersonPhotoSqlServerWorkflowTests`, `PersonPhotoSyncTests`, `Phase3PerformanceTests`, the seven public classes in `RuntimeCharacterizationTests.cs`, `SqlCorePushTableHandlerTests`, `SyncTableNamesTests`, `TenantRegistryTests`, `TenantResourceTests`.
   - Sync tests: `MultiTenantSchedulingTests`, `OrchestrationTests`, `SchedulingTests`.
   - Wizard tests: all 14 public test classes, including `LifecycleIntegrationTests` and `InstallerFileLogTests`.
   - Management tests are already sealed; leave them.
3. Encapsulation pass, conservative:
   - Tighten members that are public without an in-assembly or test need, when equivalence is clear.
   - Keep serialized DTO members, test hooks such as `PersonPhotoSyncOrchestrator.Clock`, InternalsVisibleTo surfaces, and `WindowsInstallationInspection` P/Invoke fields unchanged.
   - Do not convert public types to internal solely for uniformity. Public-surface reductions that are uncertain stay public.
4. Do not change constructors, lifetimes, or visibility required by DI, WinForms, or tests.

Acceptance: eligible test classes are sealed; discovery still finds the same tests; safe test counts match SS-B00; no inheritance or fixture breakage.

Verification: Debug/Release managed builds, Manager Release, and safe tests for affected projects.

## 12. SS-B04 — Engine and first-sync naming

Status at plan write: pending. Depends on SS-B03.

Approved renames from [project-structure.md](../engineering/project-structure.md):

- `ClinicPullSyncEngine` → `ClinicSyncEngine`, file `Sync/ClinicSyncEngine.cs`
- `CoreFirstSyncSyncOrchestrator` → `CoreFirstSyncOrchestrator`
- `ICoreFirstSyncSyncOrchestrator` → `ICoreFirstSyncOrchestrator`
- `CoreFirstSyncSyncResult` → `CoreFirstSyncResult`
- `IPersonPhotoSyncOrchestrator.Start` and implementations → `StartAsync`

Tasks:

1. Reconfirm no reflection, DI scanning by type name, or external CLR consumers. DI uses generic registration, which follows the renamed types.
2. Rename types and files; update `Program.cs`, engine constructor, tests, and current documentation names introduced or updated in SS-B01.
3. Rename test files/classes `ClinicPullSyncEngineTests` → `ClinicSyncEngineTests` and `CoreFirstSyncSyncOrchestratorTests` → `CoreFirstSyncOrchestratorTests`.
4. Rename `Start` to `StartAsync` on the interface, `PersonPhotoSyncOrchestrator`, `NoOpPersonPhotoSyncOrchestrator`, and test fakes including `RecordingPhotoSyncOrchestrator`. Update all call sites, including `PersonPhotoSqlServerWorkflowTests` source, without executing that class.
5. Preserve photo execution semantics: engine call remains fire-and-forget (`_ = photoSyncOrchestrator.StartAsync(...)`); `StartAsync` still returns the same `Task`; busy-gate still returns a completed task; background `Task.Run` behavior stays unchanged.
6. Accept `ILogger<T>` category text changes caused by the approved type renames. Preserve log message text, levels, and file format. Do not add compatibility shims.
7. Leave historical assessment names unchanged.

Risks: missed test fake; accidental await of photo start; category-string assertions if any exist. Search remaining old names after the rename.

Acceptance: old names absent from source except historical assessment; DI registrations compile; photo tests still express the same completion behavior; safe tests match SS-B00 counts.

Verification: Debug/Release managed builds, Manager Release, and safe tests for affected projects.

## 13. SS-B05 — Worker namespace alignment

Status at plan write: pending. Depends on SS-B04.

Preserve `AssemblyName`, executable name, `RootNamespace` `Dentrooper360SyncService`, InternalsVisibleTo, and service identity. Keep `Program.cs` as top-level statements with no namespace.

Target rule: handwritten Worker namespaces become `Dentrooper360SyncService.Worker` plus folder ownership.

### Worker namespace mapping

| Source | Namespace change |
| --- | --- |
| `Worker.cs` | `Dentrooper360SyncService` → `Dentrooper360SyncService.Worker` |
| `Clinic/*` | `Dentrooper360SyncService.Clinic` → `Dentrooper360SyncService.Worker.Clinic` |
| `Clinic/Auth/*` | → `Dentrooper360SyncService.Worker.Clinic.Auth` |
| `Configuration/*` | → `Dentrooper360SyncService.Worker.Configuration` |
| `Configuration/Tenant/*` | → `Dentrooper360SyncService.Worker.Configuration.Tenant` |
| `Cryptography/*` | → `Dentrooper360SyncService.Worker.Cryptography` |
| `Data/*` | → `Dentrooper360SyncService.Worker.Data` |
| `Licensing/*` and subfolders | → `Dentrooper360SyncService.Worker.Licensing` plus current subfolder segments |
| `Logging/*` | → `Dentrooper360SyncService.Worker.Logging` |
| `Management/ManagementIpcHostedService.cs` | `Dentrooper360SyncService.Ipc` → `Dentrooper360SyncService.Worker.Management` |
| `Tenant/*` | → `Dentrooper360SyncService.Worker.Tenant` |
| `Sync/ClinicSyncEngine.cs` and `Sync/PersistedSyncError.cs` | → `Dentrooper360SyncService.Worker.Sync` |
| `Sync/Common/Tables/*` | → `Dentrooper360SyncService.Worker.Sync.Common.Tables` |
| `Sync/Core/**` | → `Dentrooper360SyncService.Worker.Sync.Core` plus current folder segments |

Subtasks:

- SS-B05.1: Write the mapping into the tracker and inventory remaining `using` / namespace references, including tests.
- SS-B05.2: Align non-Sync Worker folders and `Worker.cs`; update usings in Worker and Worker tests.
- SS-B05.3: Align Worker `Sync` folders; update usings. Keep Sync-project namespaces (`Dentrooper360SyncService.Sync.Scheduling`, `.Engine`, and similar) unchanged.
- SS-B05.4: Update `Program.cs` usings. Update [appsettings.Development.json](../../src/Dentrooper360SyncService.Worker/appsettings.Development.json) category filter `Dentrooper360SyncService.Licensing` to `Dentrooper360SyncService.Worker.Licensing` so development log filtering stays equivalent. Installed payload already excludes this file.
- SS-B05.5: Verify assembly/service identity, InternalsVisibleTo, DI compilation, logging format, and absence of remaining old Worker namespaces except `RootNamespace` and generated files.

Logging categories from `ILogger<T>` will include the new namespaces and will appear in rolling file logs. Treat that as the approved namespace alignment, not a message-contract change. Manager log viewing lists files, not category contracts. No reflection by namespace was found.

Acceptance: Worker types use `.Worker` namespaces; Sync project namespaces unchanged; identity properties unchanged; safe tests match SS-B00; package compile still produces the same executable names if the SS-B00 package baseline succeeded.

Verification: Debug/Release managed builds, Manager Release, safe tests for affected projects, and MSI/Bundle compile when the SS-B00 package baseline succeeded.

## 14. SS-B06 — Wizard organization and namespace alignment

Status at plan write: pending. Depends on SS-B05.

Pre-move facts: UI types are handwritten, not Designer partials, and have no `.resx`. WiX references `Dentrooper360SyncService.Wizard.exe`, not CLR type names. Tests resolve UI types through global usings. `sql/` stays in place.

Keep Application, Connection, Maintenance, Provisioning, Silent, Validation, `Program.cs`, and `sql/` in current folders. Do not move `Application/Session` into Presentation. Do not create unapproved folder names; place layout, overlay, database-flow, and prerequisite UI under the approved Presentation folders.

### Wizard file-level mapping

| Source | Destination |
| --- | --- |
| `Wizard/WizardSetup.cs` | `Presentation/Forms/WizardSetup.cs` |
| `Wizard/Form/SetupWizardForm.cs` | `Presentation/Forms/SetupWizardForm.cs` |
| `Wizard/Form/Layout/WizardFrame.cs` | `Presentation/Forms/WizardFrame.cs` |
| `Wizard/Form/Layout/WizardNavigation.cs` | `Presentation/Forms/WizardNavigation.cs` |
| `Wizard/Form/Layout/WizardPage.cs` | `Presentation/Forms/WizardPage.cs` |
| `Wizard/Form/Layout/NamePicker.cs` | `Presentation/Forms/NamePicker.cs` |
| `Wizard/Form/Overlays/MaintenanceOverlay.cs` | `Presentation/Forms/MaintenanceOverlay.cs` |
| `Wizard/Form/Overlays/UpgradeOverlay.cs` | `Presentation/Forms/UpgradeOverlay.cs` |
| `Wizard/Form/Overlays/UninstallOverlay.cs` | `Presentation/Forms/UninstallOverlay.cs` |
| `Wizard/Form/Overlays/WizardMaintenanceFlow.cs` | `Presentation/Forms/WizardMaintenanceFlow.cs` |
| `Wizard/Form/Pages/WelcomePage.cs` | `Presentation/Pages/WelcomePage.cs` |
| `Wizard/Form/Pages/PrerequisitesPage.cs` | `Presentation/Pages/PrerequisitesPage.cs` |
| `Wizard/Form/Pages/LocationPage.cs` | `Presentation/Pages/LocationPage.cs` |
| `Wizard/Form/Pages/ModePage.cs` | `Presentation/Pages/ModePage.cs` |
| `Wizard/Form/Pages/DatabasePage.cs` | `Presentation/Pages/DatabasePage.cs` |
| `Wizard/Form/Pages/ProvisionPage.cs` | `Presentation/Pages/ProvisionPage.cs` |
| `Wizard/Form/Pages/ReadyPage.cs` | `Presentation/Pages/ReadyPage.cs` |
| `Wizard/Form/Pages/ProgressPage.cs` | `Presentation/Pages/ProgressPage.cs` |
| `Wizard/Form/Pages/FinishedPage.cs` | `Presentation/Pages/FinishedPage.cs` |
| `Wizard/Form/Pages/WizardPages.cs` | `Presentation/Pages/WizardPages.cs` |
| `Wizard/Form/Pages/WizardCommit.cs` | `Presentation/Pages/WizardCommit.cs` |
| `Wizard/Form/Pages/InstallSummary.cs` | `Presentation/Pages/InstallSummary.cs` |
| `Wizard/Form/Database/WizardDatabaseFlow.cs` | `Presentation/Pages/WizardDatabaseFlow.cs` |
| `Wizard/Form/Prerequisites/MachinePrerequisites.cs` | `Presentation/Pages/MachinePrerequisites.cs` |
| `Wizard/Session/CoreDatabaseConfigurationSession.cs` | `Presentation/Session/CoreDatabaseConfigurationSession.cs` |

Namespace rule: follow folder ownership, including intermediate folders.

- Presentation files: `Dentrooper360SyncService.Wizard.Presentation.Forms`, `.Pages`, `.Session`
- `Application/Session/*`: `Dentrooper360SyncService.Wizard.Application.Session`
- `Connection/Browse|Odbc|Test`: include those folder segments
- `Maintenance`, `Provisioning`, `Silent`, `Validation` subfolders: include intermediate folder segments
- Root `Program.cs` stays `Dentrooper360SyncService.Wizard`

Subtasks:

- SS-B06.1: Record the mapping in the tracker and confirm no Designer/resource/WiX type-name bindings appeared since planning.
- SS-B06.2: Move the mapped UI files; leave type names unchanged.
- SS-B06.3: Align namespaces for moved UI types and remaining Wizard folders.
- SS-B06.4: Update [GlobalUsings.cs](../../src/Dentrooper360SyncService.Wizard/GlobalUsings.cs) and Wizard test global usings so existing unqualified references still compile. Update any explicit usings.
- SS-B06.5: Remove emptied `Wizard/` folders. Confirm `sql/` path helpers in package contract tests still resolve `src/Dentrooper360SyncService.Wizard/sql`.
- SS-B06.6: Build Wizard, run safe Wizard tests, and compile MSI/Bundle if the SS-B00 package baseline succeeded. Confirm executable name and `sql` output copy remain unchanged.

Acceptance: mapped files live under Presentation; namespaces follow folders; bootstrapper executable identity unchanged; safe Wizard tests match SS-B00; `SetupWizardForm` and `CoreDatabaseConfigurationSession` remain discoverable by tests.

Verification: Debug/Release managed builds, Manager Release, safe tests for affected projects, and MSI/Bundle compile when the SS-B00 package baseline succeeded.

## 15. SS-B07 — Transport model organization and proven-safe unused-code removal

Status at plan write: pending. Depends on SS-B06.

### Transport classification

Move pure Clinic HTTP models into Worker `Clinic/Contracts`, using post-SS-B05 namespaces `Dentrooper360SyncService.Worker.Clinic.Contracts` plus family folders. Keep wire names, defaults, nullability, attributes, and mutability unchanged. Do not add backend project references or a new assembly.

Move:

| Family | Types | Destination |
| --- | --- | --- |
| Common | `ClinicApiResponse<T>`, `ClinicApiError`, `SyncTableChanges` | `Clinic/Contracts/` or `Clinic/Contracts/Common/` |
| Auth HTTP | `VerifyCustomerResponse`, `RefreshRequest`, `RefreshResponse` | `Clinic/Contracts/Auth/` |
| Pull | `CorePullRequest`, `CorePullResponse`; also `CorePullPersonPayload`, `CorePullPatientPayload`, `CorePullAppointmentPayload` because they are pull JSON shapes | `Clinic/Contracts/Pull/` |
| Push | `CorePushRequest`, `CorePushResponse` | `Clinic/Contracts/Push/` |
| FirstSync | `CoreFirstSyncRequest`, `CoreFirstSyncResponse` | `Clinic/Contracts/FirstSync/` |
| PersonPhotos | `PersonPhotoSyncRequest`, `PersonPhotoSyncItem`, `PersonPhotoSyncResponse` | `Clinic/Contracts/PersonPhotos/` |
| Ack | `CoreAckRequest`, `CoreAckResponse`, `CoreAckCreatedIdentity`, `CoreAckIssue` | `Clinic/Contracts/Ack/` |

Keep in current owners:

- `ClinicHttpResult<T>` client result wrapper
- `ClinicSettings`, `TenantClinicSettings`, `ClinicEndpoint`
- `CoreAuthPersistedRefresh`, `CoreAuthSessionResult`, `CoreAuthTokenResult`
- Installed configuration and tenant DTOs
- First-sync and photo checkpoint state
- Pull rows, batches, apply results, SQL mappings, handlers, orchestrators
- IPC and ProgramData contracts

One public type per file after the split, except a cohesive photo request/item pair may remain together if that is clearer; prefer one type per file.

Subtasks:

- SS-B07.1: Inventory consumers and capture serialization evidence: JSON property names, attributes, defaults, and nullability.
- SS-B07.2: Move common, auth, pull request/response, and pull payloads.
- SS-B07.3: Move push, first-sync, photo, and ack models.
- SS-B07.4: Update usings/namespaces; remove emptied `ClinicApiModels.cs` / `ClinicAuthModels.cs` if no types remain.
- SS-B07.5: Compare relocated type bodies with pre-move sources, ignoring usings, namespaces, and blank lines.

### Unused-code removal

Re-prove absence of consumers, including tests, reflection, licensing, configuration, and packaging. Preserve uncertain items.

Remove only if proof still holds:

- [UserLicenseActivation.cs](../../src/Dentrooper360SyncService.Worker/Licensing/Activation/UserLicenseActivation.cs) (ISSUE-027 / SS-014). Keep `IClientLicenseValidator` and `ClientLicenseValidator`.
- `CorePushTableHandlers.CreateDefault` and `CoreFirstSyncTableHandlers.CreateDefault`. Keep `Registrations`.

Retain, as required by the cleanup plan:

- `SyncScheduler` (used by tests)
- `CoreDatabase(IConfiguration)` (explicit keep)
- `NoOpSyncEngine`, `AllowAllTenantSyncEligibility`, `NoOpPersonPhotoSyncOrchestrator`
- `IClientLicenseValidator`

Nested workflow [sync-service/.github/workflows/installer.yml](../../.github/workflows/installer.yml): remove only after confirming GitHub Actions does not load nested project workflows and the root installer workflow is the active packaging entry. Do not copy nested behavior into active CI. Do not edit root workflows.

Acceptance: transport types live under `Clinic/Contracts`; serialization evidence matches; retained unused candidates remain; proven-unused items removed; no backend references; safe tests match SS-B00.

Verification: Debug/Release managed builds, Manager Release, safe tests for affected projects, and MSI/Bundle compile when the SS-B00 package baseline succeeded.

## 16. SS-B08 — Final verification

Status at plan write: pending. Depends on SS-B07.

Tasks:

1. Inspect the full diff for behavior, contract, identity, SQL, installer, and unrelated changes.
2. Re-run the full SS-B00 command set with the same exclusions.
3. Compare warnings, test counts, audit findings, assembly/executable names, versions, and package identities with SS-B00.
4. Confirm protected boundaries: service identity, InternalsVisibleTo, SQL scripts unchanged, IPC names unchanged, configuration formats unchanged, photo start still fire-and-forget, Cloud fallback unchanged.
5. Write [sync-service/docs/maintenance/implementation-report.md](implementation-report.md) covering completed batches, final organization, namespace and contract relocation results, initial versus final verification, operational compatibility, deferred findings, blocked tasks, and verification limitations.
6. Do not declare installer compatibility fully verified from managed builds alone. Disclose MSI/Bundle compile results separately from install/upgrade verification.
7. Leave the cleanup protocol Active and `AGENTS.md` cleanup references in place.

Acceptance: eligible tasks complete or documented as deferred/blocked; no new known regressions versus SS-B00; report written.

Verification: full SS-B00 command set, identity comparison, and the implementation report.

## 17. Compatibility risks and deferrals

- Namespace and type renames change `ILogger<T>` category text in operator logs. This is an accepted consequence of SS-DEC-003 and SS-DEC-007. Message text and log format stay the same.
- Public unused-type removal is allowed only after consumer proof. If proof is incomplete, keep the item and record it.
- If MSI/Bundle compilation is unavailable, record the gap and continue managed verification.
- Deferred and not to be implemented: ISSUE-017 through ISSUE-029, ambient tenant redesign, photo lifetime investigation, SID/ACL consolidation, dependency upgrades, and customer-default-currency processing.

## 18. Newly discovered findings

Record any additional pre-existing defects in the root known-issues register without fixing them. Planning inspection did not confirm a new defect beyond the existing register, except documentation drift already covered by SS-B01 and ISSUE-023.

## 19. Progress tracker

Each batch records status (`pending`, `in_progress`, `completed`, `blocked`, `deferred`), files changed, verification commands and outcomes, blockers, and deferred work.

### write-plan — Write approved plan and tracker

| Field | Value |
| --- | --- |
| Status | completed |
| Files changed | `sync-service/docs/maintenance/implementation-plan.md` |
| Verification commands and outcomes | Documentation write only. No build, test, installer, or SQL commands were required for this todo. The approved plan was read in full and adapted into this file. |
| Blockers | None |
| Deferred work | None |

### SS-B00 — Baseline verification

| Field | Value |
| --- | --- |
| Status | completed |
| Files changed | `sync-service/docs/maintenance/implementation-plan.md` only. No application source, tests, SQL, WiX, CI, or other projects were edited. |
| Verification commands and outcomes | Recorded in the SS-B00 baseline record below. Commands ran from `sync-service` on 2026-12-17. |
| Blockers | None. The NuGet audit exit code 1 is the known `System.Security.Cryptography.Pkcs` 9.0.11 baseline. |
| Deferred work | None. `PersonPhotoSqlServerWorkflowTests` and `LifecycleIntegrationTests` stay excluded for later comparisons. |

#### SS-B00 baseline record

Branch `refactor/codebase-standrization`. HEAD `70c45fbed38f695a8ae7c6b9e410c3417c3f55fc`. The branch was up to date with `origin/refactor/codebase-standrization`.

Working tree at capture, before the builds: no staged or modified tracked files. Untracked files preserved:

- `mobile-app/docs/maintenance/implementation-plan.md`
- `sync-service/docs/maintenance/implementation-plan.md`

After the commands, `mobile-app/package.json` was also modified (adds `typecheck` and `lint:ci` scripts, and `engines` node `24.22.1` / npm `11.19.1`). This batch did not edit that file. It was left in place.

SDK: `dotnet --version` exited 0 and printed `10.0.402`. Root `global.json` pins SDK `10.0.402`, `rollForward` `disable`, `allowPrerelease` `false`.

Inventory checkpoints match the plan. No source drift:

- Rename targets are unimplemented. Source still has `ClinicPullSyncEngine`, `CoreFirstSyncSyncOrchestrator`, `ICoreFirstSyncSyncOrchestrator`, and `CoreFirstSyncSyncResult`. `ClinicSyncEngine`, `CoreFirstSyncOrchestrator`, `ICoreFirstSyncOrchestrator`, and `CoreFirstSyncResult` are absent.
- Worker namespaces omit `.Worker`. Sample namespaces remain `Dentrooper360SyncService`, `Dentrooper360SyncService.Sync`, `Dentrooper360SyncService.Clinic`, and `Dentrooper360SyncService.Licensing`. A search for `namespace Dentrooper360SyncService.Worker` returned no matches.
- Person-photo `Start` remains on `IPersonPhotoSyncOrchestrator`, `NoOpPersonPhotoSyncOrchestrator`, and `PersonPhotoSyncOrchestrator`. The only `StartAsync` hits are host `worker.StartAsync` in `RuntimeCharacterizationTests`.
- Wizard UI remains under `Wizard/` (25 `.cs` files). `Presentation/` has no `.cs` files.
- `Clinic/Contracts` source files are absent.
- `sync-service/AGENTS.md` and `sync-service/.editorconfig` are present. Assessment commit `c9caaf1bdb14d8c09ec5fef8107601f83f52f1d8` stays historical.

Excluded tests were inspected and were not executed. Isolation is not established by dedicated resources, so these filters stay in force for every later comparison:

```text
--filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"
--filter "FullyQualifiedName!~LifecycleIntegrationTests"
```

`PersonPhotoSqlServerWorkflowTests` creates database `Dentrooper360_Core_PhotoTest`, deploys procedures, and seeds 50,000 persons. `LifecycleIntegrationTests` is category Integration and calls `CoreSql.Provision` against paths under `C:\ProgramData\Dentrooper360`. Installers, SQL provisioning, service registration, and `Publish-Artifacts.ps1` were not run.

Identity captured from project files and the Release outputs, for later comparison:

| Item | Identity |
| --- | --- |
| Worker `AssemblyName` | `Dentrooper360SyncService` |
| Worker executable | `Dentrooper360SyncService.exe` |
| Worker `RootNamespace` | `Dentrooper360SyncService` |
| Worker `Version` | `1.0.2` (built FileVersion `1.0.2.0`, ProductVersion `1.0.2+70c45fbed38f695a8ae7c6b9e410c3417c3f55fc`) |
| Worker `InternalsVisibleTo` | `Dentrooper360SyncService.Tests` |
| Wizard `AssemblyName` | `Dentrooper360SyncService.Wizard` |
| Wizard executable | `Dentrooper360SyncService.Wizard.exe` |
| Wizard `Version` | `1.0.2` (built FileVersion `1.0.2.0`, ProductVersion `1.0.2+70c45fbed38f695a8ae7c6b9e410c3417c3f55fc`) |
| Wizard `InternalsVisibleTo` | `Dentrooper360SyncService.Wizard.Tests` |
| Service name | `Dentrooper360SyncService` (`Program.cs`, `Package.wxs`, `SyncServicePaths.WindowsServiceName`, `CoreSql.WindowsServiceName`) |

Command outcomes. Warning identity for every NU1902/NU1903 line is `System.Security.Cryptography.Pkcs` 9.0.11: NU1902 is GHSA-2fmv-rv2c-59x7 (moderate); NU1903 is GHSA-846f-f764-76mx (high). Solution builds report those warnings on `Dentrooper360SyncService.Worker.csproj` and `Dentrooper360SyncService.Tests.csproj`.

| Command | Exit | Warnings | Result |
| --- | --- | --- | --- |
| `dotnet build Dentrooper360SyncService.slnx -c Debug --nologo` | 0 | 8 (NU1902 and NU1903, as above). 0 errors. Elapsed 00:00:40.19. | Build succeeded. |
| `dotnet build Dentrooper360SyncService.slnx -c Release --nologo` | 0 | 8 (same NU1902/NU1903 identities). 0 errors. Elapsed 00:00:19.03. | Build succeeded. |
| `dotnet test tests/Dentrooper360SyncService.Tests/Dentrooper360SyncService.Tests.csproj -c Release --nologo --filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"` | 0 | 8 log lines, NU1902 and NU1903 on Worker and Tests. No other warning codes. | Failed 0, Passed 162, Skipped 0, Total 162. Duration 1 s. |
| `dotnet test tests/Dentrooper360SyncService.Sync.Tests/Dentrooper360SyncService.Sync.Tests.csproj -c Release --nologo` | 0 | None in the log. | Failed 0, Passed 15, Skipped 0, Total 15. Duration 391 ms. |
| `dotnet test tests/Dentrooper360SyncService.Wizard.Tests/Dentrooper360SyncService.Wizard.Tests.csproj -c Release --nologo --filter "FullyQualifiedName!~LifecycleIntegrationTests"` | 0 | None in the log. | Failed 0, Passed 159, Skipped 0, Total 159. Duration 1 s. |
| `dotnet test tests/Dentrooper360SyncService.Management.Tests/Dentrooper360SyncService.Management.Tests.csproj -c Release --nologo` | 0 | None in the log. | Failed 0, Passed 21, Skipped 0, Total 21. Duration 1 s. |
| `dotnet build src/Dentrooper360SyncService.Manager/Dentrooper360SyncService.Manager.csproj -c Release --nologo` | 0 | 0 warnings, 0 errors. Elapsed 00:00:02.02. | Build succeeded. |
| `powershell -NoProfile -File ../.github/scripts/Invoke-NuGetVulnerabilityAudit.ps1 -Root . -OutputDirectory artifacts/audit` | 1 | Audit findings, not a compile warning. | 4 findings, all `System.Security.Cryptography.Pkcs` 9.0.11: high GHSA-846f-f764-76mx and moderate GHSA-2fmv-rv2c-59x7, each on Worker and on `Dentrooper360SyncService.Tests`. Packages were not changed. This exit code is the baseline identity. |
| `dotnet build src/Dentrooper360SyncService.Installer/Dentrooper360SyncService.Installer.wixproj -c Release --nologo` | 0 | 4 (Worker NU1902 and NU1903, each emitted twice). 0 errors. Elapsed 00:00:31.41. | Local compile succeeded. Output `src/Dentrooper360SyncService.Installer/bin/Release/Dentrooper360SyncService.msi`. MSI Property table: ProductName `Dentrooper 360 Synchronization Service`, ProductVersion `1.0.2`, UpgradeCode `{6F1C2A84-9B37-4E5D-A1C8-3D7E9F0B2A46}`. Authenticode certificate is not configured, so the published `Dentrooper360SyncService.exe`, `Dentrooper360SyncService.Manager.exe`, and the MSI were left unsigned. |
| `dotnet build src/Dentrooper360SyncService.Bundle/Dentrooper360SyncService.Bundle.wixproj -c Release --nologo` | 0 | 4 (Worker NU1902 and NU1903, each emitted twice). 0 errors. Elapsed 00:00:45.94. | Local compile succeeded. Output `src/Dentrooper360SyncService.Bundle/bin/Release/Dentrooper360SyncServiceSetup.exe`, FileVersion `1.0.2`, ProductVersion `1.0.2`, left unsigned because the Authenticode certificate is not configured. The log contains no redistributable download. The pinned `windowsdesktop-runtime-10.0.9-win-x64.exe` was already present under `src/Dentrooper360SyncService.Bundle/obj/Release/redist` (last write 2026-11-19). |

Package baseline: WiX tooling compiled both the MSI and the Bundle. That is local compilation only. Install and upgrade behavior remain unverified. Later SS-B05–SS-B07 package checks can use this successful compile baseline. Signing stayed on the existing optional path and used no production credentials.

### SS-B01 — Documentation alignment

| Field | Value |
| --- | --- |
| Status | completed |
| Files changed | `sync-service/docs/Synchronization-Service-Architecture.md`; `sync-service/docs/Tenant-Registry.md`; `sync-service/tests/LifecycleTestMatrix.md`; `sync-service/docs/maintenance/implementation-plan.md`. No application source, tests, SQL, WiX, CI, dependencies, or projects outside these documentation files were edited. |
| Verification commands and outcomes | Documentation review only. No build, test, audit, MSI, or Bundle command was run. SS-B01 does not require a source build. The review compared the edited docs with `ClinicPullSyncEngine`, `TenantSyncContext`, `TenantRuntimeAccessor`, `TenantScopedCoreDatabase`, `ClinicApiClient`, `InMemorySyncStatusStore`, `TenantLicenseSyncEligibility`, `LicenseResultCache`, `TenantClinicSettingsResolver`, `FileTenantRegistry`, and the Wizard test traits. |
| Blockers | None |
| Deferred work | ISSUE-023 stays deferred. Host `Clinic:ApiKey` fallback was documented and not changed. SS-DEC-002 explicit tenant context stays deferred. Root `.github/workflows/sync-service.yml` comment drift (SS-021) was not edited because that file is outside `sync-service`. Nested `sync-service/.github/workflows/installer.yml` was not changed. `sync-service/docs/maintenance/codebase-assessment.md` was not edited. |

Aligned in this batch:

- **Engine and scheduling (current).** Worker `ClinicSyncEngine` implements Sync `ISyncEngine` and coordinates first sync (`CoreFirstSyncOrchestrator`), non-awaited person-photo `StartAsync`, pull, acknowledgement when pull returns changes, and push. `MultiTenantSyncScheduler` and `TenantSyncCoordinator` stay in Sync. SS-B01 reviewed the previous names `ClinicPullSyncEngine`, `CoreFirstSyncSyncOrchestrator`, and `Start`. SS-B04 renamed them. The photo call remains discarded (`_ = photoSyncOrchestrator.StartAsync(...)`).
- **Tenant context (current versus intended).** `TenantSyncContext` is customer id, tenant code, and run id, without `CoreDatabaseContext`. Handlers resolve the active tenant through `TenantRuntimeAccessor` AsyncLocal state. The richer context diagram is labeled intended design. SS-DEC-002 remains deferred. Runtime was not changed.
- **Run history (current versus intended).** `InMemorySyncStatusStore` keeps run history in process memory (default 100 entries) and does not survive process restart. First-sync and person-photo checkpoints remain separate files. Durable run recovery is labeled intended design.
- **License unavailability (current).** `Unavailable` denies with `License validation is temporarily unavailable.` and the scheduler skips the tenant. Only a valid result is cached for five minutes. A grace period that would allow sync during unavailability is labeled not implemented.
- **Cloud Clinic credentials (current versus intended).** `TenantClinicSettingsResolver` uses a tenant Clinic API key when `clinic-api-secret.bin` is present and otherwise falls back to host `Clinic:ApiKey`. The same resolver falls back from a missing or rejected tenant URL to `Clinic:BaseUrl`. ISSUE-023 stays deferred.
- **Lifecycle test commands.** Commands are documented from the `sync-service` directory. `Category=Unit` selects only `LifecyclePolicyTests` and `InstallerFileLogTests`. `Category!=Integration` is the filter that includes uncategorized Wizard tests and excludes `LifecycleIntegrationTests`. No opt-in guard was added and no test was executed.

### SS-B02 — Formatting and source organization

| Field | Value |
| --- | --- |
| Status | completed |
| Files changed | Created `IPersonPhotoSyncOrchestrator.cs`, `IPersonPhotoReader.cs`, `IPhotoSyncStateStore.cs`, and `NoOpPersonPhotoSyncOrchestrator.cs` under `sync-service/src/Dentrooper360SyncService.Worker/Sync/Core/PersonPhotos/`. Created `CoreAckSyncResult.cs` under `Sync/Core/Ack/Orchestration/` and `CorePullSyncResult.cs` under `Sync/Core/Pull/Orchestration/`. Edited `PersonPhotoSyncOrchestrator.cs`, `SqlPersonPhotoReader.cs`, `FilePhotoSyncStateStore.cs`, `ICoreAckSyncOrchestrator.cs`, `ICorePullSyncOrchestrator.cs`, and this tracker. |
| Verification commands and outcomes | Recorded in the SS-B02 verification record below. Commands ran from `sync-service` on 2026-12-17. Results match the SS-B00 warning identities and safe-test counts. |
| Blockers | None |
| Deferred work | None. Cohesive groups and later-batch renames, namespace moves, Wizard moves, transport moves, sealing, and unused-code removal were not done. |

#### SS-B02 verification record

Extracted types keep their original namespaces, accessibility, and member signatures. `ICorePullSyncOrchestrator.cs` no longer imports `Dentrooper360SyncService.Sync.Core.Pull.Context`; that using moved with `CorePullSyncContext` onto `CorePullSyncResult`. Photo operational XML docs, including the command-timeout budget comment, stayed on the concrete types. The Git diff of the edited source files is limited to those removals and the redundant using. No behavior, default, nullability, serialization, or log-message change was introduced. No regression required a correction.

Left intact: `ClinicApiModels.cs`, `ClinicAuthModels.cs`, `ServiceDeployment.cs`, `LicenseEvaluation.cs`, `CoreFirstSyncState.cs`, `PersonPhotoBatchPlanner.cs`, `PhotoSyncState.cs`, `HostServiceConfig.cs`, `TenantModels.cs`, `InstallationDiagnostics.cs`, `ServiceLogCatalog.cs`, `SyncWindowsService.cs`, `ManagerWorkspace.cs`, `SyncStatusModels.cs`, `SetupRequest.cs`, `RuntimeCharacterizationTests.cs`, `ManagementIpcProtocol.cs`, `ManagerTheme.cs`. `ClinicPullSyncEngine`, `CoreFirstSyncSync*` types, and person-photo `Start` were not renamed. Namespaces were not changed to add `.Worker`. Wizard files were not moved. HTTP DTOs were not moved into `Clinic/Contracts`. Test classes were not sealed. Unused code was not removed.

`PersonPhotoSqlServerWorkflowTests` and `LifecycleIntegrationTests` were not run. Installers, SQL, package builds, and the NuGet audit were not run. Packages and warning suppressions were not changed.

Warning identity for every NU1902/NU1903 line remains `System.Security.Cryptography.Pkcs` 9.0.11: NU1902 is GHSA-2fmv-rv2c-59x7 (moderate); NU1903 is GHSA-846f-f764-76mx (high). Solution builds report those warnings on `Dentrooper360SyncService.Worker.csproj` and `Dentrooper360SyncService.Tests.csproj`.

| Command | Exit | Warnings | Result |
| --- | --- | --- | --- |
| `dotnet build Dentrooper360SyncService.slnx -c Debug --nologo` | 0 | 8 (NU1902 and NU1903, as above). 0 errors. Elapsed 00:00:27.56. | Build succeeded. Matches SS-B00. |
| `dotnet build Dentrooper360SyncService.slnx -c Release --nologo` | 0 | 8 (same NU1902/NU1903 identities). 0 errors. Elapsed 00:00:14.12. | Build succeeded. Matches SS-B00. |
| `dotnet test tests/Dentrooper360SyncService.Tests/Dentrooper360SyncService.Tests.csproj -c Release --nologo --filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"` | 0 | 8 log lines, NU1902 and NU1903 on Worker and Tests. No other warning codes. | Failed 0, Passed 162, Skipped 0, Total 162. Duration 1 s. Matches SS-B00. |
| `dotnet test tests/Dentrooper360SyncService.Sync.Tests/Dentrooper360SyncService.Sync.Tests.csproj -c Release --nologo` | 0 | None in the log. | Failed 0, Passed 15, Skipped 0, Total 15. Duration 608 ms. Matches SS-B00. |
| `dotnet test tests/Dentrooper360SyncService.Wizard.Tests/Dentrooper360SyncService.Wizard.Tests.csproj -c Release --nologo --filter "FullyQualifiedName!~LifecycleIntegrationTests"` | 0 | None in the log. | Failed 0, Passed 159, Skipped 0, Total 159. Duration 790 ms. Matches SS-B00. |
| `dotnet test tests/Dentrooper360SyncService.Management.Tests/Dentrooper360SyncService.Management.Tests.csproj -c Release --nologo` | 0 | None in the log. | Failed 0, Passed 21, Skipped 0, Total 21. Duration 1 s. Matches SS-B00. |
| `dotnet build src/Dentrooper360SyncService.Manager/Dentrooper360SyncService.Manager.csproj -c Release --nologo` | 0 | 0 warnings, 0 errors. Elapsed 00:00:09.77. | Build succeeded. Matches SS-B00. |

### SS-B03 — Encapsulation and eligible type sealing

| Field | Value |
| --- | --- |
| Status | completed |
| Files changed | Sealed 42 test classes (25 Worker, 3 Sync, 14 Wizard). Production edits: `WindowsInstallationInspection.ServiceRunningTimeout`, `CoreAuthSessionService.AccessTokenSkew`, `CoreAuthSessionService.ProactiveRefreshInterval`, and `CoreFirstSyncRequestBatch.EnvelopeBytes` changed from `public` to `private`. Tracker updated. No namespaces, type names, constructors, DI, serialization, SQL, WiX, or log messages were changed. |
| Verification commands and outcomes | Recorded in the SS-B03 verification record below. Commands ran from `sync-service` on 2026-12-17. Results match the SS-B00 warning identities and safe-test counts. |
| Blockers | None |
| Deferred work | Public members that are only named inside their declaring type, but are contracts, test-assertion vocabulary, or named policy next to a public test hook, stayed public. See the verification record. |

#### SS-B03 verification record

Production concrete classes and record classes in `sync-service/src` were already `sealed` or `static`. No abstract class was found. No production type was left unsealed as an inheritance base. Static classes, interfaces, and enums were not sealed. Eighteen `readonly record struct` types and the private `readonly record struct ServiceStatus` stay without a `sealed` modifier because record structs are implicitly sealed and the modifier is not valid on them. The P/Invoke layout struct `ServiceStatusProcess` in `WindowsInstallationInspection` stays an unsealed `struct`, and its public fields were not changed.

Sealed test classes, declaration only. Nested fakes that were already sealed were left as they were. `PersonPhotoSqlServerWorkflowTests` and `LifecycleIntegrationTests` were sealed in source and were not executed. Already sealed and left unchanged: `CoreFirstSyncRequestBatchTests`, `RollingFileLoggerProviderTests`, the other sealed Sync test classes, and the Management test classes.

Worker tests: `ClinicApiClientAuthTests`, `ClinicPullSyncEngineTests`, `CoreAuthSessionServiceTests`, `CoreFirstSyncSyncOrchestratorTests`, `CorePullAppointmentTests`, `CorePullPatientTests`, `CorePullPersonTests`, `CorePushSyncOrchestratorTests`, `FileCoreFirstSyncStateStoreTests`, `MultiTenantIsolationTests`, `PersistedSyncErrorTests`, `PersonPhotoSqlServerWorkflowTests`, `PersonPhotoSyncTests`, `Phase3PerformanceTests`, `MaintenanceCharacterizationTests`, `LicenseColumnCharacterizationTests`, `CoreDatabaseConfigurationTests`, `ServiceDeploymentCharacterizationTests`, `ClinicSettingsCharacterizationTests`, `WorkerShutdownCharacterizationTests`, `CipherRoundTripTests`, `SqlCorePushTableHandlerTests`, `SyncTableNamesTests`, `TenantRegistryTests`, `TenantResourceTests`.

Sync tests: `MultiTenantSchedulingTests`, `OrchestrationTests`, `SchedulingTests`.

Wizard tests: `CloudTenantLayoutTests`, `CoreDatabasePageTests`, `FirstSyncSqlPackageContractTests`, `InstallationValidationTests`, `InstallerFileLogTests`, `LifecycleIntegrationTests`, `LifecyclePolicyTests`, `MaintenanceTests`, `OdbcConnectionTests`, `PushSqlPackageContractTests`, `RuntimeSecretAccessTests`, `SilentInstallTests`, `SqlBrowseTests`, `SqlProvisioningSecurityTests`.

Encapsulation that was applied. Each member is used only inside its declaring type. No test, serializer, WinForms designer, reflection, or DI caller references it.

- `WindowsInstallationInspection.ServiceRunningTimeout` is now `private`. The P/Invoke fields on `ServiceStatusProcess` stay public.
- `CoreAuthSessionService.AccessTokenSkew` and `ProactiveRefreshInterval` are now `private`.
- `CoreFirstSyncRequestBatch.EnvelopeBytes` is now `private`.

Left public on purpose:

- `PersonPhotoSyncOrchestrator.Clock` stays public because tests set it. `Budget` and `UnresolvedRetryCooldown` stay public because `PersonPhotoSyncTests` reads them.
- `CoreFirstSyncSyncOrchestrator.Clock` and `Budget` stay public because tests set the clock and read the budget.
- `TenantLicenseSyncEligibility.Clock` stays public. `CacheDuration` is named only inside that type, and the architecture doc names it as the five-minute cache policy, so it stays public.
- `ClinicApiClient.Timeout`, `SqlPersonPhotoReader.CommandTimeoutSeconds`, and `SqlCoreFirstSyncTableHandler.CommandTimeoutSeconds` stay public because tests assert them.
- `SyncScheduler.DefaultInterval`, `MultiTenantSyncScheduler.DefaultInterval`, and `IdleBackoff` stay public. Worker and Worker tests use them, and the Sync assembly has no `InternalsVisibleTo` for those callers.
- On-disk name constants on `SyncServicePaths` and `TenantLayout`, `SyncTableNames.CustomerDefaultCurrencies`, and `ClinicSettings.ApiKeyEnvironmentVariableName` stay public. They are path, table, or environment contracts even where the current call sites use a helper instead of the constant name. `TenantLayout` documents those names as a stable layout contract.
- `PersistedSyncError.DatabaseReadFailed` and `StepFailed` stay public on that internal type. Tests already assert the sibling codes `ApiTimeout` and `ApiUnreachable`.
- Wizard message and path constants that tests do not name (`InstallationRules` messages, `MaintenanceCompletionPolicy` messages, `OdbcCoreSqlBrowser.NoDatabasesMessage`, `SetupRequest.DefaultInstallFolder`) stay public. Sibling constants are the assertion vocabulary or the install-path default.
- Serialized DTO members, public type accessibility, constructors, and DI lifetimes were not changed.

The Git diff for this batch, ignoring SS-B01 documentation and SS-B02 file splits already in the working tree, is `sealed` on the test class declarations above plus the four `public` to `private` member changes. No behavior change was introduced. No regression required a correction.

`PersonPhotoSqlServerWorkflowTests` and `LifecycleIntegrationTests` were not run. Both still compile: the Worker and Wizard test projects built. Installers, SQL, package builds, and the NuGet audit were not run. Packages and warning suppressions were not changed. `mobile-app` and `backend-api` were not edited.

Warning identity for every NU1902/NU1903 line remains `System.Security.Cryptography.Pkcs` 9.0.11: NU1902 is GHSA-2fmv-rv2c-59x7 (moderate); NU1903 is GHSA-846f-f764-76mx (high). Solution builds report those warnings on `Dentrooper360SyncService.Worker.csproj` and `Dentrooper360SyncService.Tests.csproj`.

| Command | Exit | Warnings | Result |
| --- | --- | --- | --- |
| `dotnet build Dentrooper360SyncService.slnx -c Debug --nologo` | 0 | 8 (NU1902 and NU1903, as above). 0 errors. Elapsed 00:00:08.31. | Build succeeded. Matches SS-B00. |
| `dotnet build Dentrooper360SyncService.slnx -c Release --nologo` | 0 | 8 (same NU1902/NU1903 identities). 0 errors. Elapsed 00:00:09.88. | Build succeeded. Matches SS-B00. |
| `dotnet test tests/Dentrooper360SyncService.Tests/Dentrooper360SyncService.Tests.csproj -c Release --nologo --filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"` | 0 | 8 log lines, NU1902 and NU1903 on Worker and Tests. No other warning codes. | Failed 0, Passed 162, Skipped 0, Total 162. Duration 623 ms. Matches SS-B00. |
| `dotnet test tests/Dentrooper360SyncService.Sync.Tests/Dentrooper360SyncService.Sync.Tests.csproj -c Release --nologo` | 0 | None in the log. | Failed 0, Passed 15, Skipped 0, Total 15. Duration 160 ms. Matches SS-B00. |
| `dotnet test tests/Dentrooper360SyncService.Wizard.Tests/Dentrooper360SyncService.Wizard.Tests.csproj -c Release --nologo --filter "FullyQualifiedName!~LifecycleIntegrationTests"` | 0 | None in the log. | Failed 0, Passed 159, Skipped 0, Total 159. Duration 425 ms. Matches SS-B00. |
| `dotnet test tests/Dentrooper360SyncService.Management.Tests/Dentrooper360SyncService.Management.Tests.csproj -c Release --nologo` | 0 | None in the log. | Failed 0, Passed 21, Skipped 0, Total 21. Duration 1 s. Matches SS-B00. |
| `dotnet build src/Dentrooper360SyncService.Manager/Dentrooper360SyncService.Manager.csproj -c Release --nologo` | 0 | 0 warnings, 0 errors. Elapsed 00:00:02.06. | Build succeeded. Matches SS-B00. |

### SS-B04 — Engine and first-sync naming

| Field | Value |
| --- | --- |
| Status | completed |
| Files changed | Renamed `Sync/ClinicPullSyncEngine.cs` to `Sync/ClinicSyncEngine.cs`, `CoreFirstSyncSyncOrchestrator.cs` to `CoreFirstSyncOrchestrator.cs`, `ICoreFirstSyncSyncOrchestrator.cs` to `ICoreFirstSyncOrchestrator.cs`, `CoreFirstSyncSyncResult.cs` to `CoreFirstSyncResult.cs`, `ClinicPullSyncEngineTests.cs` to `ClinicSyncEngineTests.cs`, and `CoreFirstSyncSyncOrchestratorTests.cs` to `CoreFirstSyncOrchestratorTests.cs`. Updated references in `Program.cs`, `MultiTenantIsolationTests.cs`, `PersonPhotoSyncTests.cs`, `PersonPhotoSqlServerWorkflowTests.cs`, `IPersonPhotoSyncOrchestrator.cs`, `PersonPhotoSyncOrchestrator.cs`, `NoOpPersonPhotoSyncOrchestrator.cs`, `Synchronization-Service-Architecture.md`, `Tenant-Registry.md`, and this tracker. Namespace `Dentrooper360SyncService.Sync` was kept on the engine. |
| Verification commands and outcomes | Recorded in the SS-B04 verification record below. Commands ran from `sync-service` on 2026-12-17. Results match the SS-B00 warning identities and safe-test counts. |
| Blockers | None |
| Deferred work | None. Worker and Wizard namespace alignment, Wizard moves, transport moves, and unused-code removal were not done. |

#### SS-B04 verification record

DI registrations stay generic `AddSingleton` calls with the same singleton lifetime. No reflection, type-name scanning, or serialized type identity uses these names. `ILogger<T>` categories follow the new type names. Log message text, levels, and file format were not changed. No compatibility shim was added.

The engine still discards the photo task: `_ = photoSyncOrchestrator.StartAsync(...)`. `StartAsync` still returns `Task.CompletedTask` when the per-customer gate is busy, and otherwise returns the `Task` from `Task.Run` with `CancellationToken.None`. Budget, UnresolvedRetryCooldown, Clock, and the background loop body were not changed. Reversing the approved names in the four production files matches `HEAD` exactly. The same reversal on the edited test files leaves only the `sealed` modifier already applied in SS-B03. The second same-clinic photo start still asserts `IsCompletedSuccessfully`.

`PersonPhotoSqlServerWorkflowTests` and `LifecycleIntegrationTests` were not run. The excluded photo workflow class still compiles because the Worker test project built. Installers, SQL, package builds, and the NuGet audit were not run. Packages and warning suppressions were not changed. `mobile-app` and `backend-api` were not edited. Historical `codebase-assessment.md` was not edited. The approved naming table in `project-structure.md` still lists the old names as the rename source.

Warning identity for every NU1902/NU1903 line remains `System.Security.Cryptography.Pkcs` 9.0.11: NU1902 is GHSA-2fmv-rv2c-59x7 (moderate); NU1903 is GHSA-846f-f764-76mx (high). Solution builds report those warnings on `Dentrooper360SyncService.Worker.csproj` and `Dentrooper360SyncService.Tests.csproj`.

| Command | Exit | Warnings | Result |
| --- | --- | --- | --- |
| `dotnet build Dentrooper360SyncService.slnx -c Debug --nologo` | 0 | 8 (NU1902 and NU1903, as above). 0 errors. Elapsed 00:00:06.09. | Build succeeded. Matches SS-B00. |
| `dotnet build Dentrooper360SyncService.slnx -c Release --nologo` | 0 | 8 (same NU1902/NU1903 identities). 0 errors. Elapsed 00:00:05.16. | Build succeeded. Matches SS-B00. |
| `dotnet test tests/Dentrooper360SyncService.Tests/Dentrooper360SyncService.Tests.csproj -c Release --nologo --filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"` | 0 | 8 log lines, NU1902 and NU1903 on Worker and Tests. No other warning codes. | Failed 0, Passed 162, Skipped 0, Total 162. Duration 998 ms. Matches SS-B00. |
| `dotnet test tests/Dentrooper360SyncService.Sync.Tests/Dentrooper360SyncService.Sync.Tests.csproj -c Release --nologo` | 0 | None in the log. | Failed 0, Passed 15, Skipped 0, Total 15. Duration 191 ms. Matches SS-B00. |
| `dotnet test tests/Dentrooper360SyncService.Wizard.Tests/Dentrooper360SyncService.Wizard.Tests.csproj -c Release --nologo --filter "FullyQualifiedName!~LifecycleIntegrationTests"` | 0 | None in the log. | Failed 0, Passed 159, Skipped 0, Total 159. Duration 597 ms. Matches SS-B00. |
| `dotnet test tests/Dentrooper360SyncService.Management.Tests/Dentrooper360SyncService.Management.Tests.csproj -c Release --nologo` | 0 | None in the log. | Failed 0, Passed 21, Skipped 0, Total 21. Duration 1 s. Matches SS-B00. |
| `dotnet build src/Dentrooper360SyncService.Manager/Dentrooper360SyncService.Manager.csproj -c Release --nologo` | 0 | 0 warnings, 0 errors. Elapsed 00:00:02.46. | Build succeeded. Matches SS-B00. |

### SS-B05 — Worker namespace alignment

| Field | Value |
| --- | --- |
| Status | completed |
| Files changed | Handwritten Worker namespaces and their usings in Worker source, `Program.cs`, and `Dentrooper360SyncService.Tests`. `appsettings.Development.json` logging filter. Two qualified `Worker` type references in `RuntimeCharacterizationTests.cs`. This tracker. |
| Verification commands and outcomes | Recorded in the SS-B05 verification record below. Commands ran from `sync-service` on 2026-12-17. Warning identities and safe-test counts match SS-B00. MSI and Bundle compiled locally. That compilation is not install or upgrade verification. |
| Blockers | None |
| Deferred work | None. Wizard moves, transport moves, and unused-code removal were not done. |

#### SS-B05 namespace mapping

`AssemblyName` stays `Dentrooper360SyncService`. `RootNamespace` stays `Dentrooper360SyncService`. `Version` stays `1.0.2`. `InternalsVisibleTo` stays `Dentrooper360SyncService.Tests`. `Program.cs` stays top-level statements with no namespace. Service name stays `Dentrooper360SyncService`. Sync-project namespaces (`Dentrooper360SyncService.Sync.Scheduling`, `.Engine`, `.Orchestration`, `.Registry`, `.Status`, `.Tenant`, `.Concurrency`, `.FirstSync`, `.ManagementIpc`) stay unchanged. Files are not moved.

| Source | Namespace |
| --- | --- |
| `Worker.cs` | `Dentrooper360SyncService.Worker` |
| `Clinic/*` | `Dentrooper360SyncService.Worker.Clinic` |
| `Clinic/Auth/*` | `Dentrooper360SyncService.Worker.Clinic.Auth` |
| `Configuration/*` | `Dentrooper360SyncService.Worker.Configuration` |
| `Configuration/Tenant/*` | `Dentrooper360SyncService.Worker.Configuration.Tenant` |
| `Cryptography/*` | `Dentrooper360SyncService.Worker.Cryptography` |
| `Data/*` | `Dentrooper360SyncService.Worker.Data` |
| `Licensing/*` and subfolders | `Dentrooper360SyncService.Worker.Licensing` plus Activation, Evaluation, Failure, Maintenance, Reader, Validator |
| `Logging/*` | `Dentrooper360SyncService.Worker.Logging` |
| `Management/ManagementIpcHostedService.cs` | `Dentrooper360SyncService.Worker.Management` |
| `Tenant/*` | `Dentrooper360SyncService.Worker.Tenant` |
| `Sync/ClinicSyncEngine.cs`, `Sync/PersistedSyncError.cs` | `Dentrooper360SyncService.Worker.Sync` |
| `Sync/Common/Tables/*` | `Dentrooper360SyncService.Worker.Sync.Common.Tables` |
| `Sync/Core/**` | `Dentrooper360SyncService.Worker.Sync.Core` plus the existing folder segments |

Folder check before edits: every handwritten Worker namespace already matches its folder once `.Worker` is inserted, except `Management/ManagementIpcHostedService.cs` (`Dentrooper360SyncService.Ipc`), which the mapping moves to `Dentrooper360SyncService.Worker.Management`. `Program.cs` has no namespace and stays that way. Development log filter `Dentrooper360SyncService.Licensing` becomes `Dentrooper360SyncService.Worker.Licensing`. `appsettings.json` is not changed.

#### SS-B05 verification record

After the edit, every handwritten Worker `.cs` file except `Program.cs` has a namespace equal to `Dentrooper360SyncService.Worker` plus its folder segments. `Program.cs` remains top-level statements and has no namespace declaration. The service name string in `Program.cs` is still `Dentrooper360SyncService`. The startup log text `Dentrooper360SyncService started in {DeploymentMode} mode.` was not changed. Log message text and the rolling-file line format were not changed. `ILogger<T>` categories follow the new namespaces. That category change is the accepted SS-B05 result.

`AssemblyName` remains `Dentrooper360SyncService`. `RootNamespace` remains `Dentrooper360SyncService` without `.Worker`. `TargetFramework` remains `net10.0`. `Version` remains `1.0.2`. `InternalsVisibleTo` remains `Dentrooper360SyncService.Tests`. The csproj was not edited. Sync-project files were not edited. Sync-project usings (`Dentrooper360SyncService.Sync.Scheduling`, `.Engine`, `.Orchestration`, `.Registry`, `.Status`, `.Tenant`, `.Concurrency`, `.FirstSync`, `.ManagementIpc`) remain unchanged. No source file gained `Dentrooper360SyncService.Worker.Sync.Engine` or the other Sync-project segments under `.Worker`.

A source search, excluding `obj` and `bin`, found no remaining declarations or usings for `namespace Dentrooper360SyncService;`, `namespace Dentrooper360SyncService.Clinic`, `.Data`, `.Sync.Core`, `.Sync;`, `.Ipc`, `.Licensing`, `.Configuration`, `.Cryptography`, `.Logging`, `.Tenant`, or `.Sync.Common`, and no remaining `using Dentrooper360SyncService.Clinic`, `.Ipc`, `.Licensing`, `.Sync;`, or `.Sync.Core`. The `RootNamespace` property is the intentional identity that still reads `Dentrooper360SyncService`. Generated `obj` and `bin` files are not source leftovers.

`Synchronization-Service-Architecture.md`, `Tenant-Registry.md`, and `LifecycleTestMatrix.md` do not state the old Worker namespaces as current implementation, so those operational docs were not edited. `codebase-assessment.md` was not rewritten. `mobile-app` and `backend-api` were not edited.

The mechanical namespace substitution reversed to the pre-edit text for every rewritten file. The only additional source edit is in `RuntimeCharacterizationTests.cs`. The first Debug build failed with CS0118 because that file's namespace is `Dentrooper360SyncService.Tests`, so the simple name `Worker` bound to the new sibling namespace `Dentrooper360SyncService.Worker`. `CreateWorker` now names `Dentrooper360SyncService.Worker.Worker` as its return type and as the `LoggerAdapter<>` type argument. No member, attribute, or control-flow change was made. The recorded Debug build below is the successful rebuild after that qualification.

`PersonPhotoSqlServerWorkflowTests` and `LifecycleIntegrationTests` were not run. Installers were not installed. SQL was not run. Packages and warning suppressions were not changed. Signing used no production credentials. The Bundle log contains no redistributable download. Current HEAD is `1c77f210efce67a46ec084567cdc450c8c580f3a`, so the Worker informational ProductVersion is `1.0.2+1c77f210efce67a46ec084567cdc450c8c580f3a`. The `Version` property was not changed. FileVersion remains `1.0.2.0`.

Warning identity for every NU1902/NU1903 line remains `System.Security.Cryptography.Pkcs` 9.0.11: NU1902 is GHSA-2fmv-rv2c-59x7 (moderate); NU1903 is GHSA-846f-f764-76mx (high). No other warning codes appeared. Managed build success is not install or upgrade verification.

| Command | Exit | Warnings | Result |
| --- | --- | --- | --- |
| `dotnet build Dentrooper360SyncService.slnx -c Debug --nologo` | 0 | 8 (NU1902 and NU1903, as above). 0 errors. Elapsed 00:00:04.03. | Build succeeded. Matches SS-B00. |
| `dotnet build Dentrooper360SyncService.slnx -c Release --nologo` | 0 | 8 (same NU1902/NU1903 identities). 0 errors. Elapsed 00:00:04.06. | Build succeeded. Matches SS-B00. |
| `dotnet test tests/Dentrooper360SyncService.Tests/Dentrooper360SyncService.Tests.csproj -c Release --nologo --filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"` | 0 | 8 log lines, NU1902 and NU1903 on Worker and Tests. No other warning codes. | Failed 0, Passed 162, Skipped 0, Total 162. Duration 855 ms. Matches SS-B00. |
| `dotnet test tests/Dentrooper360SyncService.Sync.Tests/Dentrooper360SyncService.Sync.Tests.csproj -c Release --nologo` | 0 | None in the log. | Failed 0, Passed 15, Skipped 0, Total 15. Duration 150 ms. Matches SS-B00. |
| `dotnet test tests/Dentrooper360SyncService.Wizard.Tests/Dentrooper360SyncService.Wizard.Tests.csproj -c Release --nologo --filter "FullyQualifiedName!~LifecycleIntegrationTests"` | 0 | None in the log. | Failed 0, Passed 159, Skipped 0, Total 159. Duration 480 ms. Matches SS-B00. |
| `dotnet test tests/Dentrooper360SyncService.Management.Tests/Dentrooper360SyncService.Management.Tests.csproj -c Release --nologo` | 0 | None in the log. | Failed 0, Passed 21, Skipped 0, Total 21. Duration 1 s. Matches SS-B00. |
| `dotnet build src/Dentrooper360SyncService.Manager/Dentrooper360SyncService.Manager.csproj -c Release --nologo` | 0 | 0 warnings, 0 errors. Elapsed 00:00:01.77. | Build succeeded. Matches SS-B00. |
| `dotnet build src/Dentrooper360SyncService.Installer/Dentrooper360SyncService.Installer.wixproj -c Release --nologo` | 0 | 4 (Worker NU1902 and NU1903, each emitted twice). 0 errors. Elapsed 00:00:23.48. | Local compile succeeded. Output `src/Dentrooper360SyncService.Installer/bin/Release/Dentrooper360SyncService.msi`. ProductName `Dentrooper 360 Synchronization Service`, ProductVersion `1.0.2`, UpgradeCode `{6F1C2A84-9B37-4E5D-A1C8-3D7E9F0B2A46}`. Left unsigned because the Authenticode certificate is not configured. This is not install verification. |
| `dotnet build src/Dentrooper360SyncService.Bundle/Dentrooper360SyncService.Bundle.wixproj -c Release --nologo` | 0 | 4 (Worker NU1902 and NU1903, each emitted twice). 0 errors. Elapsed 00:00:45.33. | Local compile succeeded. Output `src/Dentrooper360SyncService.Bundle/bin/Release/Dentrooper360SyncServiceSetup.exe`, FileVersion `1.0.2`, ProductVersion `1.0.2`, left unsigned because the Authenticode certificate is not configured. No redistributable download. This is not install verification. |

### SS-B06 — Wizard organization and namespace alignment

| Field | Value |
| --- | --- |
| Status | completed |
| Files changed | Moved the 25 mapped Wizard UI files under `Presentation/` with `git mv`. Updated handwritten namespaces to folder ownership. Replaced flattened entries in both Wizard `GlobalUsings.cs` files. Removed the emptied `Wizard/` folders. This tracker. |
| Verification commands and outcomes | Recorded in the SS-B06 verification record below. Commands ran from `sync-service` on 2026-12-17. Warning identities and safe-test counts match SS-B00. MSI and Bundle compiled locally. That compilation is not install or upgrade verification. |
| Blockers | None. No Designer partial, `.resx`, or WiX CLR type-name binding was found, so no mapped move was stopped. |
| Deferred work | None. Transport moves and unused-code removal were not done. |

#### SS-B06 file mapping

Pre-move check: the 25 UI files are handwritten, are not Designer partials, and have no `.resx`. `Bundle.wxs` points the bootstrapper application at `Dentrooper360SyncService.Wizard.exe`. `Package.wxs` and `Bundle.wxs` were not edited. Tests reach UI types through global usings. `sql/` stayed at `src/Dentrooper360SyncService.Wizard/sql`.

| Source | Destination | Namespace |
| --- | --- | --- |
| `Wizard/WizardSetup.cs` | `Presentation/Forms/WizardSetup.cs` | `Dentrooper360SyncService.Wizard.Presentation.Forms` |
| `Wizard/Form/SetupWizardForm.cs` | `Presentation/Forms/SetupWizardForm.cs` | `Dentrooper360SyncService.Wizard.Presentation.Forms` |
| `Wizard/Form/Layout/WizardFrame.cs` | `Presentation/Forms/WizardFrame.cs` | `Dentrooper360SyncService.Wizard.Presentation.Forms` |
| `Wizard/Form/Layout/WizardNavigation.cs` | `Presentation/Forms/WizardNavigation.cs` | `Dentrooper360SyncService.Wizard.Presentation.Forms` |
| `Wizard/Form/Layout/WizardPage.cs` | `Presentation/Forms/WizardPage.cs` | `Dentrooper360SyncService.Wizard.Presentation.Forms` |
| `Wizard/Form/Layout/NamePicker.cs` | `Presentation/Forms/NamePicker.cs` | `Dentrooper360SyncService.Wizard.Presentation.Forms` |
| `Wizard/Form/Overlays/MaintenanceOverlay.cs` | `Presentation/Forms/MaintenanceOverlay.cs` | `Dentrooper360SyncService.Wizard.Presentation.Forms` |
| `Wizard/Form/Overlays/UpgradeOverlay.cs` | `Presentation/Forms/UpgradeOverlay.cs` | `Dentrooper360SyncService.Wizard.Presentation.Forms` |
| `Wizard/Form/Overlays/UninstallOverlay.cs` | `Presentation/Forms/UninstallOverlay.cs` | `Dentrooper360SyncService.Wizard.Presentation.Forms` |
| `Wizard/Form/Overlays/WizardMaintenanceFlow.cs` | `Presentation/Forms/WizardMaintenanceFlow.cs` | `Dentrooper360SyncService.Wizard.Presentation.Forms` |
| `Wizard/Form/Pages/WelcomePage.cs` | `Presentation/Pages/WelcomePage.cs` | `Dentrooper360SyncService.Wizard.Presentation.Pages` |
| `Wizard/Form/Pages/PrerequisitesPage.cs` | `Presentation/Pages/PrerequisitesPage.cs` | `Dentrooper360SyncService.Wizard.Presentation.Pages` |
| `Wizard/Form/Pages/LocationPage.cs` | `Presentation/Pages/LocationPage.cs` | `Dentrooper360SyncService.Wizard.Presentation.Pages` |
| `Wizard/Form/Pages/ModePage.cs` | `Presentation/Pages/ModePage.cs` | `Dentrooper360SyncService.Wizard.Presentation.Pages` |
| `Wizard/Form/Pages/DatabasePage.cs` | `Presentation/Pages/DatabasePage.cs` | `Dentrooper360SyncService.Wizard.Presentation.Pages` |
| `Wizard/Form/Pages/ProvisionPage.cs` | `Presentation/Pages/ProvisionPage.cs` | `Dentrooper360SyncService.Wizard.Presentation.Pages` |
| `Wizard/Form/Pages/ReadyPage.cs` | `Presentation/Pages/ReadyPage.cs` | `Dentrooper360SyncService.Wizard.Presentation.Pages` |
| `Wizard/Form/Pages/ProgressPage.cs` | `Presentation/Pages/ProgressPage.cs` | `Dentrooper360SyncService.Wizard.Presentation.Pages` |
| `Wizard/Form/Pages/FinishedPage.cs` | `Presentation/Pages/FinishedPage.cs` | `Dentrooper360SyncService.Wizard.Presentation.Pages` |
| `Wizard/Form/Pages/WizardPages.cs` | `Presentation/Pages/WizardPages.cs` | `Dentrooper360SyncService.Wizard.Presentation.Pages` |
| `Wizard/Form/Pages/WizardCommit.cs` | `Presentation/Pages/WizardCommit.cs` | `Dentrooper360SyncService.Wizard.Presentation.Pages` |
| `Wizard/Form/Pages/InstallSummary.cs` | `Presentation/Pages/InstallSummary.cs` | `Dentrooper360SyncService.Wizard.Presentation.Pages` |
| `Wizard/Form/Database/WizardDatabaseFlow.cs` | `Presentation/Pages/WizardDatabaseFlow.cs` | `Dentrooper360SyncService.Wizard.Presentation.Pages` |
| `Wizard/Form/Prerequisites/MachinePrerequisites.cs` | `Presentation/Pages/MachinePrerequisites.cs` | `Dentrooper360SyncService.Wizard.Presentation.Pages` |
| `Wizard/Session/CoreDatabaseConfigurationSession.cs` | `Presentation/Session/CoreDatabaseConfigurationSession.cs` | `Dentrooper360SyncService.Wizard.Presentation.Session` |

Type names were not changed. `Application/Session` stayed in `Application`. `Program.cs` stays `Dentrooper360SyncService.Wizard`. Files directly in `Maintenance/` and `Silent/SilentSetup.cs` stay `.Maintenance` and `.Silent`. Subfolders now keep their segment: `Application.Session`; `Connection.Browse`, `.Odbc`, and `.Test`; `Maintenance.Completion`, `.Config`, `.Entry`, `.Repair`, and `.Upgrade`; `Provisioning.Config`, `.Logging`, `.Package`, `.Permissions`, and `.Sql`; `Silent.Password` and `.Policy`; `Validation.Completion`, `.Folder`, `.Inspection`, and `.Rules`.

#### SS-B06 verification record

Both global-using files now import only namespaces that still contain types. The removed flattened imports are `Dentrooper360SyncService.Wizard.Connection`, `.Provisioning`, `.Validation`, and `.Wizard`. Parent imports remain for `Application`, `Maintenance`, and `Silent` because `SetupApplication`, `WindowsServiceLifecycle`, and `SilentSetup` still live there. Wizard production files had no explicit usings of those flattened namespaces. Wizard tests still have `using Dentrooper360SyncService.Wizard;`, which is the root namespace of `Program`. No source file still declares or imports `Dentrooper360SyncService.Wizard.Wizard`.

`AssemblyName` remains `Dentrooper360SyncService.Wizard`. `RootNamespace` remains `Dentrooper360SyncService.Wizard`. `Version` remains `1.0.2`. `InternalsVisibleTo` remains `Dentrooper360SyncService.Wizard.Tests`. The csproj was not edited. Release output is still `Dentrooper360SyncService.Wizard.exe`, FileVersion `1.0.2.0`. Current HEAD is `4a0e7d3a8a49087fafd01791fc3cc04519b993b4`, so the informational ProductVersion is `1.0.2+4a0e7d3a8a49087fafd01791fc3cc04519b993b4`. The `Version` property was not changed.

The 56 files in `src/Dentrooper360SyncService.Wizard/sql` match the 56 files copied beside that executable, by name and SHA-256. The bundle payload list includes 55 `sql\` entries and still omits `.gitkeep`, which is the existing payload generator behavior. `GenerateWizardPayloads.ps1`, `Bundle.wxs`, and `Package.wxs` were not edited. Bundle output remains `Dentrooper360SyncServiceSetup.exe`, FileVersion `1.0.2`, ProductVersion `1.0.2`.

`SetupWizardForm` and `CoreDatabaseConfigurationSession` still compile into the Wizard assembly used by the safe Wizard tests. `PersonPhotoSqlServerWorkflowTests` and `LifecycleIntegrationTests` were not run. Installers were not installed. SQL was not executed. Packages and warning suppressions were not changed. Signing used no production credentials. The Bundle log contains no redistributable download. `mobile-app` and `backend-api` were not edited. No regression required a correction.

Warning identity for every NU1902/NU1903 line remains `System.Security.Cryptography.Pkcs` 9.0.11: NU1902 is GHSA-2fmv-rv2c-59x7 (moderate); NU1903 is GHSA-846f-f764-76mx (high). No other warning codes appeared. Managed build success and package compilation are not install or upgrade verification.

| Command | Exit | Warnings | Result |
| --- | --- | --- | --- |
| `dotnet build Dentrooper360SyncService.slnx -c Debug --nologo` | 0 | 8 (NU1902 and NU1903, as above). 0 errors. Elapsed 00:00:09.77. | Build succeeded. Matches SS-B00. |
| `dotnet build Dentrooper360SyncService.slnx -c Release --nologo` | 0 | 8 (same NU1902/NU1903 identities). 0 errors. Elapsed 00:00:08.16. | Build succeeded. Matches SS-B00. |
| `dotnet test tests/Dentrooper360SyncService.Tests/Dentrooper360SyncService.Tests.csproj -c Release --nologo --filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"` | 0 | 8 log lines, NU1902 and NU1903 on Worker and Tests. No other warning codes. | Failed 0, Passed 162, Skipped 0, Total 162. Duration 1 s. Matches SS-B00. |
| `dotnet test tests/Dentrooper360SyncService.Sync.Tests/Dentrooper360SyncService.Sync.Tests.csproj -c Release --nologo` | 0 | None in the log. | Failed 0, Passed 15, Skipped 0, Total 15. Duration 158 ms. Matches SS-B00. |
| `dotnet test tests/Dentrooper360SyncService.Wizard.Tests/Dentrooper360SyncService.Wizard.Tests.csproj -c Release --nologo --filter "FullyQualifiedName!~LifecycleIntegrationTests"` | 0 | None in the log. | Failed 0, Passed 159, Skipped 0, Total 159. Duration 462 ms. Matches SS-B00. |
| `dotnet test tests/Dentrooper360SyncService.Management.Tests/Dentrooper360SyncService.Management.Tests.csproj -c Release --nologo` | 0 | None in the log. | Failed 0, Passed 21, Skipped 0, Total 21. Duration 1 s. Matches SS-B00. |
| `dotnet build src/Dentrooper360SyncService.Manager/Dentrooper360SyncService.Manager.csproj -c Release --nologo` | 0 | 0 warnings, 0 errors. Elapsed 00:00:01.76. | Build succeeded. Matches SS-B00. |
| `dotnet build src/Dentrooper360SyncService.Installer/Dentrooper360SyncService.Installer.wixproj -c Release --nologo` | 0 | 4 (Worker NU1902 and NU1903, each emitted twice). 0 errors. Elapsed 00:00:24.10. | Local compile succeeded. Output `src/Dentrooper360SyncService.Installer/bin/Release/Dentrooper360SyncService.msi`. Left unsigned because the Authenticode certificate is not configured. WiX source was not edited. This is not install verification. |
| `dotnet build src/Dentrooper360SyncService.Bundle/Dentrooper360SyncService.Bundle.wixproj -c Release --nologo` | 0 | 4 (Worker NU1902 and NU1903, each emitted twice). 0 errors. Elapsed 00:00:40.42. | Local compile succeeded. Output `src/Dentrooper360SyncService.Bundle/bin/Release/Dentrooper360SyncServiceSetup.exe`, FileVersion `1.0.2`, ProductVersion `1.0.2`, left unsigned because the Authenticode certificate is not configured. No redistributable download. This is not install verification. |

### SS-B07 — Transport model organization and proven-safe unused-code removal

| Field | Value |
| --- | --- |
| Status | completed |
| Files changed | 22 new files under Worker `Clinic/Contracts/` (one public type per file). `ClinicApiModels.cs` now contains only `ClinicHttpResult<T>`. Deleted `ClinicAuthModels.cs`, the three pull payload files, `UserLicenseActivation.cs` and the emptied `Licensing/Activation` folder, and `sync-service/.github/workflows/installer.yml` with the emptied `.github` directory. Updated usings in Worker and Worker tests. Removed `CreateDefault` from `CorePushTableHandlers` and `CoreFirstSyncTableHandlers`. This tracker. |
| Verification commands and outcomes | Recorded in the SS-B07 verification record below. Commands ran from `sync-service` on 2026-12-17. Warning identities and safe-test counts match SS-B00. MSI and Bundle compiled locally. That compilation is not install or upgrade verification. |
| Blockers | None |
| Deferred work | None. SS-B08 final verification and the implementation report were not done. `ClinicHttpResult<T>` stays in `Clinic/ClinicApiModels.cs` because that client result wrapper stays with the Clinic client types. ISSUE-024, ISSUE-027, and the historical assessment were not rewritten. |

#### SS-B07 destination layout

Common models use `Clinic/Contracts/Common/` so every moved family has a folder and the namespace is `Dentrooper360SyncService.Worker.Clinic.Contracts` plus that folder. One public type per file. Type names, members, attributes, defaults, nullability, and mutability were not changed.

| Family | Namespace | Types |
| --- | --- | --- |
| Common | `Dentrooper360SyncService.Worker.Clinic.Contracts.Common` | `ClinicApiResponse<T>`, `ClinicApiError`, `SyncTableChanges` |
| Auth | `Dentrooper360SyncService.Worker.Clinic.Contracts.Auth` | `VerifyCustomerResponse`, `RefreshRequest`, `RefreshResponse` |
| Pull | `Dentrooper360SyncService.Worker.Clinic.Contracts.Pull` | `CorePullRequest`, `CorePullResponse`, `CorePullPersonPayload`, `CorePullPatientPayload`, `CorePullAppointmentPayload` |
| Push | `Dentrooper360SyncService.Worker.Clinic.Contracts.Push` | `CorePushRequest`, `CorePushResponse` |
| FirstSync | `Dentrooper360SyncService.Worker.Clinic.Contracts.FirstSync` | `CoreFirstSyncRequest`, `CoreFirstSyncResponse` |
| PersonPhotos | `Dentrooper360SyncService.Worker.Clinic.Contracts.PersonPhotos` | `PersonPhotoSyncRequest`, `PersonPhotoSyncItem`, `PersonPhotoSyncResponse` |
| Ack | `Dentrooper360SyncService.Worker.Clinic.Contracts.Ack` | `CoreAckRequest`, `CoreAckResponse`, `CoreAckCreatedIdentity`, `CoreAckIssue` |

Left in place: `ClinicHttpResult<T>` in `Clinic/ClinicApiModels.cs`; `ClinicSettings`, `TenantClinicSettings`, `ClinicEndpoint`, and the Clinic client types; `CoreAuthPersistedRefresh`, `CoreAuthSessionResult`, and `CoreAuthTokenResult`; installed configuration and tenant DTOs; first-sync and photo checkpoint state; pull rows, batches, apply results, SQL mappings, handlers, and orchestrators; IPC and ProgramData contracts. `IClinicApiClient` method signatures were not edited. Their parameter and return types now resolve through the contract namespaces.

#### SS-B07 serialization comparison

Each moved type body was taken from the declaration through its closing brace and compared with the pre-move source, ignoring usings, namespace declarations, and blank lines. The comparison covered all 22 types against the pre-move working-tree text and again against `HEAD` (`git show` of `ClinicApiModels.cs`, `ClinicAuthModels.cs`, and the three payload files). Body differences: 0. The same comparison after the using edits was also 0. No wire name, default, attribute, nullability, or mutability change was introduced. No backend project reference and no new assembly were added.

#### SS-B07 unused-code removal

Removed:

- `UserLicenseActivation` and the emptied `Licensing/Activation` folder. Before deletion, a repository search for `UserLicenseActivation`, `ValidateOnceWhenUserBecomesActiveAsync`, and `UserBecameInactive` found the declaration only in that file. `Program.cs` does not register it. `TenantLicenseSyncEligibility` constructs `ClientLicenseValidator` directly. No test, reflection, configuration, WiX, or packaging reference named the type. Documentation that calls it unused was left unchanged.
- `CorePushTableHandlers.CreateDefault` and `CoreFirstSyncTableHandlers.CreateDefault`, plus the usings that existed only for those methods. A repository search found the methods only at their definitions. `Program.cs` registers handlers from `Registrations`. No test or reflection caller was found. `Registrations` remains on both types.

Retained, and still present with consumers:

- `SyncScheduler` (Sync scheduling tests)
- `CoreDatabase(IConfiguration)`
- `NoOpSyncEngine`, `AllowAllTenantSyncEligibility`, and `NoOpPersonPhotoSyncOrchestrator` (Worker and Sync tests)
- `IClientLicenseValidator` and `ClientLicenseValidator`

`RuntimeCharacterizationTests` lost an unused `using Dentrooper360SyncService.Worker.Clinic.Auth`. That file names no Auth type.

#### SS-B07 nested workflow

Removed `sync-service/.github/workflows/installer.yml`. It was the only file under `sync-service/.github`, and that directory was removed with it. The root workflow `.github/workflows/sync-service-installer.yml` states that it replaces the nested file and that GitHub Actions does not load workflows from a nested project directory. No script, project, test, or WiX file invokes the nested file. Remaining mentions are documentation and the root workflow comment.

The nested file's unique behavior was not copied into active CI, and root workflows were not edited. The nested file triggers on push to `main` and `workflow_dispatch`, runs Worker, Sync, and Wizard tests without the exclusion filters, uses floating action tags and `dotnet-version: 10.0.x`, and assumes the workflow checkout root is `sync-service`. The active root workflow is `workflow_dispatch` only, pins the SDK from `global.json`, builds the Release bundle from the monorepo `sync-service` directory, checksums artifacts, and does not run tests.

#### SS-B07 verification record

`PersonPhotoSqlServerWorkflowTests` and `LifecycleIntegrationTests` were not run. Installers were not installed. SQL was not executed. The NuGet audit was not run. Packages and warning suppressions were not changed. Signing used no production credentials. The Bundle log contains no redistributable download. `mobile-app`, `backend-api`, and root `.github` workflows were not edited. No regression required a correction.

Warning identity for every NU1902/NU1903 line remains `System.Security.Cryptography.Pkcs` 9.0.11: NU1902 is GHSA-2fmv-rv2c-59x7 (moderate); NU1903 is GHSA-846f-f764-76mx (high). No other warning codes appeared. Managed build success and package compilation are not install or upgrade verification.

| Command | Exit | Warnings | Result |
| --- | --- | --- | --- |
| `dotnet build Dentrooper360SyncService.slnx -c Debug --nologo` | 0 | 8 (NU1902 and NU1903, as above). 0 errors. Elapsed 00:00:16.47. | Build succeeded. Matches SS-B00. |
| `dotnet build Dentrooper360SyncService.slnx -c Release --nologo` | 0 | 8 (same NU1902/NU1903 identities). 0 errors. Elapsed 00:00:08.30. | Build succeeded. Matches SS-B00. |
| `dotnet test tests/Dentrooper360SyncService.Tests/Dentrooper360SyncService.Tests.csproj -c Release --nologo --filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"` | 0 | 8 log lines, NU1902 and NU1903 on Worker and Tests. No other warning codes. | Failed 0, Passed 162, Skipped 0, Total 162. Duration 580 ms. Matches SS-B00. |
| `dotnet test tests/Dentrooper360SyncService.Sync.Tests/Dentrooper360SyncService.Sync.Tests.csproj -c Release --nologo` | 0 | None in the log. | Failed 0, Passed 15, Skipped 0, Total 15. Duration 148 ms. Matches SS-B00. |
| `dotnet test tests/Dentrooper360SyncService.Wizard.Tests/Dentrooper360SyncService.Wizard.Tests.csproj -c Release --nologo --filter "FullyQualifiedName!~LifecycleIntegrationTests"` | 0 | None in the log. | Failed 0, Passed 159, Skipped 0, Total 159. Duration 484 ms. Matches SS-B00. |
| `dotnet test tests/Dentrooper360SyncService.Management.Tests/Dentrooper360SyncService.Management.Tests.csproj -c Release --nologo` | 0 | None in the log. | Failed 0, Passed 21, Skipped 0, Total 21. Duration 1 s. Matches SS-B00. |
| `dotnet build src/Dentrooper360SyncService.Manager/Dentrooper360SyncService.Manager.csproj -c Release --nologo` | 0 | 0 warnings, 0 errors. Elapsed 00:00:01.83. | Build succeeded. Matches SS-B00. |
| `dotnet build src/Dentrooper360SyncService.Installer/Dentrooper360SyncService.Installer.wixproj -c Release --nologo` | 0 | 4 (Worker NU1902 and NU1903, each emitted twice). 0 errors. Elapsed 00:00:22.00. | Local compile succeeded. Output `src/Dentrooper360SyncService.Installer/bin/Release/Dentrooper360SyncService.msi`. Left unsigned because the Authenticode certificate is not configured. WiX source was not edited. This is not install verification. |
| `dotnet build src/Dentrooper360SyncService.Bundle/Dentrooper360SyncService.Bundle.wixproj -c Release --nologo` | 0 | 4 (Worker NU1902 and NU1903, each emitted twice). 0 errors. Elapsed 00:00:30.06. | Local compile succeeded. Output `src/Dentrooper360SyncService.Bundle/bin/Release/Dentrooper360SyncServiceSetup.exe`, left unsigned because the Authenticode certificate is not configured. No redistributable download. This is not install verification. |

### SS-B08 — Final verification

| Field | Value |
| --- | --- |
| Status | completed |
| Files changed | `sync-service/docs/maintenance/implementation-report.md` (created) and this tracker. No application source, tests, SQL, WiX, packages, or CI files were edited in this batch. |
| Verification commands and outcomes | Recorded in the SS-B08 verification record below and in [implementation-report.md](implementation-report.md). Commands ran from `sync-service` on 2026-12-17. Warning identities, safe-test counts, audit findings, assembly names, and package version `1.0.2` match SS-B00. |
| Blockers | None |
| Deferred work | None for this batch. ISSUE-017 through ISSUE-029 stay deferred and were not fixed. The cleanup protocol stays Active. |

#### SS-B08 verification record

The working-tree diff against HEAD was inspected. 235 changed C# files match HEAD after reversing namespace moves, the approved renames, test `sealed`, and the four `private` members. Remaining production differences are the approved file splits, HTTP contract move, `CreateDefault` removal, and the `Worker.Worker` qualification. Renamed engine, orchestrator, and test bodies match after reversing those names. All 22 contract type bodies are present in the pre-move source. Body differences: 0.

Protected boundaries hold. Worker `AssemblyName` and `RootNamespace` remain `Dentrooper360SyncService`. Version remains `1.0.2`. `InternalsVisibleTo` remains `Dentrooper360SyncService.Tests`. The executable remains `Dentrooper360SyncService.exe`. The service name remains `Dentrooper360SyncService`. Wizard `AssemblyName` remains `Dentrooper360SyncService.Wizard`, version `1.0.2`, `InternalsVisibleTo` `Dentrooper360SyncService.Wizard.Tests`, executable `Dentrooper360SyncService.Wizard.exe`. Wizard `sql` is unchanged (56 files). `ManagementIpcProtocol` is unchanged (`Dentrooper360SyncService.Management`; `GetStatus`, `TriggerSync`, `ReloadHostSettings`, `InvalidateCaches`). `TenantClinicSettingsResolver` still falls back to host `Clinic:ApiKey` and `Clinic:BaseUrl`. `ClinicSyncEngine` still discards `_ = photoSyncOrchestrator.StartAsync(...)`. `StartAsync` still returns `Task.CompletedTask` when the gate is busy and otherwise returns `Task.Run` with `CancellationToken.None`. No backend project reference and no new assembly. No `.csproj` or package change. Root `.github` workflows were not edited. The only CI change inside `sync-service` is the SS-B07 deletion of `sync-service/.github/workflows/installer.yml`.

No regression required a correction. No new known-issues entry was added. MSI and Bundle compilation is not install or upgrade verification. `AGENTS.md` cleanup references were not removed. The cleanup protocol was not retired.

SDK `dotnet --version` exited 0 and printed `10.0.402`. HEAD is `4a0e7d3a8a49087fafd01791fc3cc04519b993b4`, so the Worker and Wizard informational ProductVersion is `1.0.2+4a0e7d3a8a49087fafd01791fc3cc04519b993b4`. FileVersion remains `1.0.2.0`. The `Version` property was not changed. The bundle FileVersion and ProductVersion are `1.0.2`. MSI Property table: ProductName `Dentrooper 360 Synchronization Service`, ProductVersion `1.0.2`, UpgradeCode `{6F1C2A84-9B37-4E5D-A1C8-3D7E9F0B2A46}`. Published executables, the MSI, and the bundle were left unsigned. The bundle log contains no redistributable download.

Warning identity for every NU1902/NU1903 line remains `System.Security.Cryptography.Pkcs` 9.0.11: NU1902 is GHSA-2fmv-rv2c-59x7 (moderate); NU1903 is GHSA-846f-f764-76mx (high). The audit exit code 1 is that same baseline.

| Command | Exit | Warnings | Result |
| --- | --- | --- | --- |
| `dotnet build Dentrooper360SyncService.slnx -c Debug --nologo` | 0 | 8 (NU1902 and NU1903, as above). 0 errors. Elapsed 00:00:10.45. | Build succeeded. Matches SS-B00. |
| `dotnet build Dentrooper360SyncService.slnx -c Release --nologo` | 0 | 8 (same NU1902/NU1903 identities). 0 errors. Elapsed 00:00:04.15. | Build succeeded. Matches SS-B00. |
| `dotnet test tests/Dentrooper360SyncService.Tests/Dentrooper360SyncService.Tests.csproj -c Release --nologo --filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"` | 0 | 8 log lines, NU1902 and NU1903 on Worker and Tests. No other warning codes. | Failed 0, Passed 162, Skipped 0, Total 162. Duration 617 ms. Matches SS-B00. |
| `dotnet test tests/Dentrooper360SyncService.Sync.Tests/Dentrooper360SyncService.Sync.Tests.csproj -c Release --nologo` | 0 | None in the log. | Failed 0, Passed 15, Skipped 0, Total 15. Duration 151 ms. Matches SS-B00. |
| `dotnet test tests/Dentrooper360SyncService.Wizard.Tests/Dentrooper360SyncService.Wizard.Tests.csproj -c Release --nologo --filter "FullyQualifiedName!~LifecycleIntegrationTests"` | 0 | None in the log. | Failed 0, Passed 159, Skipped 0, Total 159. Duration 579 ms. Matches SS-B00. |
| `dotnet test tests/Dentrooper360SyncService.Management.Tests/Dentrooper360SyncService.Management.Tests.csproj -c Release --nologo` | 0 | None in the log. | Failed 0, Passed 21, Skipped 0, Total 21. Duration 1 s. Matches SS-B00. |
| `dotnet build src/Dentrooper360SyncService.Manager/Dentrooper360SyncService.Manager.csproj -c Release --nologo` | 0 | 0 warnings, 0 errors. Elapsed 00:00:01.82. | Build succeeded. Matches SS-B00. |
| `powershell -NoProfile -File ../.github/scripts/Invoke-NuGetVulnerabilityAudit.ps1 -Root . -OutputDirectory artifacts/audit` | 1 | Audit findings, not a compile warning. | 4 findings, all `System.Security.Cryptography.Pkcs` 9.0.11: high GHSA-846f-f764-76mx and moderate GHSA-2fmv-rv2c-59x7, each on Worker and on `Dentrooper360SyncService.Tests`. Matches SS-B00. This exit code is the baseline identity. |
| `dotnet build src/Dentrooper360SyncService.Installer/Dentrooper360SyncService.Installer.wixproj -c Release --nologo` | 0 | 4 (Worker NU1902 and NU1903, each emitted twice). 0 errors. Elapsed 00:00:20.09. | Local compile succeeded. Output `src/Dentrooper360SyncService.Installer/bin/Release/Dentrooper360SyncService.msi`. Left unsigned. This is not install or upgrade verification. |
| `dotnet build src/Dentrooper360SyncService.Bundle/Dentrooper360SyncService.Bundle.wixproj -c Release --nologo` | 0 | 4 (Worker NU1902 and NU1903, each emitted twice). 0 errors. Elapsed 00:00:33.67. | Local compile succeeded. Output `src/Dentrooper360SyncService.Bundle/bin/Release/Dentrooper360SyncServiceSetup.exe`, FileVersion `1.0.2`, ProductVersion `1.0.2`, left unsigned. No redistributable download. This is not install or upgrade verification. |

## 20. Batch status summary

| Batch | Status |
| --- | --- |
| write-plan | completed |
| SS-B00 | completed |
| SS-B01 | completed |
| SS-B02 | completed |
| SS-B03 | completed |
| SS-B04 | completed |
| SS-B05 | completed |
| SS-B06 | completed |
| SS-B07 | completed |
| SS-B08 | completed |
