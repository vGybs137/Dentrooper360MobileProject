# Synchronization Service Codebase Assessment

## 1. Document information

| Field | Value |
| --- | --- |
| Document | Synchronization service codebase assessment |
| Status | Assessment baseline; not an approved standards document |
| Scope | `sync-service` only |
| Branch | `refactor/codebase-standrization` |
| Commit | `c9caaf1bdb14d8c09ec5fef8107601f83f52f1d8` |
| Assessed on | 2026-12-13 |
| Governing documents | `AGENTS.md`, `docs/engineering/principles.md`, `docs/maintenance/cleanup-plan.md`, `docs/maintenance/known-issues.md` |
| Mode | Read-only source assessment under the active cleanup protocol |
| Backend contract inspection | Working tree at the assessed commit; `SyncController` last changed in `ef3ecc9fbe3422aee4007864aec0266ebbe1144e`. Backend implementation was not modified. |

This document records the observed synchronization-service organization, conventions, inconsistencies, cleanup candidates, and deferred defects. Proposed conventions in section 20 are candidates only. They are not approved standards.

## 2. Executive summary

The synchronization service is a .NET 10 Windows agent that installs a background service, provisions least-privilege SQL access to a clinic Core database, and synchronizes that database with the Clinic API. The implemented architecture is a pragmatic multi-project design: `Dentrooper360SyncService.Sync` owns scheduling, tenant locks, status, IPC contracts, and on-disk layout constants; `Dentrooper360SyncService.Worker` owns the Windows Service host, Clinic API client, SQL handlers, licensing, and the concrete sync engine; `Management` plus `Manager` provide the local administrative UI; `Wizard`, `Installer`, and `Bundle` provide setup, MSI packaging, and the bootstrapper.

The dominant organizational pattern is one production project per operational role, with feature folders inside each project. Synchronization is direction-oriented: first sync, person photos, Core pull, Core ack, and Core push. Equivalent pull handlers for persons, patients, and appointments are highly regular. Push and first-sync handlers are table-name plus stored-procedure registrations rather than per-table classes.

The most useful cleanup work is consistency work that preserves behavior: documentation drift, unused internal types, mixed test-class sealing, mixed interface placement, duplicated SID/ACL helpers across project boundaries, file names that do not match the first declared type, and namespace flattening in the Wizard. Architectural boundary changes, installer/SQL/IPC contract moves, and defect fixes require separate approval or later remediation.

Build baseline: Debug and Release solution builds of the managed projects succeeded with NuGet advisory warnings for transitive `System.Security.Cryptography.Pkcs` 9.0.11. Safe test baseline: 162 + 15 + 159 + 21 passed, 0 failed. The photo SQL workflow test and the lifecycle integration tests were not executed because they mutate a local database or ProgramData. The NuGet audit failed with High and Moderate advisories on that transitive package. Those outcomes are recorded and were not changed.

## 3. Assessment scope and methodology

Inspected:

- Solution and project files, target frameworks, package references, and project references.
- All seven production projects named in the request, plus four test projects, SQL scripts, installer resources, documentation, and CI workflows.
- Source organization, namespaces, naming, C# conventions, and project responsibilities.
- Synchronization workflows in Worker `Sync/Core` and the scheduling engine in `Dentrooper360SyncService.Sync`.
- Test organization and repository-approved local build/test commands.

Method:

- Verified the actual repository tree rather than assuming the requested project list was complete. The list matched the solution, with the addition of four test projects and supporting docs/CI.
- Compared declared project references with observed usage.
- Sampled equivalent types across tables, projects, and layers rather than treating every formatting difference as a separate finding.
- Distinguished internal names from serialized, database, configuration, installer, and IPC names.
- Inspected backend Core sync routes and request JSON names only as integration contracts.
- Recorded defects without changing them.

Out of scope: separate assessment of `backend-api` and `mobile-app`. Those projects were considered only as counterparts of synchronization contracts.

## 4. Repository and solution structure

### 4.1 Directory tree

```text
sync-service/
  Dentrooper360SyncService.slnx
  .gitignore
  .vscode/settings.json
  .github/workflows/installer.yml
  docs/
    Synchronization-Service-Architecture.md
    Tenant-Registry.md
    assets/service-algorithm.png
  src/
    Dentrooper360SyncService.Bundle/
      Bundle.wxs
      GenerateWizardPayloads.ps1
    Dentrooper360SyncService.Installer/
      Package.wxs
      ci/{Publish-Artifacts.ps1,Sign-File.ps1}
    Dentrooper360SyncService.Management/
      Configuration/{Host,Paths,Security,Tenant}/
      Diagnostics/
      Ipc/
      Logging/
      ServiceControl/
    Dentrooper360SyncService.Manager/
      Forms/
      Pages/
      Theming/
      Workspace/
      Program.cs
      app.manifest
    Dentrooper360SyncService.Sync/
      Concurrency/
      Engine/
      FirstSync/
      ManagementIpc/
      Orchestration/
      Registry/
      Scheduling/
      Status/
      Tenant/
    Dentrooper360SyncService.Wizard/
      Application/{Session}/
      Connection/{Browse,Odbc,Test}/
      Maintenance/{Completion,Config,Entry,Repair,Upgrade}/
      Provisioning/{Config,Logging,Package,Permissions,Sql}/
      Silent/{Password,Policy}/
      Validation/{Completion,Folder,Inspection,Rules}/
      Wizard/{Form,Session}/
      sql/
    Dentrooper360SyncService.Worker/
      Clinic/{Auth}/
      Configuration/{Tenant}/
      Cryptography/
      Data/
      Licensing/{Activation,Evaluation,Failure,Maintenance,Reader,Validator}/
      Logging/
      Management/
      Sync/Common/Tables/
      Sync/Core/{Ack,FirstSync,PersonPhotos,Pull,Push}/
      Tenant/
      Program.cs
      Worker.cs
  tests/
    Dentrooper360SyncService.Tests/
    Dentrooper360SyncService.Sync.Tests/
    Dentrooper360SyncService.Wizard.Tests/
    Dentrooper360SyncService.Management.Tests/
    LifecycleTestMatrix.md
```

Generated output (`bin/`, `obj/`, `artifacts/`) is omitted. Repository-level CI lives in `.github/workflows/sync-service.yml` and `.github/workflows/sync-service-installer.yml`. There is no `sync-service/AGENTS.md`, no `Directory.Build.props`, and no sync-service `.editorconfig`.

### 4.2 Projects

| Project | Responsibility | TFM | Direct project references |
| --- | --- | --- | --- |
| `Dentrooper360SyncService.Worker` | Windows Service host, Clinic API, SQL handlers, licensing, concrete sync engine | `net10.0` | Sync |
| `Dentrooper360SyncService.Sync` | Scheduling, tenant lock, status store, IPC contracts, tenant layout constants | `net10.0` | none |
| `Dentrooper360SyncService.Management` | Host/tenant file stores, DPAPI, ACLs, service control, IPC client, diagnostics | `net10.0-windows` | Sync |
| `Dentrooper360SyncService.Manager` | WinForms management UI | `net10.0-windows` | Management |
| `Dentrooper360SyncService.Wizard` | Burn bootstrapper UI, silent setup, SQL provisioning | `net10.0-windows` | Sync |
| `Dentrooper360SyncService.Installer` | WiX MSI: service registration and published payloads | WiX SDK 5.0.2 | publishes Worker and Manager |
| `Dentrooper360SyncService.Bundle` | WiX bundle: desktop runtime, MSI, Wizard payloads | WiX SDK 5.0.2 | Installer, Wizard |
| `Dentrooper360SyncService.Tests` | Worker/engine tests | `net10.0` | Worker |
| `Dentrooper360SyncService.Sync.Tests` | Scheduling and orchestration tests | `net10.0` | Sync |
| `Dentrooper360SyncService.Wizard.Tests` | Setup policy, SQL package, and installer-adjacent tests | `net10.0-windows` | Wizard |
| `Dentrooper360SyncService.Management.Tests` | Management store, ACL, path, and IPC tests | `net10.0-windows` | Management |

All managed projects enable nullable reference types and implicit usings. The repository SDK is pinned by root `global.json` to `10.0.402` with roll-forward disabled.

Worker `RootNamespace` and `AssemblyName` are `Dentrooper360SyncService` / `Dentrooper360SyncService`, not the project folder name. Product version is `1.0.2` on Worker and Wizard; Sync, Management, and Manager declare `1.0.0`.

### 4.3 External dependencies

| Project | Packages |
| --- | --- |
| Worker | `Microsoft.Data.SqlClient` 6.1.7, `System.Security.Cryptography.ProtectedData` 10.0.12, Hosting / WindowsServices / Http 10.0.12 |
| Sync | `Microsoft.Extensions.Logging.Abstractions` 10.0.12 |
| Management | `System.IO.FileSystem.AccessControl` 5.0.0, ProtectedData 10.0.12, ServiceController 10.0.12 |
| Wizard | SqlClient 6.1.7, Odbc 10.0.12, FileSystem.AccessControl 5.0.0, ServiceController 10.0.12, WixToolset.BootstrapperApplicationApi 5.0.2 |
| Installer | `WixToolset.Util.wixext` 5.0.2 |
| Bundle | `WixToolset.Bal.wixext` 5.0.2, `WixToolset.Netfx.wixext` 5.0.2 |
| Tests | Test.Sdk 17.14.1, xunit 2.9.3, xunit.runner.visualstudio 3.1.4; Worker tests also reference SqlClient, Configuration, and Logging.Abstractions |

### 4.4 Deployment, documentation, and enforcement

- Installation is a WiX MSI plus Burn bundle. The bundle embeds the .NET Desktop Runtime 10.0.9 x64 installer and uses the Wizard as the bootstrapper application.
- CI for verification is `.github/workflows/sync-service.yml`: four Release test projects, Manager Release build, and NuGet vulnerability audit. Destructive SQL and lifecycle opt-in variables are asserted unset.
- CI for packaging is `.github/workflows/sync-service-installer.yml`, `workflow_dispatch` only. It builds the Release bundle and checksums artifacts. It does not install the product.
- `sync-service/.github/workflows/installer.yml` is a nested workflow. The root installer workflow comment states that GitHub Actions does not load workflows from a nested project directory.
- Existing documentation is `docs/Synchronization-Service-Architecture.md`, `docs/Tenant-Registry.md`, and `tests/LifecycleTestMatrix.md`. There is no sync-service engineering-standards document.
- Enforcement is compile-time plus CI. There is no formatting or architecture-test gate.

## 5. Architecture and dependency analysis

### 5.1 Observed architecture

The service is a Windows background agent with:

- Host composition in Worker `Program.cs`.
- Scheduling, concurrency, and run coordination in `Dentrooper360SyncService.Sync`.
- Concrete synchronization behavior in Worker `Sync/Core` and `ClinicPullSyncEngine`.
- Clinic HTTP transport in Worker `Clinic`.
- SQL access through stored procedures via `ICoreDatabase`.
- Local administration split between Management (operations) and Manager (WinForms).
- Installation split among Wizard (setup logic), Installer (MSI), and Bundle (bootstrapper).

This matches a role-oriented multi-project design more closely than a layered domain model. Persistence is stored-procedure based. There is no ORM and no C# transaction API usage.

The architecture document describes a target operational model. Several statements describe intended behavior that the current code implements differently, including explicit tenant context without ambient current-tenant state, persistent run history, and license grace during temporary licensing failure. Those differences are recorded as documentation discrepancies, not as authorization to change runtime behavior.

### 5.2 Declared project dependencies

```mermaid
flowchart TD
  Worker[Dentrooper360SyncService.Worker]
  Sync[Dentrooper360SyncService.Sync]
  Management[Dentrooper360SyncService.Management]
  Manager[Dentrooper360SyncService.Manager]
  Wizard[Dentrooper360SyncService.Wizard]
  Installer[Dentrooper360SyncService.Installer]
  Bundle[Dentrooper360SyncService.Bundle]
  WorkerTests[Dentrooper360SyncService.Tests]
  SyncTests[Dentrooper360SyncService.Sync.Tests]
  WizardTests[Dentrooper360SyncService.Wizard.Tests]
  ManagementTests[Dentrooper360SyncService.Management.Tests]

  Worker --> Sync
  Management --> Sync
  Manager --> Management
  Wizard --> Sync
  Bundle --> Installer
  Bundle --> Wizard
  Installer -.->|publish| Worker
  Installer -.->|publish| Manager
  WorkerTests --> Worker
  SyncTests --> Sync
  WizardTests --> Wizard
  ManagementTests --> Management
```

No circular project references were found. Wizard and Management both depend on Sync for layout constants, first-sync marker files, IPC contracts, and status models. Manager does not reference Worker. Worker does not reference Management.

### 5.3 Observed implementation-level dependencies

| Observation | Evidence | Assessment against principles |
| --- | --- | --- |
| Sync engine implementation lives in Worker | `ClinicPullSyncEngine` implements `ISyncEngine` from Sync | Current ownership; moving types would be an architectural change (EP-009) |
| Worker handlers use `Dentrooper360SyncService.Sync.Core.*` namespaces | Pull/push/first-sync/ack/photo types | Namespace does not match the Worker project name (EP-002) |
| Singleton handlers resolve tenant SQL through AsyncLocal runtime | `TenantRuntimeAccessor`, `TenantScopedCoreDatabase` | Ambient tenant context; architecture text prefers explicit context (EP-013) |
| License reader depends on concrete `CoreDatabase` | `LicenseDataReader(CoreDatabase database)` | Narrower than `ICoreDatabase` used by handlers (EP-008) |
| Management owns file/ACL operations used by Manager | `HostServiceConfigStore`, `TenantRegistryStore`, `ProgramDataAcl` | UI/business separation is present for Manager (EP-006) |
| Wizard owns provisioning and also hosts WinForms pages | `CoreSql`, `SetupWizardForm` | Setup UI and provisioning live in one project (EP-006) |
| Shared SID calculation is copied | `ServiceAccountSid` in Management and Wizard; equivalent helper in Worker `ServiceLogDirectory` | Duplicated operational knowledge across project boundaries (EP-004) |

### 5.4 Comparison with approved principles

The current design already practices separation of operational roles at project level (EP-006), uses composition and focused handlers (EP-010), and keeps tenant database credentials in per-tenant or host secret files (EP-013). Deviations that matter for later standards are engine placement, ambient tenant runtime, duplicated security helpers, and documentation that describes intended rather than current behavior. Those are existing patterns, not automatic defects (EP-020).

## 6. Build and test baseline

Environment: Windows, SDK `10.0.402`, working tree on the assessed commit. Commands were run from the repository root or `sync-service` as noted. `D360_RUN_SQLSERVER_TESTS` and `D360_RUN_LIFECYCLE_INTEGRATION_TESTS` were unset.

| Command | Outcome |
| --- | --- |
| `dotnet build sync-service/Dentrooper360SyncService.slnx -c Debug --nologo -bl:sync-service/artifacts/logs/debug.binlog` | Succeeded. 8 warnings: NU1902 and NU1903 for `System.Security.Cryptography.Pkcs` 9.0.11 on Worker and Worker tests. WiX Installer and Bundle projects were not compiled by this solution build. |
| `dotnet build sync-service/Dentrooper360SyncService.slnx -c Release --nologo -bl:sync-service/artifacts/logs/release.binlog` | Succeeded. Same warnings. WiX projects were not compiled. |
| `dotnet test tests/Dentrooper360SyncService.Tests/Dentrooper360SyncService.Tests.csproj -c Release --filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"` | Passed 162, Failed 0, Skipped 0. Duration 1 s. The photo SQL workflow test was excluded because it drops and recreates a local database. |
| `dotnet test tests/Dentrooper360SyncService.Sync.Tests/Dentrooper360SyncService.Sync.Tests.csproj -c Release` | Passed 15, Failed 0, Skipped 0. |
| `dotnet test tests/Dentrooper360SyncService.Wizard.Tests/Dentrooper360SyncService.Wizard.Tests.csproj -c Release --filter "FullyQualifiedName!~LifecycleIntegrationTests"` | Passed 159, Failed 0, Skipped 0. Lifecycle integration tests were excluded because they write ProgramData and attempt SQL provisioning. |
| `dotnet test tests/Dentrooper360SyncService.Management.Tests/Dentrooper360SyncService.Management.Tests.csproj -c Release` | Passed 21, Failed 0, Skipped 0. |
| `dotnet build src/Dentrooper360SyncService.Manager/Dentrooper360SyncService.Manager.csproj -c Release --nologo` | Succeeded. 0 warnings. |
| `powershell -NoProfile -File ../.github/scripts/Invoke-NuGetVulnerabilityAudit.ps1 -Root . -OutputDirectory artifacts/audit` | Failed with exit code 1. High advisory GHSA-846f-f764-76mx and Moderate advisory GHSA-2fmv-rv2c-59x7 on transitive `System.Security.Cryptography.Pkcs` 9.0.11 for Worker and Worker tests. |

CI test commands run the four projects without the assessment filters. The unfiltered CI suite was not executed, because it would run the excluded SQL and ProgramData tests.

`dotnet build` of the solution did not produce MSI or bundle artifacts. Installer packaging was not executed. Installers, provisioning scripts, and service installation were not executed.

`pwsh` availability was not required for the audit; the script ran under Windows PowerShell.

## 7. File and folder organization

### 7.1 Dominant patterns

- One type per file is the usual rule, with intentional exceptions for closely related types.
- Worker, Sync, Management, and Manager namespaces generally match folder paths, with the Worker root namespace omitting `.Worker`.
- Sync is organized by technical role: `Scheduling`, `Orchestration`, `Concurrency`, `Status`, `Registry`.
- Worker synchronization is organized by direction, then technical role (`Abstraction`, `Orchestration`, `Context`, `Sql` or `Tables`).
- Pull tables have per-table folders. Push and first-sync use shared SQL handler classes plus registration tables.
- Wizard folders are feature-oriented (`Connection`, `Provisioning`, `Maintenance`, `Silent`, `Validation`, `Wizard`).
- Manager is organized as `Forms`, `Pages`, `Theming`, and `Workspace`.

### 7.2 Exceptions and inconsistencies

| Pattern | Dominant | Exceptions |
| --- | --- | --- |
| Namespace vs folder | Folder-aligned namespaces | Wizard namespaces omit intermediate folders such as `Form`, `Pages`, `Browse`, and `Sql` |
| Interface placement | Own file for many ports | Person-photo interfaces share implementation files |
| DI registration | Explicit `Program.cs` registrations | Push and first-sync handlers are registered from static tables |
| Shared helpers | Local copies per project | SID and ACL logic is repeated in Worker, Wizard, and Management |
| Multi-type files | Related DTOs and enums | `ClinicApiModels.cs`, `TenantModels.cs`, `SyncStatusModels.cs`, `ManagementIpcProtocol.cs` |
| Test project naming | `*.Tests` matching the production project | Worker tests are named `Dentrooper360SyncService.Tests` |

Files with multiple related types are common and usually justified: API models, tenant DTOs, status snapshots, and IPC request/response types.

Wizard `GlobalUsings.cs` imports the flattened Wizard namespaces, which makes the namespace/folder mismatch an established local pattern rather than an isolated accident.

## 8. Naming conventions

### 8.1 Observed conventions

| Element | Dominant convention | Examples |
| --- | --- | --- |
| Projects | `Dentrooper360SyncService.<Role>` | `Dentrooper360SyncService.Worker` |
| Namespaces | Project role plus folders, except Worker root and Wizard flattening | `Dentrooper360SyncService.Sync.Scheduling` |
| Types | PascalCase | `CorePushSyncOrchestrator` |
| Interfaces | `I` prefix | `ICorePullTableHandler` |
| Methods | PascalCase; async methods usually end with `Async` | `HandleAsync`, `ClaimAsync` |
| Private fields | `_camelCase` | `_registry`, `_connectionString` |
| Constants | PascalCase | `SyncTableNames.CorePushLimit` |
| Files | Match primary type | `CorePullSyncOrchestrator.cs` |
| Serialized contracts | snake_case JSON names on requests | `customer_id`, `batch_id` |
| SQL objects | `SP_`, `TR_`, `TB_` prefixes | `SP_ClaimPushPersons` |
| Configuration files | kebab or dotted names under ProgramData | `service-config.json`, `tenants.json` |

### 8.2 Representative inconsistencies

- `ClinicPullSyncEngine` orchestrates first sync, photos, pull, ack, and push.
- `CoreFirstSyncSyncOrchestrator`, `CoreFirstSyncSyncResult`, and `ICoreFirstSyncSyncOrchestrator` repeat `Sync`.
- File names that do not match the first declared type include `HostServiceConfig.cs`, `TenantModels.cs`, `InstallationDiagnostics.cs`, `ServiceLogCatalog.cs`, `SyncWindowsService.cs`, `ManagerWorkspace.cs`, `SyncStatusModels.cs`, `SetupRequest.cs`, `ClinicApiModels.cs`, `ClinicAuthModels.cs`, `ServiceDeployment.cs`, `LicenseEvaluation.cs`, `CoreFirstSyncState.cs`, photo files, and `RuntimeCharacterizationTests.cs`.
- `PersonPhotoSyncOrchestrator.Start` has no `Async` suffix and returns a `Task`.
- Management and Manager are adjacent names for library versus UI.
- Worker tests use the product assembly name rather than `Worker.Tests`.

Public, serialized, database, configuration, installer, and IPC names must remain unchanged during cleanup (EP-012). Internal type, file, and folder names may be aligned later if behavior and reflection/DI discovery remain equivalent.

## 9. C# coding conventions

Counts below cover 327 `.cs` files, including tests.

| Topic | Dominant usage | Competing usage |
| --- | --- | --- |
| Namespaces | File-scoped (`namespace X;`), 324 files | Three files have no namespace declaration (`Program.cs` files using top-level statements or equivalent) |
| Constructors | Primary constructors on services, handlers, orchestrators, and hosted services | Traditional constructors remain where overloads or optional dependencies exist, for example `CoreAuthSessionService`, `MultiTenantSyncScheduler`, and `CoreDatabase` |
| Sealing | Production classes and records are almost always `sealed` | Many test classes are unsealed (`public class ...Tests`); Management test classes are usually sealed |
| Records | Used for results, registrations, and snapshots | Payloads and state objects are classes |
| Nullability | Enabled everywhere | DTOs use nullable strings for optional JSON fields |
| Required / init | Common on contexts and request models | State files use mutable `set` properties |
| Typing | Explicit types dominate | `var` is used in handlers and setup code |
| Members | Explicit access modifiers | Wizard and Manager UI types are `internal`; Management stores are `public` |
| Async | `Async` suffix is the common style | Cancellation tokens are usually present on I/O methods |
| Exceptions | Cancellation is rethrown at sync boundaries | Broad `catch (Exception)` exists at tenant, scheduler, and apply boundaries |
| Comments | Sparse XML docs on operational types | SQL scripts use header comments |
| Formatting | 4-space indentation, no tabs in scanned files | Brace style is consistent Allman |
| Usings | Implicit usings enabled | Wizard uses global usings for flattened namespaces |

Primary constructors usually use the parameter names directly rather than copying into `_camelCase` fields. Traditional constructors copy into `_camelCase` fields. That split follows constructor style rather than project role.

These differences look accidental except where overloads, WinForms designer-style construction, or test discovery conventions apply.

## 10. Synchronization engine assessment

### 10.1 Lifecycle

```mermaid
sequenceDiagram
  participant Sched as MultiTenantSyncScheduler
  participant Elig as TenantLicenseSyncEligibility
  participant Coord as TenantSyncCoordinator
  participant Engine as ClinicPullSyncEngine
  participant Auth as CoreAuthSessionService
  participant First as CoreFirstSyncSyncOrchestrator
  participant Photos as PersonPhotoSyncOrchestrator
  participant Pull as CorePullSyncOrchestrator
  participant Ack as CoreAckSyncOrchestrator
  participant Push as CorePushSyncOrchestrator
  participant Api as ClinicApiClient
  participant Sql as ICoreDatabase

  Sched->>Elig: EvaluateAsync(tenant)
  Elig->>Sql: SP_GetLicenseData
  Sched->>Coord: RunAsync(context)
  Coord->>Engine: RunAsync
  Engine->>Auth: EstablishAsync if needed
  Engine->>First: HandleAsync if first sync incomplete
  First->>Sql: SP_FirstSync* pages
  First->>Api: POST api/sync/core/first-sync
  Engine->>Photos: Start after first sync completed
  Photos->>Sql: SP_FirstSyncPersonPhotos / SP_ReadPersonPhotosByIds
  Photos->>Api: POST api/sync/core/person-photos
  Engine->>Pull: HandleAsync
  Pull->>Api: POST api/sync/core/pull
  Pull->>Sql: SP_ApplyPerson/Patient/AppointmentSync
  Engine->>Ack: HandleAsync
  Ack->>Api: POST api/sync/core/ack
  Engine->>Push: HandleAsync
  Push->>Sql: SP_ClaimPush* then SP_AckPushOutbox
  Push->>Api: POST api/sync/core/push
```

Supported operations:

| Direction | Trigger | Orchestration |
| --- | --- | --- |
| License gate | Before each tenant run | `TenantLicenseSyncEligibility` caches valid results for five minutes |
| Core first sync | Each run until completed | `CoreFirstSyncSyncOrchestrator` pages Core tables and posts created-style batches |
| Person photos | After first sync is completed | `PersonPhotoSyncOrchestrator.Start` runs a background slice with a 20-second budget |
| Core pull | Every incremental run | `CorePullSyncOrchestrator` applies persons, patients, then appointments |
| Core ack | After a pull that returned changes | `CoreAckSyncOrchestrator` posts created identities, errors, and conflicts |
| Core push | After pull/ack unless pull/ack stopped the run | `CorePushSyncOrchestrator` claims outbox rows and posts up to 40 batches |

### 10.2 Component map

| Component | Location | Notes |
| --- | --- | --- |
| Engine facade | Worker `Sync/ClinicPullSyncEngine` | Resolves tenant, authenticates, runs first sync then pull/ack/push |
| Scheduler | Sync `MultiTenantSyncScheduler` | Parallel between tenants, default interval two minutes, default concurrency 4 |
| Coordinator | Sync `TenantSyncCoordinator` | Per-tenant lock, cancellation, failure isolation |
| Table names and order | Worker `SyncTableNames` | Pull, push, and first-sync orders are explicit arrays |
| Push handlers | `SqlCorePushTableHandler` plus `CorePushTableHandlers.Registrations` | One handler instance per registered table |
| First-sync handlers | `SqlCoreFirstSyncTableHandler` plus `CoreFirstSyncTableHandlers.Registrations` | Page reads by `@AfterKey` and `@Limit` |
| Pull handlers | Per-table handler, batch preparer, and SQL applicator | Persons, patients, appointments |
| API client | `ClinicApiClient` | Named `HttpClient`, 3-minute timeout, bearer token, one 401 re-auth retry |
| SQL accessor | `ICoreDatabase` / `TenantScopedCoreDatabase` | Opens a connection per operation |
| First-sync state | `FileCoreFirstSyncStateStore` | Durable JSON checkpoint with backup file |
| Photo state | `FilePhotoSyncStateStore` | Durable per-tenant photo checkpoint |
| Run status | `InMemorySyncStatusStore` | Process memory, last 100 history entries |

### 10.3 Handler comparison

Within Core pull, handlers are structurally equivalent: sealed class, primary constructor, table name, batch preparation, per-row apply, and result recording into created/updated/deleted counts plus ack issues. Differences are entity-specific mapping and stored-procedure parameters.

Within Core push and first sync, handlers are shared SQL classes parameterized by table name and procedure name. That is intentional.

Across directions, differences are intentional: first sync pages historical rows; pull applies Clinic changes through apply procedures; push claims outbox rows and hydrates payloads from procedure result columns.

Accidental or incomplete differences:

- Missing Core push handlers are skipped. Missing first-sync handlers are skipped with a warning. Missing Core pull handlers record `CORE_PULL_SYNC_TABLE_HANDLER_NOT_REGISTERED`.
- `SyncTableNames.CorePush` includes `customer_default_currencies`. `CorePushTableHandlers.Registrations` does not register that table, and no claim procedure for it is packaged.
- First sync excludes `customer_default_currencies` with a comment that no Core source procedure exists.

### 10.4 Push, pull, batch, ack, retry, and transactions

Push claim order follows `SyncTableNames.CorePush`. Each batch claims at most 250 rows. Tables before payments are limited to 100 rows, and 50 slots are reserved so payments can still be claimed. Unknown operations are treated as updates. After a successful Clinic push, `SP_AckPushOutbox` marks claimed rows completed. Soft errors in the push response fail the batch. A failed push leaves claimed rows reclaimable (`Status IN (0, 1)`).

Pull requests `persons`, `patients`, and `appointments` with limit 250. Handlers apply rows one at a time through apply procedures. Apply procedures implement their own retry loops for identity collisions. Pull errors and conflicts are posted to ack. If pull errors or conflicts exist, the run is marked failed, and push still runs unless pull or ack itself failed.

First sync uses a one-minute budget, 1,000-row pages, a 2,000-row / 8 MB request budget, and durable checkpoints. Uncertain timeouts reuse `PendingBatchId`. A checkpoint on persons or later re-drains lookup tables when `LookupsAcknowledged` is false.

C# code does not open SQL transactions. Claim, apply, and ack procedures own transactional behavior. `SP_ClaimPushPersons` begins a transaction and uses `UPDLOCK, READPAST`.

HTTP retry is limited to one re-authentication after 401. There is no general transport retry loop. Failed tenant runs are retried by the next scheduler interval, except quiet successes wait five minutes.

Idempotency for first sync uses durable batch ids and checkpoints. Push idempotency relies on outbox claim/ack state. Pull create acknowledgements send Core identities back to the Clinic API.

If first sync fails, incremental sync still runs. If incremental sync then succeeds, the overall run is marked failed with the first-sync error.

Synchronization algorithms, validation rules, transaction behavior, processing order, retry policy, idempotency, and conflict handling were inspected only. They were not changed.

### 10.5 Backend integration contracts

Inspected routes on the current backend tree:

| Client call | Backend route |
| --- | --- |
| `POST api/sync/core/pull` | `SyncController` `core/pull` |
| `POST api/sync/core/push` | `core/push` |
| `POST api/sync/core/first-sync` | `core/first-sync` |
| `POST api/sync/core/ack` | `core/ack` |
| `POST api/sync/core/person-photos` | `core/person-photos` |
| `GET api/auth/verify-customer?customerId=&productId=` | `AuthController` |
| `POST api/auth/refresh` | auth refresh |

Request JSON uses snake_case names such as `customer_id` and `batch_id`. Response models rely on case-insensitive deserialization. These routes, JSON names, and payload shapes are compatibility boundaries.

## 11. Windows Service and worker assessment

`Program.cs` builds a generic host, adds Windows Service support with service name `Dentrooper360SyncService`, and registers two hosted services: `Worker` and `ManagementIpcHostedService`.

`Worker.ExecuteAsync` logs the deployment mode and runs `MultiTenantSyncScheduler.RunAsync` until cancellation. Cancellation during stop is swallowed. Scheduler and tenant failures are logged and do not stop the service.

Scheduling:

- Automatic rounds run enabled tenants concurrently up to `MaxConcurrentTenants`.
- Manual requests from IPC are drained before the automatic round and wake the wait loop.
- A tenant already synchronizing is skipped by `TenantExecutionLock`.
- Quiet successful runs with no row changes wait five minutes.

All application services registered in `Program.cs` are singletons. That matches a long-running service with per-tenant caches.

Configuration loading prefers installed ProgramData settings. Scheduler interval and concurrency come from `service-config.json` when present. Deployment mode comes from installed configuration, otherwise from `Deployment:Mode`, defaulting to OnPremise.

Tenant isolation uses per-tenant registration, database factory cache, auth session cache, and execution lock. Handlers receive the active tenant through `TenantRuntimeAccessor` AsyncLocal state for the duration of a run.

Logging uses the generic host plus `RollingFileLoggerProvider`, writing daily files under ProgramData `Logs\Service`. Log timestamps use local time. Sync state timestamps use UTC.

Failure recovery:

- Tenant exceptions become failed run results.
- First-sync state is durable and can resume.
- Photo state is durable and retries unresolved photos after a cooldown.
- Status history is not durable across process restart.
- Service recovery actions in the MSI restart the service after failure, with a 60-second delay.

`ManagementIpcHostedService` listens on named pipe `Dentrooper360SyncService.Management`, allows up to four instances, and dispatches `GetStatus`, `TriggerSync`, `ReloadHostSettings`, and `InvalidateCaches`.

## 12. Installer and bundle assessment

The Bundle is a WiX Burn bootstrapper named `Dentrooper360SyncServiceSetup`. It chains the Desktop Runtime package and the service MSI. Overridable variables include deployment mode, SQL connection fields, provisioning user, password file, `REMOVE_SQL_LOGIN`, `REMOVEINSTALLERLOGS`, `RECONFIGURE`, and `INSTALLDIR`.

The MSI is per-machine, installs under `Program Files\Dentrooper360\SyncService`, registers service `Dentrooper360SyncService` as auto-start delayed, own-process, account `NT SERVICE\Dentrooper360SyncService`, and starts it on install. Failure actions restart the service. The Manager is installed under `Manager` with a Start Menu shortcut.

Upgrade uses `MajorUpgrade` and a stable UpgradeCode. Product version is read from the Worker project version.

Signing is optional. `Sign-File.ps1` leaves artifacts unsigned when Authenticode secrets are absent.

Protected operational and compatibility boundaries:

- Service name, display name, virtual account, install folder layout, and shortcut identity.
- Bundle and MSI UpgradeCodes.
- Bundle variable names used by silent install.
- Published payload contents, including exclusion of `appsettings.Development.json`.
- Start mode, delayed auto-start, and recovery actions.

Installer packaging was inspected only. The bundle was not built or executed.

## 13. Database provisioning and SQL assessment

Provisioning is owned by Wizard `CoreSql.Provision`. It tests the provisioning connection, loads the SQL package from the Wizard output `sql` directory, checks provisioning capability, creates a generated runtime login, creates the mapped database user, executes every `*.sql` script in name order, verifies procedures and types, grants `EXECUTE`, verifies least privilege, proves the runtime connection, and writes ProgramData configuration plus a DPAPI LocalMachine secret.

The runtime login name is generated. The lifecycle matrix documents that the runtime password is derived from that generated identity. The provisioning password is not stored in `service-config.json`.

`procedures.txt` lists the procedures that receive `EXECUTE`. `version.txt` currently contains `10` and is stored as `provisioningSchemaVersion`. `types.txt` is empty. Scripts also create `TB_SyncPushOutbox`, triggers, and `SP_EnqueueSyncPushOutbox`. Those objects are deployed by script execution. Runtime grants are limited to listed procedures.

Upgrade policy re-provisions when the package schema version is higher than the stored version; otherwise it retests the stored login. Repair restores files and requires reconfigure if the runtime secret is missing. Uninstall removes service files and host secrets; the SQL login remains unless `REMOVE_SQL_LOGIN` is set.

The installer does not create or drop databases. Uninstall does not drop the database.

Protected SQL boundaries include procedure names, parameters, result-column names, script contents, `procedures.txt` membership, schema version, outbox status values, and grant shape.

SQL scripts were inspected only. They were not executed.

## 14. Management and wizard assessment

`Management` is a Windows library used by `Manager`. It owns host configuration, tenant registry files, DPAPI secrets, ACL application, Windows service control, named-pipe client access, log cataloguing, and installation diagnostics.

`Manager` is a WinForms executable that requires administrator elevation. `MainForm` hosts Overview, Service, Tenants, Activity, Logs, and Diagnostics pages. Pages call `ManagerWorkspace`, which serializes store access and talks to the service through IPC or `ServiceController`. Closing the Manager does not stop the service.

Wizard UI is a Burn bootstrapper application. Interactive setup runs on an STA thread. Quiet setup uses `SilentSetup`. Setup state lives on `SetupRun` and `SetupRequest`. Pages collect mode, location, database, and provisioning input, then apply through Burn. Maintenance overlays cover upgrade, repair, reconfigure, and uninstall.

Equivalent responsibilities do not all follow one pattern, and the differences are mostly role-driven:

- Manager separates UI from Management operations.
- Wizard keeps setup orchestration, UI, and provisioning in one project because the bootstrapper application is the setup process.
- Wizard types are mostly `internal`; Management types used by Manager and tests are mostly `public`.

Tenant management for Cloud is implemented in Management/Manager against the Tenant-Registry contract. Wizard Cloud install creates the host layout and can register the provisioned database as the first tenant.

## 15. Configuration and tenant registry assessment

Host files under `C:\ProgramData\Dentrooper360\SyncService\`:

| File or folder | Role |
| --- | --- |
| `service-config.json` | Deployment mode, SQL host fields, optional scheduler settings, schema version |
| `runtime-sql-secret.bin` | DPAPI LocalMachine runtime SQL password |
| `clinic-api-secret.bin` | DPAPI LocalMachine Clinic API key when present |
| `clinic-core-refresh.bin` | DPAPI LocalMachine refresh token |
| `first-sync.state.json` | First-sync checkpoint |
| `tenants.json` and `tenants\{id}\` | Cloud tenant index and per-tenant files |
| `Logs\Service` | Runtime logs |
| `Installer\Logs` | Setup logs |

On-premise mode maps the root layout to one tenant. If `ClinicCustomerId` is absent, the provisional customer id `on-premise` is used until license validation supplies the real id. Cloud mode always uses `tenants.json`. On-premise uses the file registry when `tenants.json` already exists.

`FileTenantRegistry` hot-reloads the index and tenant config files. `OnPremiseTenantRegistry` reloads only when asked.

`TenantClinicSettingsResolver` uses a tenant Clinic API URL and key when present, otherwise `Clinic:BaseUrl` and `Clinic:ApiKey`. `Tenant-Registry.md` states that incomplete Cloud tenants are skipped and that there is no shared appsettings API key fallback. That documentation does not match the resolver fallback.

Clinic URLs must be HTTPS, or HTTP only for loopback hosts.

JSON configuration property names, file names, and directory layout are compatibility boundaries.

## 16. Cross-cutting concerns

| Concern | Current organization | Notes |
| --- | --- | --- |
| Authentication | Clinic verify-customer and refresh; bearer tokens on sync calls | Per-tenant sessions and DPAPI refresh storage |
| Authorization | Clinic API authorization is token/API-key based | Manager requires elevation; IPC ACL allows the service identity, Administrators, and SYSTEM |
| Tenant isolation | Per-tenant files, caches, locks, and runtime scope | Ambient AsyncLocal runtime is the handler access path |
| Secrets | DPAPI LocalMachine plus ACLs | Provisioning password is cleared after use; silent install reads a password file |
| SQL transport | Encryption mandatory; `TrustServerCertificate = true` | Comments describe this as temporary |
| Logging | Host logging plus rolling files; installer file log | File write failures are swallowed so logging cannot stop the service |
| Auditing | No separate audit store | Operational history is logs plus in-memory run status |
| Exception handling | Boundary catches convert failures to results | Service remains running after tenant failures |
| Validation | Setup policies, connection tests, license evaluation, pull row preparation | No FluentValidation package |
| Error codes | Mix of persisted codes and inline strings | `PersistedSyncError` sanitizes transport details in state files |
| Constants | `SyncTableNames`, path constants, IPC kinds | Path constants are repeated across Worker, Wizard, and Management |
| Shared utilities | Layout constants in Sync; SID/ACL copies elsewhere | No shared infrastructure project besides Sync |
| Resource disposal | `await using` on SQL connections and readers | Registry watchers implement `IDisposable` |
| Date/time | UTC for sync state; local time for log lines | License evaluation uses SQL server date |

Significant risks are listed in section 18 and in the known-issues register. Credentials, connection strings, and patient data are omitted here.

## 17. Test organization

There are four test projects:

- `Dentrooper360SyncService.Tests` covers Worker engine, auth, registry, photos, logging, and characterization.
- `Dentrooper360SyncService.Sync.Tests` covers scheduling, orchestration, concurrency, and status.
- `Dentrooper360SyncService.Wizard.Tests` covers setup policy, SQL package contracts, ODBC parsing, and secret ACLs.
- `Dentrooper360SyncService.Management.Tests` covers paths, stores, ACLs, diagnostics, and IPC.

Test classes use `*Tests`. Methods use scenario phrases. Mocking is hand-written fakes. Worker tests use `InternalsVisibleTo`. Wizard tests share global usings with the Wizard.

Coverage is strongest for scheduling, pull/push orchestration, setup policy, and SQL package contracts. Manager UI has no dedicated test project. The Manager is compiled in CI.

`PersonPhotoSqlServerWorkflowTests` connects to local SQL Server, drops and recreates `Dentrooper360_Core_PhotoTest`, and has no opt-in guard. `LifecycleIntegrationTests` is marked `Category=Integration`, writes ProgramData when no runtime secret exists, and attempts provisioning against local or unreachable SQL. CI comments mention opt-in variables that the tests do not read.

The CI test commands are the baseline commands in section 6, except that the assessment excluded the two unsafe test classes.

## 18. Consolidated findings

| ID | Category | Project | Location | Description | Evidence | Impact | Principles | Confidence | Disposition |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| SS-001 | Architectural boundary | Worker, Sync | `ClinicPullSyncEngine`, `ISyncEngine` | Concrete sync engine lives in Worker while scheduling lives in Sync | Project folders and `Program.cs` registration | Later standards must describe current ownership before any move | EP-009, EP-020 | Confirmed | Requires architectural decision |
| SS-002 | Architectural boundary | Worker | `TenantRuntimeAccessor`, `TenantScopedCoreDatabase` | Singleton handlers resolve the active tenant through AsyncLocal state | Runtime begin/dispose around a run | Ambient context differs from the architecture document's explicit-context rule | EP-013, EP-006 | Confirmed | Requires architectural decision |
| SS-003 | Structural inconsistency | Wizard | Namespaces vs folders | Wizard namespaces omit intermediate folders | `DatabasePage.cs` uses `Wizard.Wizard` | Navigation differs from other projects | EP-003 | Confirmed | Include in structural cleanup only after namespace decision; global usings depend on current names |
| SS-004 | Duplication | Worker, Wizard, Management | `ServiceAccountSid`, `ServiceLogDirectory` | Virtual service SID calculation is copied | Three equivalent implementations | Security-helper drift risk | EP-004 | Confirmed | Requires architectural decision before consolidation |
| SS-005 | Duplication | Wizard, Management, Worker | `RuntimeConfigStore.Protect`, `ProgramDataAcl`, `ServiceLogDirectory.Protect` | ACL application is implemented separately | Protect methods | Equivalent security policy is harder to keep aligned | EP-004, EP-013 | Confirmed | Requires architectural decision before consolidation |
| SS-006 | Duplication | Worker, Management, Wizard | Tenant DTOs | Tenant index/config DTOs are declared in more than one project | `TenantConfigDto`, Management `TenantModels`, Wizard nested DTOs | Duplicate on-disk mapping knowledge | EP-004 | Confirmed | Requires architectural decision; JSON shape is a contract |
| SS-007 | Naming | Worker | `Dentrooper360SyncService.Worker.csproj` | Root namespace and assembly name omit `.Worker` | Project properties | Intentional product identity used by installer and tests | EP-012 | Confirmed | Intentional difference; retain |
| SS-008 | Naming | Multiple | File names vs first type | Several files declare a differently named first type | Section 8.2 | Searchability | EP-002 | Confirmed | Include in structural cleanup |
| SS-009 | Naming | Worker | First-sync types | Repeated `Sync` in type names | `CoreFirstSyncSyncOrchestrator` | Noise only; rename needs DI/test review | EP-002 | Confirmed | Include in structural cleanup after reference check |
| SS-010 | Naming | Worker | `ClinicPullSyncEngine` | Type name describes pull only | Engine runs first sync, photos, pull, ack, and push | Misleading internal name | EP-002 | Confirmed | Include in structural cleanup after reference check |
| SS-011 | Coding convention | Tests | Test classes | Worker, Sync, and Wizard tests mix sealed and unsealed classes | `public class PersonPhotoSyncTests` vs `public sealed class ManagementIpcClientTests` | Accidental style split | EP-003 | Confirmed | Include in structural cleanup |
| SS-012 | Coding convention | Worker | Person photo files | Interfaces share implementation files | `IPersonPhotoSyncOrchestrator`, `IPersonPhotoReader`, `IPhotoSyncStateStore` | Inconsistent file ownership | EP-003 | Confirmed | Include in structural cleanup |
| SS-013 | Coding convention | Multiple | Constructors | Primary constructors coexist with traditional constructors | `ClinicPullSyncEngine` vs `CoreAuthSessionService` | Mostly justified by overloads | EP-003 | Confirmed | Intentional difference; retain unless standards require one style |
| SS-014 | Potential dead code | Worker | `UserLicenseActivation` | Type is declared and not referenced by the host | Repository search | Unused licensing helper | EP-005 | Confirmed | Requires further investigation before removal |
| SS-015 | Potential dead code | Sync | `SyncScheduler` | Single-tenant scheduler is used by tests, not by the host | `Worker` uses `MultiTenantSyncScheduler` | Unused production path | EP-005 | Confirmed | Requires further investigation before removal |
| SS-016 | Potential dead code | Sync, Worker | `NoOpSyncEngine`, `AllowAllTenantSyncEligibility`, `NoOpPersonPhotoSyncOrchestrator` | Used by tests as stand-ins | Test construction sites | Test infrastructure, not unused production behavior | EP-005 | Confirmed | Intentional difference; retain |
| SS-017 | Potential dead code | Worker | `CoreDatabase(IConfiguration)` | Public configuration constructor is used by tests; host uses the tenant factory | `RuntimeCharacterizationTests` | Unused by production composition | EP-005 | Confirmed | Requires further investigation before removal |
| SS-018 | Potential dead code | Worker | `CreateDefault` factories | Host registers handlers directly; factories remain | `CorePushTableHandlers.CreateDefault` | Possibly unused production helpers | EP-005 | Suspected | Requires further investigation |
| SS-019 | Documentation discrepancy | docs | `Synchronization-Service-Architecture.md` | Describes target behavior that differs from current implementation | Ambient tenant context, in-memory status, license deny on unavailable | Operators may treat intended design as current behavior | EP-019 | Confirmed | Include in structural cleanup as documentation alignment |
| SS-020 | Documentation discrepancy | docs, Worker | `Tenant-Registry.md`, `TenantClinicSettingsResolver` | Document says Cloud tenants have no shared appsettings API key fallback; resolver falls back to host configuration | Resolver null-coalescing | Incomplete Cloud tenant may use a host key | EP-012, EP-013, EP-019 | Confirmed | Defer to future remediation; do not change fallback during cleanup |
| SS-021 | Documentation discrepancy | CI, tests | Workflow comments vs tests | CI comments mention opt-in variables that tests do not read | `sync-service.yml` vs test sources | Guard documentation does not match the suite | EP-019 | Confirmed | Include in structural cleanup for comments only; test guards are remediation |
| SS-022 | Documentation discrepancy | CI | `sync-service/.github/workflows/installer.yml` | Nested workflow is not loaded by GitHub Actions and differs from the root installer workflow | Root workflow comment and nested file | Stale packaging instructions | EP-019 | Confirmed | Include in structural cleanup only if documentation moves are approved; do not change CI behavior |
| SS-023 | Technical debt | Worker | `SyncTableNames.CorePush`, `CorePushTableHandlers` | `customer_default_currencies` is listed and tested as a push table, but no claim handler is registered | Registration table vs name list | That table is skipped during push | EP-014 | Confirmed | Defer to future remediation |
| SS-024 | Technical debt | Sync | `InMemorySyncStatusStore` | Run history is process memory | Status store implementation | Restart loses Manager activity history | EP-015, EP-016 | Confirmed | Defer to future remediation |
| SS-025 | Technical debt | Worker | `RollingFileLoggerProvider.Write` | Log write failures are swallowed | Empty catch for IO/unauthorized | Lost diagnostics without a service failure | EP-016 | Confirmed | Defer to future remediation |
| SS-026 | Security concern | Worker, Wizard | `CoreDatabase.ApplyTransportSecurity`, `SqlTransportSecurity` | SQL connections trust the server certificate | `TrustServerCertificate = true` | Certificate validation is not enforced | EP-013 | Confirmed | Defer to future remediation |
| SS-027 | Security concern | Wizard | `CoreSql.CreateSyncIdentity` | Runtime SQL credential is derived from the generated login identity | Identity factory and lifecycle matrix | Credential strength depends on that derivation | EP-013 | Confirmed | Defer to future remediation; do not change provisioning during cleanup |
| SS-028 | Security concern | Worker | `TripleDesCipher` | License decryption uses TripleDES with compiled key material | Cipher implementation | Compatibility constraint with weaker cryptography | EP-013, EP-012 | Confirmed | Intentional difference; retain pending security review |
| SS-029 | Security concern | Worker, Tests | NuGet audit | High and Moderate advisories on transitive `System.Security.Cryptography.Pkcs` 9.0.11 | Audit output | Dependency risk; upgrades are out of cleanup scope | EP-013 | Confirmed | Defer to future remediation |
| SS-030 | Security concern | Tests | `PersonPhotoSqlServerWorkflowTests` | Drops and recreates a local database without an opt-in variable | Test factory | Local destructive test can run by default | EP-013, EP-017 | Confirmed | Defer to future remediation |
| SS-031 | Test gap | Wizard.Tests | `LifecycleIntegrationTests` | Writes ProgramData and attempts SQL provisioning as part of the default suite | Integration test body | Default `dotnet test` can alter local machine state | EP-017 | Confirmed | Defer to future remediation |
| SS-032 | Test gap | Solution | Default `dotnet build` of the slnx | Managed projects build; WiX projects were not compiled | Build output listed nine managed projects | Installer compile health is not part of the default solution baseline | EP-017 | Confirmed | Requires further investigation |
| SS-033 | Structural inconsistency | Tests | Project naming | Worker tests are named after the assembly, not the Worker project | `Dentrooper360SyncService.Tests` | Naming inconsistency only | EP-003 | Confirmed | Intentional difference; retain because CI and InternalsVisibleTo use the current name |
| SS-034 | Structural inconsistency | Worker | `LicenseDataReader`, `ServerDate` | License helpers take concrete `CoreDatabase` | Constructor parameters | Handlers otherwise use `ICoreDatabase` | EP-008 | Confirmed | Intentional difference; retain unless a later standards decision requires the interface |
| SS-035 | Structural inconsistency | Multiple | Path constants | ProgramData paths are repeated in Worker, Wizard, and Management | `InstalledServiceSettings.DefaultDirectory`, `CoreSql.ConfigDirectory`, `SyncServicePaths.DefaultRootDirectory` | Contract values must stay identical | EP-004, EP-012 | Confirmed | Intentional difference; retain during cleanup |
| SS-036 | Naming | Worker | `PersonPhotoSyncOrchestrator.Start` | Async method lacks `Async` suffix | Method declaration | Local naming inconsistency | EP-003 | Confirmed | Include in structural cleanup only if rename preserves callers and tests |
| SS-037 | Technical debt | Management | `SupportedOSPlatformVersion` 7.0 | Management project declares Windows 7 support while targeting `net10.0-windows` | Project file | Platform declaration may be leftover | EP-019 | Suspected | Requires further investigation |
| SS-038 | Technical debt | Management, Wizard | `System.IO.FileSystem.AccessControl` 5.0.0 | ACL package version is older than the surrounding 10.0 packages | Project files | Dependency age only; upgrades are out of scope | EP-007 | Confirmed | Defer to future remediation |
| SS-039 | Structural inconsistency | Worker | Namespaces `Dentrooper360SyncService.Sync.Core.*` | Engine types live in Worker but use Sync namespaces | Folder vs namespace | Ownership is harder to see from namespace alone | EP-002, EP-009 | Confirmed | Requires architectural decision |
| SS-040 | Reliability concern | Worker | `PersonPhotoSyncOrchestrator.Start` | Photo work is started in the background from the tenant run and uses `ICoreDatabase` | `Task.Run` plus tenant-scoped database | Photo reads depend on ambient runtime remaining usable after start | EP-015 | Suspected | Requires further investigation |
| SS-041 | Documentation discrepancy | docs | Architecture `TenantSyncContext` | Document includes `CoreDatabaseContext`; implementation record has customer, tenant code, and run id | `TenantSyncContext.cs` | Documentation describes a richer context than the type | EP-019 | Confirmed | Include in structural cleanup as documentation alignment |
| SS-042 | Test gap | Manager | No Manager test project | UI behavior is not covered by automated tests | Solution test list | Structural cleanup of Manager has less automated protection | EP-017 | Confirmed | Defer; adding tests is not cleanup |
| SS-043 | Structural inconsistency | Wizard | `GlobalUsings.cs` | Wizard and Wizard tests import flattened namespaces globally | Global using files | Established local pattern | EP-003 | Confirmed | Intentional difference; retain |
| SS-044 | Technical debt | SQL package | `sql` numbering gaps and empty `types.txt` | Script numbers skip unused slots; types list is empty | Directory listing | Historical package shape | EP-012 | Confirmed | Intentional difference; retain |
| SS-045 | Version inconsistency | Multiple | Project versions | Worker and Wizard are `1.0.2`; Sync, Management, and Manager are `1.0.0` | Project files | Product version is taken from Worker | EP-012 | Confirmed | Intentional difference; retain |

## 19. Structural cleanup recommendations

Recommendations are proposals only. They are not authorized implementation work.

| ID | Current problem | Proposed structural direction | Affected | Benefit | Effort | Risk | Verification | Depends on | Approval |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| REC-001 | Architecture and tenant-registry documentation drift | Align docs with current implementation while marking remaining target-state statements | docs | Accurate guidance | Small | Low | Documentation review | None | No, if text-only |
| REC-002 | File names that do not match the primary type | Rename files to the primary type or split multi-type files | Management, Manager, Sync, Worker, Wizard, Tests | Easier navigation | Medium | Low | Build, safe tests | File-organization decision | No, if types keep names |
| REC-003 | Interfaces sharing implementation files | Move person-photo interfaces to their own files | Worker | Predictable file ownership | Small | Low | Build, safe tests | File-organization decision | No, if names stay the same |
| REC-004 | Unsealed equivalent test classes | Seal test classes that are not designed for inheritance | Tests | Consistent type shape | Small | Low | Safe tests | Sealing decision | No |
| REC-005 | Repeated `Sync` in first-sync type names | Rename internal types only after DI/reflection review | Worker, Tests | Clearer names | Medium | Medium | Build, safe tests, DI registration | Naming decision | Yes |
| REC-006 | `ClinicPullSyncEngine` name | Rename internally only after reference review | Worker, Tests | Clearer engine name | Medium | Medium | Build, safe tests | Naming decision | Yes |
| REC-007 | Wizard namespace flattening | Leave namespaces unchanged until a namespace decision is approved | Wizard | Avoids global-using and InternalsVisibleTo breakage | Large | Medium | Build, Wizard tests | SS-003 decision | Yes |
| REC-008 | Duplicated SID/ACL helpers | Keep current copies until a shared-ownership decision is approved | Worker, Wizard, Management | Avoids accidental security-policy change | Medium | High | ACL tests, installer validation | SS-004, SS-005 | Yes |
| REC-009 | Duplicate tenant DTOs | Keep current types; do not unify JSON mapping during cleanup | Worker, Management, Wizard | Avoids contract drift | Medium | High | Registry and setup tests | SS-006 | Yes |
| REC-010 | Unused types | Remove only after unused-code proof, including tests and reflection | Worker, Sync | Less noise | Small | Medium | Search, build, safe tests | SS-014, SS-015, SS-017 | Yes |
| REC-011 | Nested unused installer workflow | Document or relocate only with CI approval | CI | Clearer packaging entry | Small | Medium | Workflow review | SS-022 | Yes, because CI files are protected |
| REC-012 | CI comment drift | Align comments with actual test guards without changing test execution | CI comments | Accurate baseline notes | Small | Low | Documentation review | SS-021 | No, if comments only |

Priority order: REC-001, REC-012, REC-003, REC-004, REC-002, REC-006, REC-005, REC-010, REC-007, REC-008, REC-009, REC-011.

## 20. Engineering standards candidates

These are candidates for a future sync-service standards document. They are not approved standards.

| Topic | Competing conventions | Examples | Recommended candidate | Justification | Principles | Compatibility | Behavior-preserving |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Namespace style | File-scoped vs flattened Wizard namespaces | Worker folders vs Wizard global usings | File-scoped namespaces; keep current Wizard names until a namespace decision | File-scoped is already universal | EP-003 | Wizard global usings | Yes if names stay |
| Type sealing | Sealed production types vs mixed test sealing | Handlers vs some test classes | Seal types that are not designed for inheritance | Dominant in production code | EP-003 | None | Yes |
| Constructors | Primary vs traditional | Orchestrators vs auth session overloads | Prefer the existing primary-constructor pattern for new alignment work; keep overload constructors | Dominant in newer code | EP-003 | None | Yes |
| Interface files | Own file vs shared file | Orchestrator interfaces vs photo interfaces | One public type per file, except tightly coupled nested types | Improves navigation | EP-002 | None | Yes |
| Project ownership | Engine in Worker vs scheduling in Sync | `ClinicPullSyncEngine` vs `MultiTenantSyncScheduler` | Keep current runtime ownership until a boundary decision is approved | Avoids accidental architecture change | EP-009, EP-020 | None if files stay put | Yes |
| JSON contracts | Explicit snake_case requests vs case-insensitive responses | `customer_id` vs response property names | Preserve current serialized names exactly | Existing Clinic API depends on them | EP-012 | High if changed | Yes if unchanged |
| Configuration contracts | Repeated path constants | ProgramData file names | Preserve current file names, JSON names, and directory layout | Installed services depend on them | EP-012 | High if changed | Yes if unchanged |
| SQL contracts | Procedure names and result columns | `SP_ClaimPushPersons` | Preserve procedure names, parameters, grants, and script order | Installed databases depend on them | EP-012 | High if changed | Yes if unchanged |
| Installer contracts | Service name, UpgradeCodes, bundle variables | `Package.wxs`, `Bundle.wxs` | Preserve installer identity and variables | Installed machines depend on them | EP-012 | High if changed | Yes if unchanged |
| IPC contracts | Pipe name and request kinds | `ManagementIpcProtocol` | Preserve pipe name and kind strings | Manager and service must remain compatible | EP-012 | High if changed | Yes if unchanged |
| Async naming | `Async` suffix | Most I/O methods vs `Start` | Keep `Async` suffix for new alignment work | Already dominant | EP-003 | None | Yes |
| Time | UTC state vs local log timestamps | State stores vs rolling logs | Keep UTC for sync state; keep local time for operator logs | Already established | EP-014, EP-016 | Log format | Yes |
| Test naming | `*Tests` classes and scenario methods | Entire suite | Keep current test naming | Already consistent | EP-003 | None | Yes |
| DI lifetimes | Singleton registrations | Worker `Program.cs` | Keep singleton lifetimes for the service host | Matches current caches and locks | EP-015 | Runtime behavior | Yes if unchanged |

## 21. Decisions requiring maintainer approval

1. Whether the concrete sync engine should remain in Worker or later move toward the Sync project.
2. Whether ambient `TenantRuntimeAccessor` state remains the approved tenant-context mechanism.
3. Whether Worker `Sync.Core.*` namespaces should later be aligned with the Worker project.
4. Whether Wizard namespaces should later match folder paths.
5. Whether SID/ACL helpers may later be consolidated across project boundaries.
6. Whether unused types (`UserLicenseActivation`, `SyncScheduler`, configuration `CoreDatabase` constructor, `CreateDefault` factories) may be removed after a usage proof.
7. Whether internal renames of `ClinicPullSyncEngine` and first-sync `Sync` repetition are allowed.
8. Whether sealing test classes is required by later standards.
9. Whether nested installer workflow documentation may be changed.
10. Whether the High NuGet advisory should be remediated in a separate dependency task.
11. Whether Cloud tenant API-key fallback is intended behavior or a documentation error.

## 22. Recommended cleanup execution sequence

1. Approve sync-service standards candidates that affect file moves, sealing, and naming.
2. Record the current baseline, including advisory warnings, excluded unsafe tests, and the failed NuGet audit.
3. Apply documentation-only corrections.
4. Align interface file placement and file names.
5. Seal test classes where behavior is unchanged.
6. Revisit leftover types only after unused-code proof.
7. Stop and request approval before any boundary, namespace, helper-consolidation, or contract-type change.
8. Re-run Debug build, Release build, Manager Release build, and the safe test commands after each batch. Compare with this baseline.
9. Leave defects, dependency upgrades, SQL scripts, installer identity, IPC contracts, and sync behavior unchanged.

## 23. Assessment limitations and unverified areas

- Runtime behavior was not exercised against an installed Windows Service or a live Clinic API.
- Installers, provisioning scripts, MSI/bundle builds, and service registration were not executed.
- The photo SQL workflow test was not executed because it mutates a local database.
- Lifecycle integration tests were not executed because they write ProgramData and attempt SQL provisioning.
- Unfiltered CI test commands were not executed, because they include those unsafe tests.
- Default solution build did not compile WiX projects; installer compile health is unverified.
- Reflection, serializer, and installed-service usage of unused types was inferred from repository search, not from deployed machines.
- Query-by-query tenant isolation was sampled, not exhaustively proven for every handler path.
- Photo background work and AsyncLocal runtime lifetime were inspected, not executed.
- Coverage percentages were not measured.
- `backend-api` and `mobile-app` were inspected only as contract counterparts.
- Manual installer scenarios in `LifecycleTestMatrix.md` were not performed.

## 24. Conclusion

The synchronization service is organized well enough to support controlled structural cleanup. The implemented architecture should be treated as the baseline: role-oriented projects, scheduling in Sync, concrete engine and SQL/HTTP behavior in Worker, Management plus Manager for administration, and Wizard/Installer/Bundle for setup. Standardization should capture the dominant existing patterns and leave compatibility boundaries, SQL packages, installer identity, dependencies, and known defects unchanged until maintainers approve standards and any separate remediation work.
