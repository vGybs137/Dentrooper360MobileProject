# Backend structural standardization implementation report

| Field | Value |
| --- | --- |
| Document | Backend structural standardization implementation report |
| Date | 2026-12-13 |
| Scope | `backend-api` batches B00–B08 |
| Branch | `refactor/codebase-standrization` |
| HEAD at B08 | `1e7dac206809790dca1f57c7cdd6302bdd200fd8` (`docs(frontend): establish engineering standards and structural cleanup plan`) |
| Working tree | Uncommitted B01–B07 source, documentation, and tracker changes. Existing user and other-agent work was preserved, including untracked `sync-service/docs/maintenance/implementation-plan.md`. |
| Cleanup protocol | Remains Active at B08. Root and backend `AGENTS.md` cleanup references were left in place. Backend-only completion does not retire the protocol. The maintainer retired the protocol on 2026-12-17; see `docs/maintenance/final-closure-report.md`. |

This report records final verification of the approved backend structural standardization. Changes preserve observable behavior, wire contracts, schema, dependencies, and deployment layout. Pre-existing defects remain deferred.

## 1. Completed batches

| Batch | Status | Outcome |
| --- | --- | --- |
| write-plan | completed | Execution plan and tracker written. |
| B00 | completed | Live filtered baseline recorded. SQL isolation was not established. |
| B01 | completed | Module documentation aligned with current types and routes. |
| B02 | completed | Interface files, multi-type splits, formatting, and test placement applied. |
| B03 | completed | `SyncController` dependency fields made private; safe implementations sealed. |
| B04 | completed | First-sync internal types renamed to `CoreFirstSyncContext`, `CoreFirstSyncOrchestrator`, and `ICoreFirstSyncOrchestrator`. |
| B05 | completed | Application Auth implementations consolidated under `Clinic.Application.Security`. |
| B06 | completed | Public sync transport contracts relocated to `Clinic.Contracts`. No family was deferred. |
| B07 | completed | Proven-unused `Clinic.Api.http`, `dotnet-tools.json`, and leftover Api `Auth/README.md` removed. |
| B08 | completed | Full-diff inspection, architecture confirmation, final verification, and this report. |

No batch was marked `blocked`. No B06 contract family was deferred.

## 2. Contract relocation results

B06 moved 52 transport files from `Clinic.Sync` into `Clinic.Contracts/Sync/`. Original Sync copies are absent. Validators, `CorePushSyncOperationRecord`, `*SyncEntity` types, contexts, registries, repository ports, `SyncChangeCounter`, Unix-millisecond converters, `MobileSyncJsonSerializerOptions`, `TimeHelper`, `CorePullOutboxItem`, `MobilePushSyncOutboxEntry`, `MobilePullTableChange<TRecord>`, handlers, and orchestrators remain in `Clinic.Sync`.

Destination layout:

- `Clinic.Contracts/Sync/Common/SyncTableChanges.cs`
- `Clinic.Contracts/Sync/Core/Push/` request, response, `ICorePushSyncTablePayload`, and 18 table payloads
- `Clinic.Contracts/Sync/Core/Pull/` request and response
- `Clinic.Contracts/Sync/Core/Ack/` request, response, `CoreAckCreatedIdentity`, `CoreAckIssue`
- `Clinic.Contracts/Sync/Core/FirstSync/` request and response
- `Clinic.Contracts/Sync/Core/PersonPhotos/PersonPhotoBatchPayload.cs` (cohesive group retained)
- `Clinic.Contracts/Sync/Mobile/Pull/` request, migration payloads, response, and pull records
- `Clinic.Contracts/Sync/Mobile/Push/` request and push records
- `Clinic.Contracts/Sync/Mobile/Photos/MobilePatientPhotoPayloads.cs` (cohesive group retained)

Direct `Clinic.Contracts` project references were added to `Clinic.Sync`, `Clinic.Infrastructure`, and `Clinic.Tests`. `Clinic.Api` already referenced Contracts. `Clinic.Contracts.csproj` still has no package or project references.

B08 compared the 52 relocated contract files with their HEAD originals after ignoring usings, namespaces, and blank lines. UTF-8 body comparison found 0 content differences. CLR type names, JSON attributes, `[JsonIgnore]` members, and defaults match the pre-move sources. `MobilePullPatientRecord.IncludeProfilePhoto` remains `[JsonIgnore]` with default `true`. `CorePushCustomerDefaultCurrencyPayload.CoreId` remains `[JsonIgnore]`. Person, patient, and appointment payloads are reused; no pull copies were created.

`Clinic.Contracts` source contains no `Clinic.Api`, `Clinic.Application`, `Clinic.Infrastructure`, `Clinic.Sync`, or `Clinic.Domain` references. The built Debug and Release Contracts assemblies reference only `System.Runtime`, `System.Text.Json`, and `System.Collections`.

Assembly identity of relocated public transport types changed from `Clinic.Sync` to `Clinic.Contracts`. That change is the authorized DEC-002 relocation. External consumers `mobile-app` and `sync-service` use JSON rather than backend CLR types. HTTP contract tests assert JSON property names and status or error codes.

OpenAPI comparison used the host default recorded in B06: `AddOpenApi()` has no `CreateSchemaReferenceId` override, and ASP.NET Core 9 default schema IDs use `type.Name` without namespaces.

## 3. Architectural compliance

| Requirement | B08 finding |
| --- | --- |
| Contracts independent of Api, Application, Infrastructure, Sync, and Domain | Confirmed. No project references, no implementation usings, assembly references limited to framework assemblies. |
| Security consolidated under `Clinic.Application.Security` | Confirmed. Authentication, Sessions, Tokens, Pairing, Clinics, Crypto, Options, Audit, and Authorization live under Security. Remaining Application `Auth` content is the `AddApplicationAuth` compatibility shim in `Auth/DependencyInjection.cs`. |
| Photo repository wiring unchanged (DEC-003) | Confirmed. `SyncController` still injects concrete `PersonPhotoBatchRepository` and `MobilePatientPhotoRepository`. Infrastructure still registers those concrete types as scoped services. Photo repository diffs are using updates for relocated contract namespaces. |
| Audit wiring unchanged (DEC-003) | Confirmed. Host order remains `AddApplicationSecurity`, then `AddInfrastructure`, then the `HttpContextAuthAuditDecorator` wrapping `EfAuthAuditService`. `AddApplicationSecurity` still uses `TryAddSingleton<IAuthAuditService, NoOpAuthAuditService>()`. |
| Core push scanning unchanged (DEC-006) | Confirmed. `AddCorePushInfrastructure` still discovers repository implementations from the supplied assembly with `GetTypes`, generic `ICorePushSyncTableRepository<>` matching, and fail-fast missing or ambiguous checks. `CorePushRepositoryAssembly.Value` remains `typeof(CorePushSyncTitleRepository).Assembly`. Registry `typeof(CorePush*Payload)` entries now resolve to the relocated Contracts types. Core push repository implementations have no source diff. |
| Target framework `net9.0` (DEC-011) | Confirmed on all backend projects. |
| Domain remains independent; EF models remain in Infrastructure (DEC-001) | Confirmed. Domain has no source diff. |
| Public `GET /api/sync`, `LoginResponse`, `ApiMetaData`, `AddApplicationAuth`, `GuidValidator`, `SyncOperationSource`, and all `SyncEntityType` members retained | Confirmed. `AuthSessionResponse` remains unsealed. `LoginResponse` still inherits it. |

Dependency directions after B06:

- `Clinic.Contracts`: no project references
- `Clinic.Application`: Domain and Contracts
- `Clinic.Sync`: Application and Contracts
- `Clinic.Infrastructure`: Domain, Application, Contracts, and Sync
- `Clinic.Api`: Application, Contracts, Infrastructure, and Sync
- `Clinic.Tests`: Api, Contracts, Infrastructure, and Sync

No circular references were introduced. No packages were added, removed, or upgraded.

## 4. Coding-standard compliance

Authorized alignment from DEC-005, DEC-007, DEC-009, and DEC-012 was applied without unrelated rewrites:

- Public orchestrator interfaces were split into their own files. Cohesive interface groups were left together.
- Independently named public types were split where B02 required it (`SessionRefreshStatus`, `SyncAuthorizationStatus`, Core ack repositories).
- Redundant `using System;` and `using System.Collections.Generic;` were removed from handwritten Infrastructure models and `ClinicDbContext`. Migrations were not edited.
- Decorative banner separator lines were removed from the 16 listed clinical table configurations. Section labels remain as comments.
- Redundant `public` was removed from `ICorePushSyncTableHandler.ProcessAsync`.
- Helper and serialization tests moved from `tests/Clinic.Tests/Contracts` to `tests/Clinic.Tests/Sync`, with namespaces updated to match the folder. HTTP contract tests, including `PersonPhotoSqlServerWorkflowTests.cs`, remain in `Contracts`.
- `SyncController` dependency fields are `private readonly`. Safe concrete implementations listed in B03 were sealed. Public contract bases, partial host/ORM types, abstract handler bases, `CorePushWebApplicationFactory`, and migrations remain unsealed.
- First-sync internal names no longer repeat `Sync`.
- Security types use file-scoped namespaces that match destination folders.
- Relocated contract namespaces match destination folders.

Existing deviations that cleanup was not authorized to rewrite remain, including the pre-existing `xUnit2031` analyzer warning.

## 5. Diff inspection

`git status` and `git diff` were inspected against HEAD, including staged first-sync renames, unstaged modifications and deletions, and untracked destination files.

Observed change kinds:

- Documentation alignment in Api and Application Security module files
- File moves, namespace updates, and using updates
- Encapsulation and sealing
- First-sync internal renames
- Direct Contracts project references required by relocation
- Proven-unused template and leftover-folder removal
- Tracker and this report

Protected boundaries:

- No migration or schema diffs
- No package-version diffs
- No `Clinic.slnx`, `global.json`, appsettings, launch settings, or `deploy/` diffs
- No Domain source diffs
- No Core push repository implementation diffs
- No audit service or decorator diffs
- No backend changes outside the authorized structural batches
- `git diff --stat HEAD -- . ":(exclude)backend-api"` was empty. Untracked `sync-service/docs/maintenance/implementation-plan.md` is other-agent work and was left untouched.

UTF-8 body comparison of moved B05 Security files, B06 contract files, and B02 test files found 0 content differences after allowing for namespaces, usings, and the authorized B02 type splits. `SessionRefreshStatus` and `SyncAuthorizationStatus` enum members and values match the pre-split declarations.

No unintended behavior, public-contract, schema, dependency, or deployment change was found. No cleanup regression required correction.

## 6. Initial versus final build and test results

SQL isolation remains unestablished, so `PersonPhotoSqlServerWorkflowTests` was excluded with `--filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"` and was not executed. Later counts are compared with the filtered B00 baseline.

B00 recorded HEAD `d4bdab858665f9d8f6e32a0d8c0612f088e98fa7`. Current HEAD is `1e7dac206809790dca1f57c7cdd6302bdd200fd8`. Intervening commits added sync-service and frontend documentation. Backend source comparison uses the working tree against current HEAD.

### B00 filtered baseline

| Check | Result |
| --- | --- |
| Debug build | `dotnet build Clinic.slnx -c Debug`. Exit 0. Succeeded. 1 warning, 0 errors. |
| Release build | `dotnet build Clinic.slnx -c Release`. Exit 0. Succeeded. 1 warning, 0 errors. |
| Warning identity | `xUnit2031` at `tests/Clinic.Tests/Auth/DevicePairingServiceTests.cs(176,9)` |
| Filtered tests | Exit 1. Total 346, Passed 344, Failed 1, Skipped 1 |
| Failed identity | `Clinic.Tests.Engine.CorePushEngineTests.Payment_MissingRequiredCurrency_SkipsTheRow` at line 888, `Assert.NotEmpty() Failure: Collection was empty` |
| Skipped identity | `Clinic.Tests.Performance.SqlServerFirstSyncBenchmark.Measure_WideAppointmentsAndPackedRequests` because `CLINIC_SYNC_BENCHMARK_CONNECTION` was unset |
| Audit | Exit 1. High `Microsoft.Bcl.Cryptography` 10.0.2, `GHSA-jhxf-6qff-p2jg`, reported for `Clinic.Api` and `Clinic.Tests` |

### B08 final verification

Commands were run from `backend-api`.

| Check | Command | Result |
| --- | --- | --- |
| Debug build | `dotnet build Clinic.slnx -c Debug` | Exit 0. Succeeded. Incremental run reported 0 warnings because outputs were already current. Elapsed 00:00:07.03. |
| Debug warning capture | `dotnet build Clinic.slnx -c Debug --no-incremental` | Exit 0. Succeeded. 1 warning, 0 errors. Elapsed 00:00:20.92. Warning identity: `xUnit2031` at `tests/Clinic.Tests/Auth/DevicePairingServiceTests.cs(174,9)`. |
| Release build | `dotnet build Clinic.slnx -c Release` | Exit 0. Succeeded. Incremental run reported 0 warnings because outputs were already current. Elapsed 00:00:12.05. |
| Release warning capture | `dotnet build Clinic.slnx -c Release --no-incremental` | Exit 0. Succeeded. 1 warning, 0 errors. Elapsed 00:00:16.70. Warning identity: `xUnit2031` at `tests/Clinic.Tests/Auth/DevicePairingServiceTests.cs(174,9)`. |
| Filtered tests | `dotnet test tests/Clinic.Tests/Clinic.Tests.csproj -c Debug --nologo --filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"` | Exit 1. Total 346, Passed 344, Failed 1, Skipped 1, duration 8 s. Failed identity remains `Clinic.Tests.Engine.CorePushEngineTests.Payment_MissingRequiredCurrency_SkipsTheRow` (`Assert.NotEmpty()` at line 888). Skipped identity remains `Clinic.Tests.Performance.SqlServerFirstSyncBenchmark.Measure_WideAppointmentsAndPackedRequests`. |
| NuGet audit | `powershell -NoProfile -File ../.github/scripts/Invoke-NuGetVulnerabilityAudit.ps1 -Solution Clinic.slnx -OutputDirectory artifacts/audit` | Exit 1, the script's advisory-present result. High `Microsoft.Bcl.Cryptography` 10.0.2, `GHSA-jhxf-6qff-p2jg`, reported for `src/Clinic.Api/Clinic.Api.csproj` and `tests/Clinic.Tests/Clinic.Tests.csproj`. Output: `backend-api/artifacts/audit/Clinic.json`. No other advisories. |
| SDK | `dotnet --version` | `10.0.402`, matching root `global.json`. |

Comparison with B00:

- Debug and Release builds still succeed.
- Warning identity remains `xUnit2031` in `DevicePairingServiceTests.cs`. The line moved from `(176,9)` to `(174,9)` after B05 using updates shortened that file. The warning was not suppressed.
- Filtered test counts and failed/skipped identities match the filtered B00 baseline.
- Audit findings match B00 and ISSUE-004.
- The payment-test failure remains the pre-existing ISSUE-001 / ISSUE-014 result and is not a cleanup regression.
- No new warnings, failures, skips, or advisories appeared.

## 7. Compatibility verification

Checked at B08 against the working tree and executed tests:

- HTTP routes on `AuthController` and `SyncController` remain the existing auth and sync routes, including `GET /api/sync`.
- Relocated contracts keep JSON names, attributes, ignore behavior, defaults, and CLR type names.
- Auth error codes remain in the moved Security sources; body comparison found no code changes.
- Serialization tests, including relocated `MobilePullPatientRecordSerializationTests` and `UnixMillisecondsJsonConverterTests`, ran in the filtered suite with baseline identities.
- First-sync DI still registers the renamed orchestrator as scoped. First-sync contract tests ran as part of the filtered suite.
- Registry discovery continues to use `typeof` of the relocated Core push payload types.
- Public contract extensibility is preserved: `AuthSessionResponse` remains unsealed; `LoginResponse` remains present.
- Enum members, including `SyncEntityType.ProviderLocation`, remain declared.
- Schema, migrations, persisted mappings, and deployment files are unchanged.
- Target framework remains `net9.0`.

A successful build is necessary and was obtained. Equivalence evidence also includes the body comparison, architecture inspection, and matching filtered test identities.

## 8. Deferred findings and blocked tasks

No implementation batch is blocked. Deferred items remain recorded and were not remediated.

Existing backend register entries that remain deferred:

- ISSUE-001 payment-test expectation versus missing-currency skip behavior
- ISSUE-002 client-visible validation spelling
- ISSUE-003 mobile push supported-table message omission
- ISSUE-004 High NuGet advisory GHSA-jhxf-6qff-p2jg
- ISSUE-005 legacy password hash acceptance
- ISSUE-006 provider login updates by provider id only
- ISSUE-007 committed development JWT secret
- ISSUE-008 photo workflow test recreates a local SQL database
- ISSUE-009 first-sync batch receipts in process memory
- ISSUE-010 auth audit persistence failures swallowed
- ISSUE-011 later EF migrations missing Designer files
- ISSUE-012 unused domain enum members
- ISSUE-013 permission hook allows any authenticated principal
- ISSUE-014 baseline test failure and analyzer warning
- ISSUE-015 CRM transport failures mapped to invalid customer
- ISSUE-016 authenticated `GET /api/sync` returns an empty success response

B07 deferred `.vscode/settings.json`, `ProviderRoleDefaults`, and unused public members.

B01 recorded remaining documentation discrepancies that were left unchanged:

- `.github/workflows/backend-api.yml` SQL opt-in comments remain outside `backend-api` and still do not match `PersonPhotoSqlServerWorkflowTests`, already covered by ISSUE-008.
- `CUTOVER.md` still says the JWT always includes `role`, `sync_scope`, and `scope_version`. Device and core session tokens do not carry those claims; provider access-token generation still does. B01 aligned password-storage text only.

`PersonPhotoSqlServerWorkflowTests` remains excluded until an isolated test SQL resource is confirmed.

No newly discovered pre-existing issue required a new known-issues entry.

## 9. Remaining limitations

- `PersonPhotoSqlServerWorkflowTests` was not run. Photo SQL workflow behavior is unverified in this cleanup.
- The SQL first-sync benchmark remains skipped without `CLINIC_SYNC_BENCHMARK_CONNECTION`.
- OpenAPI schema identity was verified from host configuration and default ASP.NET Core 9 schema-id behavior recorded in B06, not from a generated schema snapshot comparison in B08.
- External CLR identity of relocated types changed by design. Compatibility for current mobile and sync-service consumers is JSON-based.
- Empty leftover directories remain at `src/Clinic.Sync/Core/Ack/Records`, `src/Clinic.Sync/Core/FirstSync/Records`, and `src/Clinic.Sync/Core/PersonPhotos` after contract relocation. They contain no source files.
- Historical assessment text still describes the pre-cleanup layout. The assessment is retained as historical evidence.
- Incremental Debug and Release builds can report 0 warnings when test outputs are already current. Warning identity comparison used `--no-incremental` rebuilds.
- Maintainers must review completion. This report does not retire the cleanup protocol.

## 10. Module documentation

B08 reviewed `src/Clinic.Api/Security/MODULE.md`, `src/Clinic.Application/Security/MODULE.md`, and `src/Clinic.Application/Security/CUTOVER.md`. Application Security `MODULE.md` already describes the consolidated Security layout and Contracts ownership of public WatermelonDB payload shapes. Api Security `MODULE.md` matches current authorize attributes and routes. No further module-documentation edit was required.

## 11. Acceptance

B08 acceptance is supported by executed inspection and verification:

- No new known verification failures relative to the filtered B00 baseline
- Approved organization applied; no blocked contract groups
- Contracts remain independent
- Security is consolidated
- Photo repository and audit wiring remain unchanged
- Core push registry scanning remains unchanged
- Target framework remains `net9.0`
- Deferred findings, blockers, and limitations are recorded

The cleanup protocol remains Active pending maintainer review and ecosystem-wide completion. That sentence is the state at the end of this report. The maintainer completed the review and Retired the protocol on 2026-12-17.
