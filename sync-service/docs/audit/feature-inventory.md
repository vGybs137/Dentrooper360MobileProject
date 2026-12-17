# Synchronization service feature inventory

Baseline: `1c77f210efce67a46ec084567cdc450c8c580f3a`. Discovery date: 2026-12-17.

The concrete engine on this commit is `ClinicPullSyncEngine`. The working tree deletes that file and adds an untracked `ClinicSyncEngine`. This inventory uses the committed names. Cross-project behavior is canonical in [ecosystem inventory](../../../docs/audit/ecosystem-inventory.md).

Tests, installers, and SQL were not executed.

## 1. Host and operations

| ID | Feature | Status | Entry | Data | Cross-project |
| --- | --- | --- | --- | --- | --- |
| FEAT-SS-001 | Windows Service host | implemented | `Worker` `BackgroundService`, `Program.cs`. Service name `Dentrooper360SyncService`. | ProgramData, file logs | XFEAT-012. MSI account `NT SERVICE\Dentrooper360SyncService`. |
| FEAT-SS-002 | Management IPC | implemented | `ManagementIpcHostedService`, protocol `ManagementIpcProtocol` | In-process status | Pipe `Dentrooper360SyncService.Management`. Operations: `GetStatus`, `TriggerSync`, `ReloadHostSettings`, `InvalidateCaches`. |
| FEAT-SS-003 | Multi-tenant schedule | implemented | `MultiTenantSyncScheduler`, `TenantSyncCoordinator`, `TenantExecutionLock` | Tenant registry | Defaults: 2 minute interval, 4 concurrent tenants, 5 minute idle backoff. `SyncScheduler` exists and is not the registered host scheduler. REQ-Q-004. |
| FEAT-SS-004 | Manual sync | implemented | IPC `TriggerSync`, `ManualSyncQueue` | none durable | XFEAT-012 |
| FEAT-SS-005 | On-prem tenant registry | implemented | `OnPremiseTenantRegistry` when `tenants.json` is absent | `service-config.json`, `runtime-sql-secret.bin` | Provisional customer id `on-premise` |
| FEAT-SS-006 | Cloud tenant registry | implemented | `FileTenantRegistry` | `tenants.json`, `tenants\{id}\`, `tenant-config.json` | Committed tenant doc requires `clinic-api-secret.bin` and says incomplete tenants are skipped. Code fallback differs. FEAT-SS-020. |
| FEAT-SS-007 | License gate | implemented | `TenantLicenseSyncEligibility` before the engine | Core `SP_GetLicenseData`, TripleDES cipher | XFEAT-010. Unavailable and invalid deny. No grace run found. REQ-Q-013. |
| FEAT-SS-008 | File logging | implemented | `RollingFileLoggerProvider` | Log files | Write failures are swallowed (ISSUE-026). |
| FEAT-SS-009 | Run history for Manager | partial | `InMemorySyncStatusStore` | Process memory | Lost on restart. REQ-Q-012. |
| FEAT-SS-010 | Manager UI | implemented | `MainForm`, pages Overview, Service, Tenants, Activity, Logs, Diagnostics | Reads Management | No Sync project reference. No Manager test project. |

## 2. Synchronization

Order inside baseline `ClinicPullSyncEngine.RunAsync`: session, ambient tenant scope, first sync if the checkpoint is incomplete, un-awaited photo start after first sync has completed, pull, conditional ack, conditional push. License is outside this method.

| ID | Feature | Status | Entry | External dependency | Cross-project |
| --- | --- | --- | --- | --- | --- |
| FEAT-SS-011 | Clinic session | implemented | `CoreAuthSessionService.EstablishAsync` | `GET api/auth/verify-customer`, `POST api/auth/refresh` | XFEAT-009, XFEAT-002. Product id used as the tenant code. |
| FEAT-SS-012 | Settings resolution | implemented, policy conflict | `TenantClinicSettingsResolver.Resolve` | Host `Clinic:BaseUrl` and `Clinic:ApiKey` | REQ-015, REQ-Q-006 |
| FEAT-SS-013 | First sync | implemented | `CoreFirstSyncSyncOrchestrator`, `FileCoreFirstSyncStateStore` | `POST api/sync/core/first-sync`. SQL `SP_FirstSync*` scripts 44–45 and 47–58. | XFEAT-006. Failure does not skip incremental sync. Working tree renames this type. |
| FEAT-SS-014 | Incremental push | implemented | `CorePushSyncOrchestrator`, claim handlers, `SqlCorePushOutboxAcknowledger` | `POST api/sync/core/push`, `SP_AckPushOutbox` | XFEAT-006 |
| FEAT-SS-015 | Incremental pull | partial | `CorePullSyncOrchestrator` | `POST api/sync/core/pull`. Apply procedures for patient, person, appointment. | XFEAT-007 |
| FEAT-SS-016 | Ack | partial | `CoreAckSyncOrchestrator` | `POST api/sync/core/ack` | Runs when pull succeeds and has changes. Ack failure stops the run. |
| FEAT-SS-017 | Person photos | implemented | `PersonPhotoSyncOrchestrator.Start` via `Task.Run` | `POST api/sync/core/person-photos`. SQL `59_SP_FirstSyncPersonPhotos.sql`, `60_SP_ReadPersonPhotosByIds.sql`. | XFEAT-008. Not awaited. Does not hold the tenant sync lock. Budget 20 seconds was reported from the orchestrator. Ambient tenant use is ISSUE-029. |
| FEAT-SS-018 | Core SQL access | implemented | `TenantScopedCoreDatabase` | Tenant SQL login | `ServerDate` is inline SQL, not a packaged procedure. |
| FEAT-SS-019 | Customer default currencies | partial | Named in worker `SyncTableNames.CorePush` | No claim handler and no SQL script | ISSUE-028. API push registry does include the table. |

`NoOpSyncEngine` is not registered in the host. `IClinicApiClient.SyncPersonPhotosAsync` has a default that reports not implemented; the registered `ClinicApiClient` overrides it and posts the photo route.

## 3. Install and SQL package

| ID | Feature | Status | Entry | Notes |
| --- | --- | --- | --- | --- |
| FEAT-SS-020 | Credential fallback | implemented | `TenantClinicSettingsResolver` | Conflicts with committed `Tenant-Registry.md`. |
| FEAT-SS-021 | SQL package | implemented | `sync-service/src/Dentrooper360SyncService.Wizard/sql/`, `SqlProcedurePackage` | Version 10. `procedures.txt` lists EXECUTE grants (35 names). `types.txt` is empty. Filename gaps: 12–14, 30–32, 42–43, 46. Protected register rows. |
| FEAT-SS-022 | Push outbox schema | implemented | `24_TB_SyncPushOutbox.sql` and triggers `25`–`29`, `33`–`41` | `05_SP_EnqueueSyncPushOutbox.sql` is not in `procedures.txt`. Worker C# does not call it. |
| FEAT-SS-023 | Wizard setup | implemented | `SetupApplication`, `WizardSetup`, `SilentSetup`, `ApplySetup`, `CoreSql` | Modes include fresh install, maintenance, upgrade, repair, reconfigure, uninstall, blocked downgrade. |
| FEAT-SS-024 | MSI | implemented | `Package.wxs` | Per-machine. Publishes Worker and Manager. Drops `appsettings.Development.json`. Delayed auto-start. Recovery restart 60s. |
| FEAT-SS-025 | Burn bundle | implemented | `Bundle.wxs` | Desktop runtime then MSI. Wizard is the bootstrapper. Signing script `src/Dentrooper360SyncService.Installer/ci/Sign-File.ps1`. |
| FEAT-SS-026 | DPAPI secrets and ACLs | implemented | `DpapiSecretStore`, `ProgramDataAcl` | Separate SID helpers remain (SS-DEC-005). |

Runtime SQL password derivation and certificate trust are known deferred issues (ISSUE-020, ISSUE-021). They are not features. They are constraints on any later security recommendation.

## 4. Planned or deferred by decision, not a separate runtime

| ID | Item | Status | Source |
| --- | --- | --- | --- |
| FEAT-SS-027 | Explicit tenant context instead of ambient runtime | deferred | SS-DEC-002 |
| FEAT-SS-028 | `Clinic/Contracts` folder for HTTP DTOs | not present | SS-DEC-013. DTOs are `Clinic/ClinicApiModels.cs` and `Clinic/Auth/ClinicAuthModels.cs` on this baseline. |
| FEAT-SS-029 | Engine and first-sync renames | in progress only in the dirty tree | SS-DEC-007. Not baseline behavior. |
| FEAT-SS-030 | Durable run recovery | documented as architecture language, not implemented as a store | Committed architecture responsibility "Recovery". Code uses files for checkpoints and memory for run history. |
| FEAT-SS-031 | Remove nested installer workflow | deferred | SS-DEC-009. File `sync-service/.github/workflows/installer.yml` remains. |
| FEAT-SS-032 | NuGet remediation | deferred | SS-DEC-010. ISSUE-019. |
| FEAT-SS-033 | Future cloud management GUI | named in the tenant document | Local Manager already exists. A cloud GUI was not found in this repo. |

`UserLicenseActivation` is unused by the host (ISSUE-027).

## 5. Tests

| Project | What the folders cover | Safety |
| --- | --- | --- |
| `Dentrooper360SyncService.Tests` | Auth, pull, push, first sync, photos, tenants, logging, table names. Baseline engine tests are `ClinicPullSyncEngineTests`. | `PersonPhotoSqlServerWorkflowTests` recreates `Dentrooper360_Core_PhotoTest` (ISSUE-017). |
| `Dentrooper360SyncService.Sync.Tests` | Scheduler, manual queue, orchestration, status, concurrency, first-sync files | No SQL install |
| `Dentrooper360SyncService.Management.Tests` | IPC, paths, ACL, host config, tenant store, logs | |
| `Dentrooper360SyncService.Wizard.Tests` | SQL package contracts, provisioning security, lifecycle, silent install, ODBC, maintenance | `LifecycleIntegrationTests` can write ProgramData (ISSUE-018). |

CI comments mention `D360_RUN_SQLSERVER_TESTS` and `D360_RUN_LIFECYCLE_INTEGRATION_TESTS`. Those tests do not read the variables (ISSUE-017, ISSUE-018). A01 did not run them.

## 6. Configuration keys

`Worker/appsettings.json`: `Logging:LogLevel:Default`, `Logging:LogLevel:Microsoft.Hosting.Lifetime`, `Clinic:BaseUrl`, `Clinic:ApiKey`, `Clinic:CustomerId`. Development settings add a licensing log level and are excluded from the MSI. Secret values are not recorded.

Whether `Clinic:CustomerId` has a production reader beyond `ClinicSettings` was not fully traced. The run's customer id comes from tenant registration and the license result.
