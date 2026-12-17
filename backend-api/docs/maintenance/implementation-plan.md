# Backend Structural Standardization Implementation Plan

## 1. Document information

| Field | Value |
| --- | --- |
| Document | Backend structural standardization implementation plan |
| Status | Historical. Execution is recorded in the implementation report. Not an authorization for new work. |
| Scope | `backend-api` only |
| Authority | Approved backend standards and DEC-001–DEC-012 override historical assessment recommendations |
| Approval | Maintainer authorized start of implementation; this plan is the execution record |
| Governing docs | Root `AGENTS.md`, `docs/engineering/principles.md`, `docs/maintenance/cleanup-plan.md`, `docs/maintenance/known-issues.md`; `backend-api/AGENTS.md`, `.editorconfig`, `docs/engineering/architecture.md`, `docs/engineering/coding-standards.md`, `docs/engineering/project-structure.md`, `docs/maintenance/cleanup-plan.md`, `docs/maintenance/codebase-assessment.md` |
| Source | Approved backend standardization plan, adapted for execution |
| Deliverable of this document | Actionable B00–B08 plan with a progress tracker |
| Final report | `backend-api/docs/maintenance/implementation-report.md` (written in B08) |
| Assessment baseline | Commit `c505aba451167b10153895d16a87e48b7c06ffef` (historical evidence only; B00 re-establishes the live baseline) |

Historical as of 2026-12-17. Later sentences that say not to retire the cleanup protocol, or that the protocol remains Active, describe this plan while it was running. The maintainer retired the protocol on 2026-12-17 by accepting `docs/maintenance/final-closure-report.md`. This plan is not an instruction to continue cleanup.

This plan executes the approved backend structural standardization in batches B00–B08. Work preserves observable behavior, wire contracts, and deferred defects. Batches run sequentially after this document is written.

## 2. Approved decisions

These decisions constrain every batch. Historical assessment recommendations apply only as qualified here.

| ID | Decision |
| --- | --- |
| DEC-001 | Keep thin Domain and Infrastructure EF models. |
| DEC-002 | Relocate public transport contracts only after inventory and compatibility checks; defer blocked groups. |
| DEC-003 | Do not introduce photo-repository ports or change audit wiring. |
| DEC-004 | Consolidate Application Auth and Security under Security. |
| DEC-005 | Remove only proven-safe unused artifacts. |
| DEC-006 | Keep Core push registry scanning and other explicit registrations. |
| DEC-007 | Seal safe implementations; preserve public contract extensibility. |
| DEC-008 | Do not consolidate controller helpers. |
| DEC-009 | Rename redundant first-sync internal types after compatibility checks. |
| DEC-010 | No dependency changes. |
| DEC-011 | Keep `net9.0`. |
| DEC-012 | Apply approved coding conventions. |

Additional cleanup-plan constraints that remain binding:

- Do not implement REC-010 or REC-011.
- Preserve public `GET /api/sync`, `LoginResponse`, `ApiMetaData`, and all enum members.
- Public `AddApplicationAuth` removal requires explicit separate compatibility approval; retain the shim.
- Do not rename `GuidValidator`. Its responsibility is GUID validation.
- `LoginResponse` inherits `AuthSessionResponse`; do not seal the base or remove public DTOs.
- `SyncEntityType.ProviderLocation` uses implicit numeric enum values; retain all members.

## 3. Scope boundaries

In scope: documentation alignment, formatting and source organization, encapsulation, safe type sealing, first-sync internal naming, Application Security consolidation, public transport contract relocation, proven-safe unused-code removal, and final verification, all inside `backend-api`.

Out of scope for every batch:

- Bug or security fixes
- Business-logic changes
- Sync algorithm, order, or transaction changes
- Wire-name changes
- Migrations or schema changes
- Dependency or SDK changes
- Commits, pushes, merges, or deployment
- Edits outside `backend-api`
- Retirement of the cleanup protocol or removal of cleanup references from `AGENTS.md`

Newly discovered pre-existing issues go to `docs/maintenance/known-issues.md`. Recording a finding does not authorize remediation.

Do not edit `sync-service` or `mobile-app`. Inspect them only for B06 compatibility evidence.

## 4. Execution model

1. This document is the approved execution plan and progress tracker.
2. Execute B00 through B08 sequentially. Routine re-approval is not required between batches.
3. After each batch:
   - Inspect the diff.
   - Check architectural and compatibility boundaries.
   - Run the batch verification.
   - Compare results with the B00 baseline.
   - Correct only regressions introduced by this work.
   - Update the tracker for that batch.
4. Stop the affected change and escalate when behavioral equivalence or compatibility cannot reasonably be established (CL-012). Mark the batch `blocked` or `deferred` and record the reason.
5. Preserve existing user changes. Do not reset or overwrite unrelated work.
6. Do not claim a check passed without executing it or obtaining trustworthy evidence.

Allowed tracker statuses: `pending`, `in_progress`, `completed`, `blocked`, `deferred`.

## 5. Verification commands

Run from `backend-api` unless noted. Inspect CI first; the repository-approved commands are:

| Purpose | Command |
| --- | --- |
| Debug build | `dotnet build Clinic.slnx -c Debug` |
| Release build | `dotnet build Clinic.slnx -c Release` |
| Tests (safe form decided in B00) | `dotnet test tests/Clinic.Tests/Clinic.Tests.csproj -c Debug --nologo` plus the B00 SQL exclusion filter when isolation is not established |
| NuGet audit | `../.github/scripts/Invoke-NuGetVulnerabilityAudit.ps1 -Solution Clinic.slnx -OutputDirectory artifacts/audit` when applicable |
| SDK pin check | `dotnet --version` compared with root `global.json` (`10.0.402`, roll-forward disabled) |

CI also writes binlogs, TRX results, and audit JSON under `backend-api/artifacts/`. Local verification may omit those extra logger arguments. Record the exact commands actually run.

CI-equivalent Debug/Release builds in `.github/workflows/backend-api.yml` are:

- `dotnet build Clinic.slnx -c Debug -bl:artifacts/logs/debug.binlog`
- `dotnet build Clinic.slnx -c Release -bl:artifacts/logs/release.binlog`

The CI test command is:

```text
dotnet test tests/Clinic.Tests/Clinic.Tests.csproj -c Debug --nologo --results-directory artifacts/test-results --logger "console;verbosity=minimal" --logger "trx;LogFileName=Clinic.Tests.trx" -bl:artifacts/logs/tests.binlog
```

Use the simpler local test command unless TRX or binlog output is needed for comparison. Always apply the same SQL exclusion filter used for the B00 baseline when isolation is not established.

Compare exact warning identities, failed/skipped test identities, and audit findings with B00. Do not change test expectations, suppress `xUnit2031`, or treat the existing payment-test failure as a cleanup regression.

Expected baseline identities to preserve, subject to B00 confirmation on current HEAD:

- Failed test: `Payment_MissingRequiredCurrency_SkipsTheRow`
- Skipped SQL benchmark when `CLINIC_SYNC_BENCHMARK_CONNECTION` is unset
- Warning `xUnit2031` in `DevicePairingServiceTests.cs`
- High advisory `GHSA-jhxf-6qff-p2jg`

Assessment-reported counts, to be re-established rather than assumed: Debug/Release builds passed with one `xUnit2031` warning; 345 passed, 1 failed, 1 skipped, 347 total. If the photo workflow class is excluded, later counts must match the filtered B00 baseline, not the unfiltered assessment totals.

The NuGet audit script exits non-zero when any advisory is reported. A non-zero exit caused only by the known High advisory is a baseline identity, not a new cleanup failure. Do not change packages to clear it (DEC-010, CL-007).

## 6. SQL safety rules

`PersonPhotoSqlServerWorkflowTests` drops and recreates `Dentrooper360_Mobile_PhotoTest` on `localhost`. The factory connects with `Server=localhost` and database name `Dentrooper360_Mobile_PhotoTest`. Isolation is not established by a dedicated isolated instance.

Rules:

1. B00 inspects the connection target and decides whether isolation is established.
2. Unless B00 confirms an isolated test SQL resource, exclude that class with a documented filter and compare every later run against the same filtered baseline.
3. Do not run database-destructive tests against an unverified SQL resource.
4. Do not access production resources.
5. Do not change the photo workflow test to add an opt-in guard during cleanup (ISSUE-008 remains deferred).
6. Keep HTTP contract tests, including `PersonPhotoSqlServerWorkflowTests.cs`, in `Contracts` even when the class is excluded from execution.
7. CI comments mention `CLINIC_SYNC_SQL_INTEGRATION`, `CLINIC_SYNC_SQL_TEST_SERVER`, and `CLINIC_SYNC_BENCHMARK_CONNECTION`. The photo workflow test does not read those variables. That discrepancy is recorded; the workflow file is outside `backend-api` and is not edited.

Suggested exclusion filter when isolation is not confirmed, to be recorded exactly in B00 if used:

```text
--filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"
```

## 7. Overall acceptance criteria

The standardization is acceptable when:

- No intentional behavioral, contract, schema, dependency, or deployment changes were made.
- No new known verification failures exist relative to the B00 baseline.
- Approved organization and standards are applied, or blocked groups are documented.
- Deferred findings, blockers, and verification limitations are recorded.
- Compatibility risks in section 16 were checked at the batches that introduce them.
- `Clinic.Contracts` remains independent of Api, Application, Infrastructure, Sync, and Domain.
- Application Security is consolidated under Security, with DI, configuration, and auth behavior preserved.
- Photo repository and audit wiring remain unchanged (DEC-003).
- Core push registry scanning remains unchanged (DEC-006).
- Target framework remains `net9.0` (DEC-011).

Maintainers review completion. Backend-only completion does not retire the root cleanup protocol.

## 8. B00 — Baseline verification

Status at plan write: pending. Depends on this approved plan.

Purpose: record the live baseline before any source or documentation edits.

Tasks:

1. Record branch, HEAD, and working-tree status. Preserve existing user changes.
2. Confirm current source still matches the inventory used for this plan, and note any drift before editing.
3. Establish the current Debug build, Release build, test, and audit baseline. Record exact commands, warning identities, failed/skipped test identities, and audit findings.
4. Inspect `PersonPhotoSqlServerWorkflowTests` connection target and decide whether isolation is established. If not, record the exclusion filter used for all later comparisons.
5. Record SDK version against root `global.json`.

Inventory checkpoints to confirm before later edits:

- First-sync types remain `CoreFirstSyncSyncContext`, `CoreFirstSyncSyncOrchestrator`, and `ICoreFirstSyncSyncOrchestrator`.
- `SyncController` still declares eleven `public readonly` dependency fields.
- Application Auth implementations still live under `Clinic.Application/Auth`.
- Public sync transport types still live under `Clinic.Sync`.
- `Clinic.Contracts` still has no project references.
- `Clinic.Sync` currently references Application only; `Clinic.Infrastructure` currently references Domain, Application, and Sync; `Clinic.Tests` currently references Api, Infrastructure, and Sync.

Acceptance: baseline documented in this implementation plan; no source changes.

Verification: the commands in section 5, using the SQL-safe test form decided in this batch. Record outcomes in the B00 tracker entry.

## 9. B01 — Documentation alignment

Status at plan write: pending. Depends on B00.

Align backend documentation with current implementation. Do not change workflow behavior.

Files:

- `backend-api/src/Clinic.Api/Security/MODULE.md`: replace `CoreApiKeyAuthorizeAttribute` with `CoreSyncAuthorizeAttribute`; document `CrmApiKeyAuthorizeAttribute`; describe mobile authorization as JWT plus live pairing.
- `backend-api/src/Clinic.Application/Security/MODULE.md`: describe current pairing and Core JWT authorization; keep the statement that implementations currently live under Auth until B05 moves them. After B05, update this file again so it matches the consolidated layout. After B06, update the sync-protocol sentence so public payload shapes are owned by `Clinic.Contracts`.
- `backend-api/src/Clinic.Application/Security/CUTOVER.md`: align password-storage wording with current Core-hash behavior without changing operational requirements.
- `backend-api/src/Clinic.Api/Auth/README.md`: keep accurate until B07 removes the leftover folder.

CI comments in `.github/workflows/backend-api.yml` mention SQL opt-in variables that the photo workflow test does not read. That file is outside `backend-api`, so it will not be edited. Record the remaining discrepancy if it is still inaccurate.

Acceptance: backend module docs match current types and routes; no source or CI behavior change.

Verification: documentation review plus Debug build.

## 10. B02 — Formatting and source organization

Status at plan write: pending. Depends on B01.

Standards: coding standards sections 1–2; project-structure file rules; REC-005/006/007/012 as qualified by the approved plan.

### B02.1 Interface files

Split public orchestrator interfaces into their own files, keeping names and namespaces:

- `ICoreAckSyncOrchestrator` from `backend-api/src/Clinic.Sync/Core/Ack/Orchestration/CoreAckSyncOrchestrator.cs`
- `ICorePullSyncOrchestrator` from `backend-api/src/Clinic.Sync/Core/Pull/Orchestration/CorePullSyncOrchestrator.cs`
- `IMobilePullSyncOrchestrator` from `backend-api/src/Clinic.Sync/Mobile/Pull/Orchestration/MobilePullSyncOrchestrator.cs`
- `IMobilePushSyncOrchestrator` from `backend-api/src/Clinic.Sync/Mobile/Push/Orchestration/MobilePushSyncOrchestrator.cs`

Keep cohesive interface groups together: `ICoreAckRepositories.cs`, `IMobilePullSyncTableHandler.cs`, `IMobilePushSyncTableHandler.cs`.

### B02.2 File names and multi-type files

- Split `backend-api/src/Clinic.Infrastructure/Repositories/Sync/Core/Ack/CoreAckRepositories.cs` into `CoreAckOutboxRepository.cs` and `CoreAckLiveEntityRepository.cs`.
- For cohesive enum-plus-result files, keep the pair together and rename to the primary result type only if the current name already matches that result. Prefer splitting independently named public types:
  - `SessionRefreshInspection.cs` → `SessionRefreshStatus.cs` and `SessionRefreshInspection.cs`
  - `SyncAuthorizationDecision.cs` → `SyncAuthorizationStatus.cs` and `SyncAuthorizationDecision.cs`
- Keep cohesive groups in one file: `ProviderRoleDefaults.cs`, `CorePushUpsert.cs`, `UnixMillisecondsJsonConverters.cs`, photo payload groups, `ApiResponse.cs`, `ServiceResponse.cs`, `MobilePullMigrationPayload.cs`, `MobilePatientPhotoPagePlanner.cs`, `MobilePullMigrationColumnMatchers.cs`.
- Rename a cohesive file only when the current name matches neither the primary type nor an established group name. `ProviderRoleDefaults.cs` remains the group name.

### B02.3 Formatting

- Remove redundant `using System;` and `using System.Collections.Generic;` from handwritten Infrastructure models and `backend-api/src/Clinic.Infrastructure/Persistence/ClinicDbContext.cs`. Leave migrations unchanged.
- Remove decorative banner comments from the 16 clinical `*TableConfiguration` files only where the section labels add no information beyond the following code. If a banner is purely decorative, remove the banner lines and keep any meaningful section label as a normal comment only when it still explains intent.
- Remove redundant `public` from `ICorePushSyncTableHandler.ProcessAsync`.
- Do not rename `GuidValidator`. Its responsibility is GUID validation.

The 16 clinical configuration files currently using decorative banners are:

- `AppointmentTableConfiguration.cs`
- `AppointmentTypeTableConfiguration.cs`
- `BloodTypeTableConfiguration.cs`
- `CurrencyTableConfiguration.cs`
- `GenderTableConfiguration.cs`
- `LocationTableConfiguration.cs`
- `PatientTableConfiguration.cs`
- `PaymentMethodTableConfiguration.cs`
- `PaymentTableConfiguration.cs`
- `PaymentTypeTableConfiguration.cs`
- `PersonTableConfiguration.cs`
- `ProviderTableConfiguration.cs`
- `RecallTableConfiguration.cs`
- `ServiceStatusTableConfiguration.cs`
- `ServiceTableConfiguration.cs`
- `TitleTableConfiguration.cs`

### B02.4 Test placement

Move helper and serialization tests out of `tests/Clinic.Tests/Contracts` into `tests/Clinic.Tests/Sync`, updating only namespaces to match the folder:

- `TimeHelperTests.cs`, `AuditHelperTests.cs`, `ColorHelperTests.cs`
- `MobilePullChangeMergerTests.cs`, `MobilePullChangeClassifierTests.cs`, `MobilePullMigrationResolverTests.cs`, `MobilePatientPhotoPagePlannerTests.cs`
- `UnixMillisecondsJsonConverterTests.cs`, `MobilePullPatientRecordSerializationTests.cs`

Keep HTTP contract tests, including `PersonPhotoSqlServerWorkflowTests.cs`, in `Contracts`.

Compatibility risks: file moves must not change type names, namespaces of production types, or test assertions.

Acceptance: Debug and Release builds succeed; test identities match baseline.

Verification: Debug build, Release build, and the B00 safe test command.

## 11. B03 — Encapsulation and safe type sealing

Status at plan write: pending. Depends on B02.

### B03.1 SyncController fields

In `backend-api/src/Clinic.Api/Controllers/SyncController.cs`, change the eleven `public readonly` dependency fields to `private readonly`. Tests do not reference these fields. Keep field names and constructor capture unchanged.

The eleven fields are:

- `_corePushValidator`
- `_coreFirstSyncValidator`
- `_corePullValidator`
- `_coreAckValidator`
- `_mobilePullValidator`
- `_mobilePushValidator`
- `_patientPhotoValidator`
- `_coreSyncService`
- `_mobileSyncService`
- `_personPhotos`
- `_patientPhotos`

### B03.2 Safe sealing

Seal concrete types that are not inherited and are not public-contract extension points:

- `AuthController`, `SyncController`
- `MobileSyncAuthorizeAttribute`
- `CorePushSyncContextResults`
- The 18 unsealed clinical `*TableConfiguration` classes:
  - `AppointmentTableConfiguration`
  - `AppointmentTypeTableConfiguration`
  - `BloodTypeTableConfiguration`
  - `CurrencyTableConfiguration`
  - `CustomerDefaultCurrencyTableConfiguration`
  - `GenderTableConfiguration`
  - `LocationTableConfiguration`
  - `PatientTableConfiguration`
  - `PaymentMethodTableConfiguration`
  - `PaymentTableConfiguration`
  - `PaymentTypeTableConfiguration`
  - `PersonTableConfiguration`
  - `ProviderTableConfiguration`
  - `ProviderWorkingHoursTableConfiguration`
  - `RecallTableConfiguration`
  - `ServiceStatusTableConfiguration`
  - `ServiceTableConfiguration`
  - `TitleTableConfiguration`

Do not seal:

- `AuthSessionResponse`, because `LoginResponse`, `RefreshResponse`, and `SwitchClinicResponse` inherit it
- `Program` and `ClinicDbContext`, which are partial host/ORM types
- Partial EF models, which remain ORM-shaped
- Abstract handler bases
- `CorePushWebApplicationFactory`, which is inherited by `RateLimitWebApplicationFactory`
- Migrations

Record inheritance, consumer, reflection, and serializer checks before sealing. Do not seal public contracts.

Acceptance: inheritance and consumer checks recorded; no public contract sealing; builds and tests match baseline.

Verification: Debug build, Release build, and the B00 safe test command.

## 12. B04 — First-sync naming standardization

Status at plan write: pending. Depends on B03.

Rename internal backend types only:

- `CoreFirstSyncSyncContext` → `CoreFirstSyncContext`
- `CoreFirstSyncSyncOrchestrator` → `CoreFirstSyncOrchestrator`
- `ICoreFirstSyncSyncOrchestrator` → `ICoreFirstSyncOrchestrator`

Update declarations, file names, DI registration in `CoreFirstSyncDependencyInjection.cs`, and references in `CoreSyncService.cs`. Search for `nameof`, `typeof`, reflection, and tests before renaming. Do not rename similarly named types in `sync-service`.

Current locations:

- `backend-api/src/Clinic.Sync/Core/FirstSync/Context/CoreFirstSyncSyncContext.cs`
- `backend-api/src/Clinic.Sync/Core/FirstSync/Orchestration/CoreFirstSyncSyncOrchestrator.cs`
- `backend-api/src/Clinic.Sync/Core/FirstSync/Orchestration/ICoreFirstSyncSyncOrchestrator.cs`

Acceptance: old names absent from `backend-api`; DI still resolves first-sync; first-sync contract tests match baseline.

Verification: Debug build, Release build, the B00 safe test command, and a repository search confirming the old names are absent from `backend-api`.

## 13. B05 — Application Security module consolidation

Status at plan write: pending. Depends on B04. High risk.

Map files first, then move. Preserve authentication, authorization, pairing, sessions, configuration keys, DI registrations, lifetimes, and order.

Keep in place:

- `Normalization/StringNormalizer.cs`
- `Validation/GuidValidator.cs`
- `Security/DependencyInjection.cs` method `AddApplicationSecurity`
- `Security/SecurityClaimTypes.cs`
- Existing Security Audit, Authorization, Clinics port, Crypto, Pairing port, and Sessions ports
- Public shim `AddApplicationAuth` in namespace `Clinic.Application.Auth`

Create `Security/Authentication/` and `Security/Options/` only when files land there.

Move map:

- Authentication: `AuthLockoutDefaults`, `AuthProviderRecord`, `IAuthProviderRepository`, `ICustomerDefaultCurrencyRepository`, `PersonFullNameComposer`, CRM client port and result, `LoginRequestValidator`, `VerifyCustomerRequestValidator`
- Sessions: `AuthService`, `AuthUserMapper`, `CoreCustomerAuthService`, `RefreshRequestValidator`, `LogoutRequestValidator`
- Tokens: JWT and refresh/session-refresh services and records, token repositories/ports, `RefreshTokenGenerator`, and the B02 session-refresh files
- Pairing: `DevicePairingService`, `DevicePairingDefaults`, `DevicePairingRecord`, `IDevicePairingRepository`, `PairRequestValidator`
- Clinics: membership record and repository port, switch/unpair validators
- Crypto: `ApiKeyHasher`, `CoreJwtKeyDeriver`, `SharedSecretComparer`
- Options: `JwtOptions`, `CrmOptions`
- Security root: `MobileSyncScopeMapper`, shared by clinics, tokens, and Sync

Namespaces follow destination folders. Update usings in Application, Api, Infrastructure, Sync, and Tests, including fully qualified names such as `Clinic.Application.Auth.Security.ApiKeyHasher`.

Preserve:

- `AddApplicationSecurity` registrations, lifetimes, `TryAddSingleton` audit fallback, and `AuthService` factories for both session and membership interfaces
- Option section names, property names, defaults, and validation messages
- Host order: `AddApplicationSecurity`, then Infrastructure, then the HTTP audit decorator
- `AuthUserMapper` as `internal`
- Infrastructure implementations in Infrastructure

After moves, remove empty `Auth` folders except the compatibility shim file. Update `MODULE.md` to the consolidated layout.

Subtasks, each compiled before the next:

1. Options and crypto
2. Tokens
3. Authentication and sessions
4. Pairing and clinics
5. Using updates and empty-folder cleanup

Acceptance: same registrations and auth behavior; auth unit and contract tests match baseline; no Infrastructure types moved into Application.

Verification: Debug build after each subtask; Debug and Release builds plus the B00 safe test command after the batch.

## 14. B06 — Public transport contract relocation

Status at plan write: pending. Depends on B05. High risk.

`Clinic.Contracts` must remain free of Api, Application, Infrastructure, Sync, and Domain references. Add direct Contracts references to Sync, Infrastructure, and Tests. Do not add packages, mapping layers, type forwarders, or duplicate DTOs.

Before editing, produce a type inventory including source path, destination, external endpoint/protocol reachability, nested/generic/base dependencies, current CLR and wire identities, serializer attributes, validators, registry/reflection usages, DI, tests, and consumers. Inspect both `mobile-app` and `sync-service` for integration references only.

Classify each type: move, retain, shared transport, or blocked/defer. Review dependency closure and proposed direct project references. No implementation dependency from Contracts, no cycles, no new packages.

Before each family moves, record current JSON names, attributes, defaults, and existing contract-test evidence. Capture OpenAPI schema/operation comparison where available. Move pure transport types, update usings and generic arguments, and keep validators, registries, handlers, contexts, and repository ports in Sync.

Namespaces will match destination folders. If OpenAPI schema IDs include namespaces, retain original namespaces so schema identity stays stable.

Target layout from approved project structure, with exact names depending on the inventory:

```text
Clinic.Contracts/
  Sync/
    Common/
    Core/
      Push/
      Pull/
      Ack/
      FirstSync/
      PersonPhotos/
    Mobile/
      Push/
      Pull/
      Photos/
```

Use table-specific folders inside operation groups when enough related wire types exist. Shared transport DTOs used by multiple directions belong at their narrowest common ownership scope. Do not create empty folder skeletons.

### Families

1. Shared: `SyncTableChanges` and `ICorePushSyncTablePayload` to `Clinic.Contracts/Sync/Common` and `Clinic.Contracts/Sync/Core/Push`. The interface must move with the payloads.
2. Core push: request/response and all 18 table payloads, including person, patient, and appointment payloads reused by first-sync and Core pull. Do not duplicate pull copies.
3. Core pull: request/response only.
4. Core ack: request/response, `CoreAckCreatedIdentity`, `CoreAckIssue`.
5. Core first-sync: request/response.
6. Core person photos: batch request, item, and response. Keep the cohesive group together unless one-type-per-file can be done without changing shape.
7. Mobile pull: request, migration payloads, response, and pull records. Move `MobilePullPatientRecord.IncludeProfilePhoto` unchanged.
8. Mobile push: request and push records. Keep push records separate from pull records.
9. Mobile photos: request, response, and record.

Retain in Sync: validators, `CorePushSyncOperationRecord`, `*SyncEntity` types, contexts, registries, repository ports, `SyncChangeCounter`, Unix-millisecond converters, `MobileSyncJsonSerializerOptions`, and `TimeHelper`. Converters stay in Sync because they contain serialization behavior and depend on `TimeHelper`.

Preserve CLR type names, JSON names, `[JsonIgnore]` behavior, host camelCase where attributes are absent, enum encodings, defaults, validation, routes, status codes, error codes, registry `typeof` discovery, generic DI keys, and auth-filter CLR matching. `mobile-app` and `sync-service` consume JSON, not backend CLR types; inspect them only for compatibility and do not edit them.

Defer any family whose wire or discovery compatibility cannot be established.

Acceptance per family: Debug build; relevant contract and engine tests match baseline; Contracts project still has no implementation references. After all families: Release build and full safe test run.

## 15. B07 — Proven-safe unused-code removal

Status at plan write: pending. Depends on B06.

Remove only after a final reference check:

- `backend-api/src/Clinic.Api/Clinic.Api.http`, unused weatherforecast template
- `backend-api/src/Clinic.Api/dotnet-tools.json`, empty tool manifest
- `backend-api/src/Clinic.Api/Auth/README.md` and the leftover Api Auth folder

Retain `LoginResponse`, `ApiMetaData`, `GET /api/sync`, `AddApplicationAuth`, `GuidValidator`, `SyncOperationSource`, and all `SyncEntityType` members. Defer `.vscode/settings.json`, `ProviderRoleDefaults`, and unused public members.

A passing compile alone is insufficient proof of non-use. Check references, reflection, DI, serialization, configuration, generated-code, and consumer use as applicable.

Acceptance: removed files have no remaining references; builds and tests match baseline.

Verification: reference search, Debug build, Release build, and the B00 safe test command.

## 16. B08 — Final backend verification

Status: completed. Depends on B07.

1. Inspect the full diff for unintended behavior, contract, schema, dependency, or deployment changes.
2. Confirm architecture: Contracts independent; Security consolidated; photo repository and audit wiring unchanged; Core push scanning unchanged.
3. Run Debug build, Release build, the safe test command, and the NuGet audit.
4. Compare warnings, failed/skipped identities, and audit findings with B00.
5. Update module documentation if later batches changed described structure.
6. Write `backend-api/docs/maintenance/implementation-report.md` with completed batches, contract relocation results, compliance, initial versus final verification, deferred findings, blockers, and limitations.
7. Do not retire the cleanup protocol or remove cleanup references from `AGENTS.md`.

Acceptance: no new known regressions; approved organization applied or blocked groups documented; report supported by executed verification.

## 17. Compatibility risks

- B05 namespace changes are internal; missed usings fail compilation, while missed fully qualified names must be searched explicitly.
- B06 changes assembly identity of public transport types. JSON compatibility is the external contract. Registry and DI discovery must keep using the relocated CLR types.
- Sealing is unsafe for inherited public contracts and test factories.
- First-sync renames must stay inside `backend-api`.
- Destructive SQL tests remain excluded unless isolation is confirmed.
- File moves in B02 must not change production type names, production namespaces, or test assertions.
- B06 must preserve JSON names, attributes, converters, defaults, nullability, validation, protocol semantics, status codes, routes, errors, OpenAPI schema behavior, and externally consumed CLR identity where such identity is part of the contract.
- Do not introduce new mapping layers, type forwarders, or compatibility shims without separate review.
- Stop and defer a B06 family when evidence is insufficient. A successful build is necessary but not sufficient.

## 18. Progress tracker

Each batch records status (`pending`, `in_progress`, `completed`, `blocked`, `deferred`), files changed, verification commands and outcomes, blockers, and deferred work.

### write-plan — Write approved plan and tracker

| Field | Value |
| --- | --- |
| Status | completed |
| Files changed | `backend-api/docs/maintenance/implementation-plan.md` |
| Verification commands and outcomes | Documentation write only. No build or test commands were required for this todo. Source plan was read in full and adapted into this file. |
| Blockers | None |
| Deferred work | None |

### B00 — Baseline verification

| Field | Value |
| --- | --- |
| Status | completed |
| Files changed | `backend-api/docs/maintenance/implementation-plan.md` only. No application source, tests, contracts, CI, or dependencies were modified. Generated build/test/audit output under `backend-api/artifacts/` and `bin/`/`obj/` is verification output, not a source change. |
| Verification commands and outcomes | See the recorded baseline below. Debug and Release builds succeeded with one `xUnit2031` warning. The filtered test run failed with the pre-existing payment-test failure. The NuGet audit exited 1 because of the known High advisory. |
| Blockers | None |
| Deferred work | `PersonPhotoSqlServerWorkflowTests` remains excluded until an isolated test SQL resource is confirmed. ISSUE-001, ISSUE-004, ISSUE-008, and ISSUE-014 remain deferred. Later batches must compare against this filtered baseline. |

B00 baseline recorded on 2026-12-13:

| Item | Recorded value |
| --- | --- |
| Branch | `refactor/codebase-standrization`, tracking `origin/refactor/codebase-standrization` |
| HEAD | Baseline recording started at `c9caaf1bdb14d8c09ec5fef8107601f83f52f1d8` (`docs(backend): establish engineering standards and structural cleanup plan`). During B00, HEAD advanced to `d4bdab858665f9d8f6e32a0d8c0612f088e98fa7` (`docs(sync-service): document codebase assessment and deferred issues`, 2026-12-13 16:53:09 +0200). That commit changed only `docs/maintenance/known-issues.md` and added `sync-service/docs/maintenance/codebase-assessment.md`. `git diff --stat c9caaf1bdb14d8c09ec5fef8107601f83f52f1d8 HEAD -- backend-api` was empty. Later batches should treat `d4bdab858665f9d8f6e32a0d8c0612f088e98fa7` as the post-B00 HEAD, with backend source identical to the start SHA. |
| Working-tree status | Start: modified `docs/maintenance/known-issues.md`; untracked `backend-api/docs/maintenance/implementation-plan.md` and `sync-service/docs/maintenance/`. Those known-issues and sync-service assessment files were existing user/other-agent work and were preserved. After the unrelated documentation commit, the working tree contained only untracked `backend-api/docs/maintenance/implementation-plan.md`. No backend source files were dirty at start or after verification. Existing user changes were not reset or overwritten. |
| Inventory drift | No source drift against the implementation-plan inventory. First-sync types remain `CoreFirstSyncSyncContext`, `CoreFirstSyncSyncOrchestrator`, and `ICoreFirstSyncSyncOrchestrator`. `SyncController` still declares the eleven listed `public readonly` dependency fields. Application Auth implementations still live under `Clinic.Application/Auth`. Public sync transport types still live under `Clinic.Sync`. `Clinic.Contracts` still has no project references. `Clinic.Sync` still references Application only. `Clinic.Infrastructure` still references Domain, Application, and Sync. `Clinic.Tests` still references Api, Infrastructure, and Sync. Assessment commit `c505aba451167b10153895d16a87e48b7c06ffef` is an ancestor of current HEAD. `git diff --stat c505aba451167b10153895d16a87e48b7c06ffef HEAD -- backend-api` showed documentation additions only (`.editorconfig`, `AGENTS.md`, engineering docs, cleanup plan, assessment). Backend source files were unchanged from the assessed inventory. |
| SDK version vs `global.json` | `dotnet --version` reported `10.0.402`. Root `global.json` pins SDK `10.0.402` with `rollForward: disable` and `allowPrerelease: false`. Installed SDKs also include `9.0.321`. The active SDK matches the pin. |
| Debug build command and outcome | From `backend-api`: `dotnet build Clinic.slnx -c Debug`. Exit code 0. Build succeeded. 1 warning, 0 errors. Time elapsed 00:00:18.10. |
| Release build command and outcome | From `backend-api`: `dotnet build Clinic.slnx -c Release`. Exit code 0. Build succeeded. 1 warning, 0 errors. Time elapsed 00:00:14.61. |
| Test command, filter, and outcome | SQL isolation was not established, so the unfiltered suite was not executed. Listing only, from `backend-api`: `dotnet test tests/Clinic.Tests/Clinic.Tests.csproj -c Debug --nologo --list-tests` discovered 347 tests, including `Clinic.Tests.Contracts.PersonPhotoSqlServerWorkflowTests.Clinical_sync_photo_sync_deletion_and_historical_retry_stay_consistent`. `dotnet test tests/Clinic.Tests/Clinic.Tests.csproj -c Debug --nologo --list-tests --filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"` discovered 346 tests. `dotnet test tests/Clinic.Tests/Clinic.Tests.csproj -c Debug --nologo --list-tests --filter "FullyQualifiedName~PersonPhotoSqlServerWorkflowTests"` discovered that one photo-workflow test. Executed command: `dotnet test tests/Clinic.Tests/Clinic.Tests.csproj -c Debug --nologo --filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests" --results-directory artifacts/test-results --logger "console;verbosity=normal" --logger "trx;LogFileName=Clinic.Tests.B00.trx"`. Extra result loggers were used only to capture identities. Exit code 1. Total 346, Passed 344, Failed 1, Skipped 1, duration 10.6210 s. TRX: `backend-api/artifacts/test-results/Clinic.Tests.B00.trx`. The photo workflow class did not appear in the executed results. Later batches must use the same exclusion filter and compare against 344 passed, 1 failed, 1 skipped, 346 total, not the unfiltered assessment totals of 345 passed, 1 failed, 1 skipped, 347 total. |
| Warning identities | Debug and Release: `xUnit2031` at `tests/Clinic.Tests/Auth/DevicePairingServiceTests.cs(176,9)`: do not use a `Where` clause to filter before calling `Assert.Single`. No other warnings were emitted. |
| Failed test identities | `Clinic.Tests.Engine.CorePushEngineTests.Payment_MissingRequiredCurrency_SkipsTheRow` at `tests/Clinic.Tests/Engine/CorePushEngineTests.cs:line 888`, `Assert.NotEmpty() Failure: Collection was empty`. Pre-existing ISSUE-001 / ISSUE-014. |
| Skipped test identities | `Clinic.Tests.Performance.SqlServerFirstSyncBenchmark.Measure_WideAppointmentsAndPackedRequests`, skipped because `CLINIC_SYNC_BENCHMARK_CONNECTION` was unset. Skip reason: `Set CLINIC_SYNC_BENCHMARK_CONNECTION to a disposable SQL Server connection string to run this benchmark.` |
| Audit command and findings | `pwsh` is not installed. Executed with Windows PowerShell from `backend-api`: `powershell -NoProfile -File ../.github/scripts/Invoke-NuGetVulnerabilityAudit.ps1 -Solution Clinic.slnx -OutputDirectory artifacts/audit`. Exit code 1, which is the script's advisory-present result. Findings: High `Microsoft.Bcl.Cryptography` 10.0.2, advisory `GHSA-jhxf-6qff-p2jg` (`https://github.com/advisories/GHSA-jhxf-6qff-p2jg`), reported for `src/Clinic.Api/Clinic.Api.csproj` and `tests/Clinic.Tests/Clinic.Tests.csproj`. Output: `backend-api/artifacts/audit/Clinic.json`. No other advisories were reported. This matches ISSUE-004 and is not a new cleanup failure. |
| SQL isolation decision | Isolation is not established. `PersonPhotoSqlServerWorkflowTests.SqlServerPhotoFactory` connects with `Server=localhost;Database=master;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=True`, then drops and recreates `Dentrooper360_Mobile_PhotoTest` on that same local server. The test connection is `Server=localhost;Database=Dentrooper360_Mobile_PhotoTest;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=True`. A dedicated local database name is not isolation. The factory has no opt-in guard and does not read `CLINIC_SYNC_SQL_INTEGRATION`, `CLINIC_SYNC_SQL_TEST_SERVER`, or `CLINIC_SYNC_BENCHMARK_CONNECTION`. Those three variables were unset. The machine has the default local instance `MSSQLSERVER` (`MSSQL17.MSSQLSERVER`) running; that is the developer default instance, not a confirmed isolated test SQL resource. Docker was not available. The destructive photo workflow test was not executed. |
| Exclusion filter used for later comparisons | `--filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"`. Later batches must apply this same filter and compare against the filtered B00 baseline. |

### B01 — Documentation alignment

| Field | Value |
| --- | --- |
| Status | completed |
| Files changed | `backend-api/src/Clinic.Api/Security/MODULE.md`; `backend-api/src/Clinic.Application/Security/MODULE.md`; `backend-api/src/Clinic.Application/Security/CUTOVER.md`; `backend-api/docs/maintenance/implementation-plan.md`. `backend-api/src/Clinic.Api/Auth/README.md` was reviewed and left unchanged because it still correctly states that authorize attributes live under `Security` and that the leftover folder must not receive new HTTP gates. No application source, tests, contracts, CI, or files outside `backend-api` were modified. |
| Verification commands and outcomes | Documentation review against current types and routes: `MobileSyncAuthorizeAttribute` gates `POST /api/sync/mobile/pull`, `POST /api/sync/mobile/push`, and `POST /api/sync/mobile/patient-photos` with a device JWT plus a live pairing (`PairedAt` set); `CoreSyncAuthorizeAttribute` gates the five Core sync POST routes with a core JWT; `CrmApiKeyAuthorizeAttribute` gates `GET /api/auth/verify-customer` with `X-Api-Key` or `X_API_KEY`; pairing validates the customer/product with CRM, stores a hashed device API key, and issues a device JWT. From `backend-api`: `dotnet build Clinic.slnx -c Debug` succeeded with exit code 0. The first incremental run reported 0 warnings because `Clinic.Tests` was already up to date. A follow-up `dotnet build Clinic.slnx -c Debug --no-incremental` succeeded with exit code 0, 1 warning, 0 errors, elapsed 00:00:13.06. Warning identity matches B00: `xUnit2031` at `tests/Clinic.Tests/Auth/DevicePairingServiceTests.cs(176,9)`. Git diff inspection showed only the three documentation files above plus this tracker. Tests were not required for B01. |
| Blockers | None |
| Deferred work | `.github/workflows/backend-api.yml` remains outside `backend-api` and was not edited. Its comments still say `CLINIC_SYNC_SQL_INTEGRATION`, `CLINIC_SYNC_SQL_TEST_SERVER`, and `CLINIC_SYNC_BENCHMARK_CONNECTION` stay unset so guarded SQL tests are skipped. `PersonPhotoSqlServerWorkflowTests` still does not read those variables, so the CI comment discrepancy remains inaccurate and is already recorded as ISSUE-008. `CUTOVER.md` still says the JWT always includes `role`, `sync_scope`, and `scope_version`; device and core session tokens do not carry those claims, while provider access-token generation still does. That remaining wording was left unchanged because B01 aligned password-storage text only. Application Security `MODULE.md` still states that WatermelonDB payload shapes stay in `Clinic.Sync`; B06 is the later update for Contracts ownership. B05 still owns the later Security layout update. |

### B02 — Formatting and source organization

| Field | Value |
| --- | --- |
| Status | completed |
| Files changed | Interface splits: added `src/Clinic.Sync/Core/Ack/Orchestration/ICoreAckSyncOrchestrator.cs`, `src/Clinic.Sync/Core/Pull/Orchestration/ICorePullSyncOrchestrator.cs`, `src/Clinic.Sync/Mobile/Pull/Orchestration/IMobilePullSyncOrchestrator.cs`, `src/Clinic.Sync/Mobile/Push/Orchestration/IMobilePushSyncOrchestrator.cs`; removed those interfaces from `CoreAckSyncOrchestrator.cs`, `CorePullSyncOrchestrator.cs`, `MobilePullSyncOrchestrator.cs`, and `MobilePushSyncOrchestrator.cs`. Left cohesive groups `ICoreAckRepositories.cs`, `IMobilePullSyncTableHandler.cs`, and `IMobilePushSyncTableHandler.cs` unchanged. Multi-type splits: replaced `src/Clinic.Infrastructure/Repositories/Sync/Core/Ack/CoreAckRepositories.cs` with `CoreAckOutboxRepository.cs` and `CoreAckLiveEntityRepository.cs`; added `src/Clinic.Application/Auth/Tokens/SessionRefreshStatus.cs` and left `SessionRefreshInspection.cs` with the inspection type; added `src/Clinic.Application/Security/Authorization/SyncAuthorizationStatus.cs` and left `SyncAuthorizationDecision.cs` with the decision type. Kept cohesive groups including `ProviderRoleDefaults.cs`. Formatting: removed redundant `using System;` / `using System.Collections.Generic;` from handwritten models `Appointment.cs`, `AppointmentType.cs`, `BloodType.cs`, `Currency.cs`, `Gender.cs`, `Location.cs`, `Patient.cs`, `Payment.cs`, `PaymentMethod.cs`, `PaymentType.cs`, `Person.cs`, `Provider.cs`, `ProviderClinicMembership.cs`, `Recall.cs`, `Service.cs`, `ServiceStatus.cs`, `Title.cs`, and from `Persistence/ClinicDbContext.cs`. Migrations were not edited. Removed decorative banner separator lines from the 16 clinical `*TableConfiguration` files and kept the section labels as normal comments. Removed redundant `public` from `ICorePushSyncTableHandler.ProcessAsync`. Did not rename `GuidValidator`. Test placement: moved `TimeHelperTests.cs`, `AuditHelperTests.cs`, `ColorHelperTests.cs`, `MobilePullChangeMergerTests.cs`, `MobilePullChangeClassifierTests.cs`, `MobilePullMigrationResolverTests.cs`, `MobilePatientPhotoPagePlannerTests.cs`, `UnixMillisecondsJsonConverterTests.cs`, and `MobilePullPatientRecordSerializationTests.cs` from `tests/Clinic.Tests/Contracts` to `tests/Clinic.Tests/Sync`, changing only namespaces to `Clinic.Tests.Sync`. HTTP contract tests, including `PersonPhotoSqlServerWorkflowTests.cs`, remain in `Contracts`. Tracker: `backend-api/docs/maintenance/implementation-plan.md`. Existing B01 documentation edits were preserved. |
| Verification commands and outcomes | Diff inspection found only the B02 organization/formatting changes plus preserved B01 documentation edits. From `backend-api`: `dotnet build Clinic.slnx -c Debug` succeeded with exit code 0, 1 warning, 0 errors, elapsed 00:00:27.90. `dotnet build Clinic.slnx -c Release` succeeded with exit code 0, 1 warning, 0 errors, elapsed 00:00:11.32. Warning identity matches B00: `xUnit2031` at `tests/Clinic.Tests/Auth/DevicePairingServiceTests.cs(176,9)`. `dotnet test tests/Clinic.Tests/Clinic.Tests.csproj -c Debug --nologo --filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"` exited 1 with Total 346, Passed 344, Failed 1, Skipped 1, duration 8 s. Failed identity remains `Clinic.Tests.Engine.CorePushEngineTests.Payment_MissingRequiredCurrency_SkipsTheRow` (`Assert.NotEmpty()` at line 888). Skipped identity remains `Clinic.Tests.Performance.SqlServerFirstSyncBenchmark.Measure_WideAppointmentsAndPackedRequests`. Counts and identities match the filtered B00 baseline. `PersonPhotoSqlServerWorkflowTests` was not executed. No regressions from this batch were found, so no corrective edits were required. |
| Blockers | None |
| Deferred work | `PersonPhotoSqlServerWorkflowTests` remains excluded until an isolated test SQL resource is confirmed. ISSUE-001 / ISSUE-014 payment-test failure remains deferred and was not treated as a cleanup regression. Cohesive multi-type files listed in B02.2 were left together as specified. |

### B03 — Encapsulation and safe type sealing

| Field | Value |
| --- | --- |
| Status | completed |
| Files changed | `src/Clinic.Api/Controllers/SyncController.cs` (eleven `public readonly` dependency fields changed to `private readonly`; class sealed; field names and constructor capture unchanged); `src/Clinic.Api/Controllers/AuthController.cs` (sealed); `src/Clinic.Api/Security/MobileSyncAuthorizeAttribute.cs` (sealed); `src/Clinic.Sync/Core/Push/Context/CorePushSyncContextResults.cs` (sealed); sealed the 18 unsealed clinical configuration classes in `src/Clinic.Infrastructure/Persistence/Configurations/`: `AppointmentTableConfiguration.cs`, `AppointmentTypeTableConfiguration.cs`, `BloodTypeTableConfiguration.cs`, `CurrencyTableConfiguration.cs`, `CustomerDefaultCurrencyTableConfiguration.cs`, `GenderTableConfiguration.cs`, `LocationTableConfiguration.cs`, `PatientTableConfiguration.cs`, `PaymentMethodTableConfiguration.cs`, `PaymentTableConfiguration.cs`, `PaymentTypeTableConfiguration.cs`, `PersonTableConfiguration.cs`, `ProviderTableConfiguration.cs`, `ProviderWorkingHoursTableConfiguration.cs`, `RecallTableConfiguration.cs`, `ServiceStatusTableConfiguration.cs`, `ServiceTableConfiguration.cs`, `TitleTableConfiguration.cs`. Tracker: `backend-api/docs/maintenance/implementation-plan.md`. Left unsealed as specified: `AuthSessionResponse`, `Program`, `ClinicDbContext`, partial EF models, abstract handler bases, `CorePushWebApplicationFactory`, and migrations. Existing B01 documentation edits and B02 organization/formatting edits were preserved. |
| Verification commands and outcomes | Pre-change checks: repository search found the eleven `SyncController` fields only in that controller and in documentation; tests do not reference `SyncController`, `AuthController`, or those field names. `Clinic.Api` and `Clinic.Infrastructure` grant `InternalsVisibleTo` to `Clinic.Tests`, which does not expose private members and does not currently read these fields. Inheritance: no type inherits `AuthController`, `SyncController`, `MobileSyncAuthorizeAttribute`, `CorePushSyncContextResults`, or any of the 18 clinical `*TableConfiguration` classes. `LoginResponse`, `RefreshResponse`, and `SwitchClinicResponse` inherit `AuthSessionResponse`, so that public contract base remains unsealed. `RateLimitWebApplicationFactory` inherits `CorePushWebApplicationFactory`, so the factory remains unsealed. `Program` remains `public partial class Program` for `WebApplicationFactory<Program>`. `ClinicDbContext` remains a partial ORM type. Partial EF models remain unsealed ORM types. Abstract bases `CorePushSyncTableHandlerBase`, `CorePullSyncTableHandlerBase`, `MobilePushSyncTableHandlerBase`, and `MobilePullSyncTableHandlerBase` remain abstract and unsealed. Consumers: controllers are MVC-activated; `MobileSyncAuthorizeAttribute` is applied only as `[MobileSyncAuthorize]` on three `SyncController` actions and is not inherited; sibling attributes `CoreSyncAuthorizeAttribute` and `CrmApiKeyAuthorizeAttribute` are already sealed. `CorePushSyncContextResults` is constructed with `new()` on `CorePushSyncContext`, `CorePullSyncContext`, `CoreAckSyncContext`, and `CoreFirstSyncSyncContext`. Clinical configurations are applied by `ClinicDbContext.OnModelCreating` via `modelBuilder.ApplyConfiguration(new ...TableConfiguration())`; already-sealed configurations such as `RoleTableConfiguration` use the same pattern. Reflection: no `ApplyConfigurationsFromAssembly`, no `GetFields`/`GetField`/`BindingFlags` usage against these types, no `Activator.CreateInstance` of the sealed types, and no Moq/NSubstitute/Castle mocks of these concrete types. Test reflection is limited to unrelated retry-provider `GetType()` comparisons. Serializer: none of the sealed types are wire contracts; there is no `JsonSerializerContext`/`JsonSerializable` source generation; `AuthSessionResponse` remains the JSON contract base and was not sealed. `mobile-app` has no CLR references to these types. `sync-service` mentions `SyncController` and `AuthController` only in assessment documentation. Diff inspection found only the intended visibility and `sealed` edits in this batch, plus preserved B01/B02 work. From `backend-api`: `dotnet build Clinic.slnx -c Debug` succeeded with exit code 0, 1 warning, 0 errors, elapsed 00:00:11.66. `dotnet build Clinic.slnx -c Release` succeeded with exit code 0, 1 warning, 0 errors, elapsed 00:00:11.13. Warning identity matches B00: `xUnit2031` at `tests/Clinic.Tests/Auth/DevicePairingServiceTests.cs(176,9)`. `dotnet test tests/Clinic.Tests/Clinic.Tests.csproj -c Debug --nologo --filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"` exited 1 with Total 346, Passed 344, Failed 1, Skipped 1, duration 7 s. Failed identity remains `Clinic.Tests.Engine.CorePushEngineTests.Payment_MissingRequiredCurrency_SkipsTheRow` (`Assert.NotEmpty()` at line 888). Skipped identity remains `Clinic.Tests.Performance.SqlServerFirstSyncBenchmark.Measure_WideAppointmentsAndPackedRequests`. Counts and identities match the filtered B00 baseline. `PersonPhotoSqlServerWorkflowTests` was not executed. No regressions from this batch were found, so no corrective edits were required. |
| Blockers | None |
| Deferred work | `PersonPhotoSqlServerWorkflowTests` remains excluded until an isolated test SQL resource is confirmed. ISSUE-001 / ISSUE-014 payment-test failure remains deferred and was not treated as a cleanup regression. Types excluded from sealing by B03.2 remain unsealed. |

### B04 — First-sync naming standardization

| Field | Value |
| --- | --- |
| Status | completed |
| Files changed | Renamed `src/Clinic.Sync/Core/FirstSync/Context/CoreFirstSyncSyncContext.cs` to `CoreFirstSyncContext.cs` and the type `CoreFirstSyncSyncContext` to `CoreFirstSyncContext`. Renamed `src/Clinic.Sync/Core/FirstSync/Orchestration/CoreFirstSyncSyncOrchestrator.cs` to `CoreFirstSyncOrchestrator.cs` and the type `CoreFirstSyncSyncOrchestrator` to `CoreFirstSyncOrchestrator`. Renamed `src/Clinic.Sync/Core/FirstSync/Orchestration/ICoreFirstSyncSyncOrchestrator.cs` to `ICoreFirstSyncOrchestrator.cs` and the interface `ICoreFirstSyncSyncOrchestrator` to `ICoreFirstSyncOrchestrator`. Updated DI registration in `src/Clinic.Sync/Core/FirstSync/CoreFirstSyncDependencyInjection.cs` from `AddScoped<ICoreFirstSyncSyncOrchestrator, CoreFirstSyncSyncOrchestrator>()` to `AddScoped<ICoreFirstSyncOrchestrator, CoreFirstSyncOrchestrator>()`, preserving scoped lifetime. Updated constructor injection, field type, and context construction in `src/Clinic.Sync/Common/Services/CoreSyncService.cs`. Tracker: `backend-api/docs/maintenance/implementation-plan.md`. No test files referenced the old CLR names. Similarly named `sync-service` types were not renamed. Existing B01 documentation edits, B02 organization/formatting edits, and B03 encapsulation/sealing edits were preserved. Historical assessment text, B00 inventory wording, B03 verification wording, and the coding-standards example that cites the old names were left unchanged. |
| Verification commands and outcomes | Pre-change checks: repository search found the old names in backend source only at the three declarations, `CoreFirstSyncDependencyInjection.cs`, and `CoreSyncService.cs`. No `nameof` or `typeof` usage referenced these types. No string literals contained the old names. Tests do not reference the CLR type names; first-sync coverage goes through HTTP contract tests such as `CoreFirstSyncApiContractTests`. Reflection/DI: first-sync orchestration is registered explicitly as a scoped service; `AddSyncInfrastructure` calls `AddCoreFirstSyncInfrastructure()`. Core push registry scanning (`GetTypes`, `typeof`, `MakeGenericType`) does not discover first-sync types. No `ILogger<CoreFirstSyncSyncOrchestrator>` usage, no mocks of these types, and no serializer attributes on the internal context. `mobile-app` has no CLR references to these types. `sync-service` keeps its own `CoreFirstSyncSyncOrchestrator` and `ICoreFirstSyncSyncOrchestrator` types, which remain unchanged. Diff inspection found only the intended type and file-name edits in this batch, plus preserved B01/B02/B03 work. From `backend-api`: `dotnet build Clinic.slnx -c Debug` succeeded with exit code 0, 1 warning, 0 errors, elapsed 00:00:10.39. `dotnet build Clinic.slnx -c Release` succeeded with exit code 0, 1 warning, 0 errors, elapsed 00:00:09.30. Warning identity matches B00: `xUnit2031` at `tests/Clinic.Tests/Auth/DevicePairingServiceTests.cs(176,9)`. `dotnet test tests/Clinic.Tests/Clinic.Tests.csproj -c Debug --nologo --filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"` exited 1 with Total 346, Passed 344, Failed 1, Skipped 1, duration 8 s. Failed identity remains `Clinic.Tests.Engine.CorePushEngineTests.Payment_MissingRequiredCurrency_SkipsTheRow` (`Assert.NotEmpty()` at line 888). Skipped identity remains `Clinic.Tests.Performance.SqlServerFirstSyncBenchmark.Measure_WideAppointmentsAndPackedRequests`. Counts and identities match the filtered B00 baseline. `PersonPhotoSqlServerWorkflowTests` was not executed. Post-change `rg` of `*.cs` under `backend-api` found no remaining old names. Remaining documentation hits are historical assessment text, B00/B03 tracker records, the B04 rename mapping, and the coding-standards example. No regressions from this batch were found, so no corrective edits were required. |
| Blockers | None |
| Deferred work | `PersonPhotoSqlServerWorkflowTests` remains excluded until an isolated test SQL resource is confirmed. ISSUE-001 / ISSUE-014 payment-test failure remains deferred and was not treated as a cleanup regression. Historical assessment and plan inventory text that still names the pre-rename types was left unchanged. |

### B05 — Application Security module consolidation

| Field | Value |
| --- | --- |
| Status | completed |
| Files changed | See the file-level map and consumer list below. Prior B01–B04 work was preserved. Infrastructure implementations remained in `src/Clinic.Infrastructure`. `Normalization/StringNormalizer.cs`, `Validation/GuidValidator.cs`, `Security/DependencyInjection.cs`, `Security/SecurityClaimTypes.cs`, existing Audit/Authorization/Crypto types, Clinics/Pairing/Sessions ports, and the `Clinic.Application.Auth` `AddApplicationAuth` shim stayed in place. Empty `Auth` folders were removed except `Auth/DependencyInjection.cs`. `Security/MODULE.md` now describes the consolidated layout. Tracker: `backend-api/docs/maintenance/implementation-plan.md`. |
| Verification commands and outcomes | Diff inspection found namespace, using, file-location, and MODULE.md updates only; moved type bodies matched pre-move content aside from namespaces and required usings. DI registrations, lifetimes, `TryAddSingleton` audit fallback, AuthService factories, option section names, defaults, and validation messages were unchanged except for namespace/using updates. Host order remains `AddApplicationSecurity`, then Infrastructure, then the HTTP audit decorator. `AuthUserMapper` remains `internal`. From `backend-api`: Debug build after options/crypto succeeded (exit 0, 1 warning, 0 errors). Debug build after tokens succeeded after removing a leftover `Clinic.Application.Auth.Security` using (exit 0, 1 warning, 0 errors). Debug build after authentication/sessions succeeded (exit 0, 1 warning, 0 errors). Debug build after pairing/clinics succeeded (exit 0, 1 warning, 0 errors). Debug build after using updates and empty-folder cleanup succeeded. `dotnet build Clinic.slnx -c Debug` succeeded with exit code 0. The incremental run reported 0 warnings because tests were already up to date. `dotnet build Clinic.slnx -c Debug --no-incremental` succeeded with exit code 0, 1 warning, 0 errors, elapsed 00:00:12.48. `dotnet build Clinic.slnx -c Release` succeeded with exit code 0, 1 warning, 0 errors, elapsed 00:00:12.50. Warning identity remains `xUnit2031` in `tests/Clinic.Tests/Auth/DevicePairingServiceTests.cs`; the line moved from `(176,9)` to `(174,9)` because using updates shortened that file's using block. `dotnet test tests/Clinic.Tests/Clinic.Tests.csproj -c Debug --nologo --filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"` exited 1 with Total 346, Passed 344, Failed 1, Skipped 1, duration 10 s. Failed identity remains `Clinic.Tests.Engine.CorePushEngineTests.Payment_MissingRequiredCurrency_SkipsTheRow` (`Assert.NotEmpty()` at line 888). Skipped identity remains `Clinic.Tests.Performance.SqlServerFirstSyncBenchmark.Measure_WideAppointmentsAndPackedRequests`. Counts and identities match the filtered B00 baseline. `PersonPhotoSqlServerWorkflowTests` was not executed. No regressions from this batch were found, so no corrective behavior edits were required. |
| Blockers | None |
| Deferred work | `PersonPhotoSqlServerWorkflowTests` remains excluded until an isolated test SQL resource is confirmed. ISSUE-001 / ISSUE-014 payment-test failure remains deferred and was not treated as a cleanup regression. Public `AddApplicationAuth` remains as the compatibility shim. |

B05 file-level map applied (namespaces follow destination folders):

| Source | Destination | Namespace |
| --- | --- | --- |
| `Auth/Options/JwtOptions.cs` | `Security/Options/JwtOptions.cs` | `Clinic.Application.Security.Options` |
| `Auth/Options/CrmOptions.cs` | `Security/Options/CrmOptions.cs` | `Clinic.Application.Security.Options` |
| `Auth/Security/ApiKeyHasher.cs` | `Security/Crypto/ApiKeyHasher.cs` | `Clinic.Application.Security.Crypto` |
| `Auth/Security/CoreJwtKeyDeriver.cs` | `Security/Crypto/CoreJwtKeyDeriver.cs` | `Clinic.Application.Security.Crypto` |
| `Auth/Security/SharedSecretComparer.cs` | `Security/Crypto/SharedSecretComparer.cs` | `Clinic.Application.Security.Crypto` |
| `Auth/Security/RefreshTokenGenerator.cs` | `Security/Tokens/RefreshTokenGenerator.cs` | `Clinic.Application.Security.Tokens` |
| `Auth/Helpers/MobileSyncScopeMapper.cs` | `Security/MobileSyncScopeMapper.cs` | `Clinic.Application.Security` |
| `Auth/Tokens/IJwtTokenService.cs` | `Security/Tokens/IJwtTokenService.cs` | `Clinic.Application.Security.Tokens` |
| `Auth/Tokens/JwtTokenService.cs` | `Security/Tokens/JwtTokenService.cs` | `Clinic.Application.Security.Tokens` |
| `Auth/Tokens/IRefreshTokenService.cs` | `Security/Tokens/IRefreshTokenService.cs` | `Clinic.Application.Security.Tokens` |
| `Auth/Tokens/RefreshTokenService.cs` | `Security/Tokens/RefreshTokenService.cs` | `Clinic.Application.Security.Tokens` |
| `Auth/Tokens/ISessionRefreshTokenService.cs` | `Security/Tokens/ISessionRefreshTokenService.cs` | `Clinic.Application.Security.Tokens` |
| `Auth/Tokens/SessionRefreshTokenService.cs` | `Security/Tokens/SessionRefreshTokenService.cs` | `Clinic.Application.Security.Tokens` |
| `Auth/Tokens/IssuedRefreshToken.cs` | `Security/Tokens/IssuedRefreshToken.cs` | `Clinic.Application.Security.Tokens` |
| `Auth/Tokens/IssuedSessionRefreshRecorder.cs` | `Security/Tokens/IssuedSessionRefreshRecorder.cs` | `Clinic.Application.Security.Tokens` |
| `Auth/Tokens/DeviceSessionTokens.cs` | `Security/Tokens/DeviceSessionTokens.cs` | `Clinic.Application.Security.Tokens` |
| `Auth/Tokens/CoreSessionTokens.cs` | `Security/Tokens/CoreSessionTokens.cs` | `Clinic.Application.Security.Tokens` |
| `Auth/Tokens/AccessTokenContext.cs` | `Security/Tokens/AccessTokenContext.cs` | `Clinic.Application.Security.Tokens` |
| `Auth/Tokens/AccessTokenResult.cs` | `Security/Tokens/AccessTokenResult.cs` | `Clinic.Application.Security.Tokens` |
| `Auth/Tokens/SessionRefreshIdentity.cs` | `Security/Tokens/SessionRefreshIdentity.cs` | `Clinic.Application.Security.Tokens` |
| `Auth/Tokens/SessionRefreshStatus.cs` | `Security/Tokens/SessionRefreshStatus.cs` | `Clinic.Application.Security.Tokens` |
| `Auth/Tokens/SessionRefreshInspection.cs` | `Security/Tokens/SessionRefreshInspection.cs` | `Clinic.Application.Security.Tokens` |
| `Auth/Abstractions/RefreshTokenRecord.cs` | `Security/Tokens/RefreshTokenRecord.cs` | `Clinic.Application.Security.Tokens` |
| `Auth/Abstractions/IRefreshTokenRepository.cs` | `Security/Tokens/IRefreshTokenRepository.cs` | `Clinic.Application.Security.Tokens` |
| `Auth/Abstractions/SessionRefreshTokenRecord.cs` | `Security/Tokens/SessionRefreshTokenRecord.cs` | `Clinic.Application.Security.Tokens` |
| `Auth/Abstractions/ISessionRefreshTokenRepository.cs` | `Security/Tokens/ISessionRefreshTokenRepository.cs` | `Clinic.Application.Security.Tokens` |
| `Auth/AuthLockoutDefaults.cs` | `Security/Authentication/AuthLockoutDefaults.cs` | `Clinic.Application.Security.Authentication` |
| `Auth/Abstractions/AuthProviderRecord.cs` | `Security/Authentication/AuthProviderRecord.cs` | `Clinic.Application.Security.Authentication` |
| `Auth/Abstractions/IAuthProviderRepository.cs` | `Security/Authentication/IAuthProviderRepository.cs` | `Clinic.Application.Security.Authentication` |
| `Auth/Abstractions/ICustomerDefaultCurrencyRepository.cs` | `Security/Authentication/ICustomerDefaultCurrencyRepository.cs` | `Clinic.Application.Security.Authentication` |
| `Auth/Helpers/PersonFullNameComposer.cs` | `Security/Authentication/PersonFullNameComposer.cs` | `Clinic.Application.Security.Authentication` |
| `Auth/Crm/ICrmCustomerValidationClient.cs` | `Security/Authentication/ICrmCustomerValidationClient.cs` | `Clinic.Application.Security.Authentication` |
| `Auth/Crm/CrmCustomerValidationResult.cs` | `Security/Authentication/CrmCustomerValidationResult.cs` | `Clinic.Application.Security.Authentication` |
| `Auth/Validation/LoginRequestValidator.cs` | `Security/Authentication/LoginRequestValidator.cs` | `Clinic.Application.Security.Authentication` |
| `Auth/Validation/VerifyCustomerRequestValidator.cs` | `Security/Authentication/VerifyCustomerRequestValidator.cs` | `Clinic.Application.Security.Authentication` |
| `Auth/Services/AuthService.cs` | `Security/Sessions/AuthService.cs` | `Clinic.Application.Security.Sessions` |
| `Auth/Services/AuthUserMapper.cs` | `Security/Sessions/AuthUserMapper.cs` | `Clinic.Application.Security.Sessions` |
| `Auth/Services/CoreCustomerAuthService.cs` | `Security/Sessions/CoreCustomerAuthService.cs` | `Clinic.Application.Security.Sessions` |
| `Auth/Validation/RefreshRequestValidator.cs` | `Security/Sessions/RefreshRequestValidator.cs` | `Clinic.Application.Security.Sessions` |
| `Auth/Validation/LogoutRequestValidator.cs` | `Security/Sessions/LogoutRequestValidator.cs` | `Clinic.Application.Security.Sessions` |
| `Auth/Services/DevicePairingService.cs` | `Security/Pairing/DevicePairingService.cs` | `Clinic.Application.Security.Pairing` |
| `Auth/DevicePairingDefaults.cs` | `Security/Pairing/DevicePairingDefaults.cs` | `Clinic.Application.Security.Pairing` |
| `Auth/Abstractions/DevicePairingRecord.cs` | `Security/Pairing/DevicePairingRecord.cs` | `Clinic.Application.Security.Pairing` |
| `Auth/Abstractions/IDevicePairingRepository.cs` | `Security/Pairing/IDevicePairingRepository.cs` | `Clinic.Application.Security.Pairing` |
| `Auth/Validation/PairRequestValidator.cs` | `Security/Pairing/PairRequestValidator.cs` | `Clinic.Application.Security.Pairing` |
| `Auth/Abstractions/ProviderClinicMembershipRecord.cs` | `Security/Clinics/ProviderClinicMembershipRecord.cs` | `Clinic.Application.Security.Clinics` |
| `Auth/Abstractions/IProviderClinicMembershipRepository.cs` | `Security/Clinics/IProviderClinicMembershipRepository.cs` | `Clinic.Application.Security.Clinics` |
| `Auth/Validation/SwitchClinicRequestValidator.cs` | `Security/Clinics/SwitchClinicRequestValidator.cs` | `Clinic.Application.Security.Clinics` |
| `Auth/Validation/UnpairClinicRequestValidator.cs` | `Security/Clinics/UnpairClinicRequestValidator.cs` | `Clinic.Application.Security.Clinics` |

Using updates after the moves: `Security/DependencyInjection.cs`; `Api/Program.cs`; `Api/Security/CrmApiKeyAuthorizeAttribute.cs`; `Api/Security/MobileSyncAuthorizeAttribute.cs`; `Infrastructure/DependencyInjection.cs`; `Infrastructure/Crm/CrmCustomerValidationClient.cs`; Infrastructure Auth repositories `AuthProviderRepository.cs`, `CustomerDefaultCurrencyRepository.cs`, `DevicePairingRepository.cs`, `ProviderClinicMembershipRepository.cs`, `RefreshTokenRepository.cs`, `SessionRefreshTokenRepository.cs`; `Sync/Common/Services/MobileSyncService.cs`; tests `AuthServiceTests.cs`, `CoreCustomerAuthServiceTests.cs` (including fully qualified `AuthProviderRecord`), `DevicePairingServiceTests.cs`, `JwtTokenServiceTests.cs`, `NoOpSessionRefreshTokenService.cs`, `PersonFullNameComposerTests.cs`, `RefreshTokenGeneratorTests.cs`, `RefreshTokenServiceTests.cs`, `SessionRefreshTokenServiceTests.cs`, `DevicePairingApiContractTests.cs`, `VerifyCustomerApiContractTests.cs`, `PersonPhotoSqlServerWorkflowTests.cs`, `AuthTestSeed.cs` (including fully qualified `ApiKeyHasher`), `CorePushHttp.cs`, `CorePushWebApplicationFactory.cs`, `CrmCustomerValidationClientTests.cs`, `FakeCrmCustomerValidationClient.cs`, `TestJwt.cs`.

### B06 — Public transport contract relocation

| Field | Value |
| --- | --- |
| Status | completed |
| Files changed | Direct `Clinic.Contracts` project references added to `src/Clinic.Sync/Clinic.Sync.csproj`, `src/Clinic.Infrastructure/Clinic.Infrastructure.csproj`, and `tests/Clinic.Tests/Clinic.Tests.csproj`. `Clinic.Api` already referenced Contracts. `Clinic.Contracts.csproj` was not given packages or project references. Moved 52 transport files from `Clinic.Sync` into `src/Clinic.Contracts/Sync/` (listed below). Original Sync copies were deleted. Empty `src/Clinic.Sync/Mobile/Pull/Records` was removed. Consumer usings and generic arguments were updated in Api, Sync, Infrastructure, and Tests. `CoreAckSyncOrchestrator.cs` changed `Records.CoreAckIssue` to `CoreAckIssue` after `Clinic.Sync.Core.Ack.Records` no longer contained that type. `src/Clinic.Application/Security/MODULE.md` now states that public WatermelonDB payload shapes are owned by `Clinic.Contracts`. Tracker: `backend-api/docs/maintenance/implementation-plan.md`. Prior B01–B05 work was preserved. |
| Verification commands and outcomes | Diff inspection found file moves, destination-folder namespaces, required usings, project-reference additions, and the MODULE.md ownership sentence. Moved type bodies matched HEAD originals aside from namespaces and required usings; CLR names, JSON attributes, `[JsonIgnore]` members, and defaults were unchanged. `MobilePullPatientRecord.IncludeProfilePhoto` remains `[JsonIgnore]` with default `true`. `CorePushCustomerDefaultCurrencyPayload.CoreId` remains `[JsonIgnore]`. Person-photo, mobile-migration, and mobile-photo cohesive groups stayed together. Push records remain separate types from pull records. Person, patient, and appointment payloads are reused; no pull copies were created. `Clinic.Contracts` source has no Api, Application, Infrastructure, Sync, or Domain references. The built Contracts assembly references only `System.Runtime`, `System.Text.Json`, and `System.Collections`. After each family, Debug build succeeded. Family 1 filtered tests matched the B00 identities. Later families ran targeted contract/engine filters that passed except the known payment failure when CorePush tests were included. After all families, from `backend-api`: `dotnet build Clinic.slnx -c Debug` succeeded with exit code 0. The incremental run reported 0 warnings because tests were already up to date. `dotnet build Clinic.slnx -c Debug --no-incremental` succeeded with exit code 0, 1 warning, 0 errors, elapsed 00:00:17.41. `dotnet build Clinic.slnx -c Release` succeeded with exit code 0, 1 warning, 0 errors, elapsed 00:00:13.90. Warning identity remains `xUnit2031` at `tests/Clinic.Tests/Auth/DevicePairingServiceTests.cs(174,9)`. `dotnet test tests/Clinic.Tests/Clinic.Tests.csproj -c Debug --nologo --filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"` exited 1 with Total 346, Passed 344, Failed 1, Skipped 1, duration 11 s. Failed identity remains `Clinic.Tests.Engine.CorePushEngineTests.Payment_MissingRequiredCurrency_SkipsTheRow` (`Assert.NotEmpty()` at line 888). Skipped identity remains `Clinic.Tests.Performance.SqlServerFirstSyncBenchmark.Measure_WideAppointmentsAndPackedRequests`. Counts and identities match the filtered B00 baseline. `PersonPhotoSqlServerWorkflowTests` was not executed. No regressions from this batch were found, so no corrective behavior edits were required. |
| Blockers | None |
| Deferred work | No B06 family was deferred. `PersonPhotoSqlServerWorkflowTests` remains excluded until an isolated test SQL resource is confirmed. ISSUE-001 / ISSUE-014 payment-test failure remains deferred and was not treated as a cleanup regression. OpenAPI schema comparison used the host default: `AddOpenApi()` has no `CreateSchemaReferenceId` override, and ASP.NET Core 9 default schema IDs use `type.Name` without namespaces, so destination-folder namespaces were applied. |

B06 working note — inventory and pre-move wire evidence (2026-12-13):

OpenAPI: `Clinic.Api` calls `AddOpenApi()` with no `CreateSchemaReferenceId` override. ASP.NET Core 9 default schema IDs use `type.Name` (generic types become `TypeNameOfArgNames`) and do not include namespaces. Namespaces will therefore match destination folders.

Consumers: `mobile-app` and `sync-service` have no `Clinic.Sync` or `Clinic.Contracts` CLR references; they consume JSON. No `AssemblyQualifiedName` or `Type.GetType` usage of these transport types. Auth filters match request CLR types by pattern (`is CorePushRequestPayload`, etc.). Registry discovery uses `typeof(CorePush*Payload)`. Generic DI keys are `IValidator<T>`, `ICorePullSyncTableRepository<T>`, `IMobilePullSyncTableRepository<T>`, and `IMobilePushSyncTableRepository<T>`.

Classification:
- Move / shared transport: `SyncTableChanges`, `ICorePushSyncTablePayload`, Core push request/response and 18 table payloads, Core pull request/response, Core ack request/response/`CoreAckCreatedIdentity`/`CoreAckIssue`, Core first-sync request/response, Core person-photo batch/item/response, Mobile pull request/migration/response/records, Mobile push request/records, Mobile photo request/response/record.
- Retain in Sync: validators, `CorePushSyncOperationRecord`, `*SyncEntity` types, contexts, registries, repository ports, `SyncChangeCounter`, Unix-millisecond converters, `MobileSyncJsonSerializerOptions`, `TimeHelper`, `CorePullOutboxItem`, `MobilePushSyncOutboxEntry`, `MobilePullTableChange<TRecord>`, handlers, orchestrators.
- Host JSON: `AddControllers()` default camelCase applies where `[JsonPropertyName]` is absent. Nested Core table payloads are deserialized with case-insensitive options and explicit snake_case names.

Family 1 pre-move evidence:
- `SyncTableChanges` (`Clinic.Sync.Common.Records`): no JSON attributes; properties `Created`, `Updated`, `Deleted` as `List<JsonElement>` default `[]`. Host/camelCase or nested serializer names therefore remain `created`/`updated`/`deleted` unless a surrounding serializer policy applies. Used by Core push/pull and Mobile push/pull change maps.
- `ICorePushSyncTablePayload` (`Clinic.Sync.Core.Push.Abstraction`): transport abstraction with `CoreId`, `CreatedAt`, `UpdatedAt`, `DeletedAt`; no JSON attributes. Must move with the payloads.
- Contract-test evidence: HTTP contract tests assert JSON property names and status/error codes, not CLR namespaces. `MobilePullPatientRecordSerializationTests` covers pull JSON names.

Family 2 pre-move evidence:
- `CorePushRequestPayload`: `[JsonPropertyName]` `customer_id`, `batch_id`, `changes`; all nullable; `Changes` is `Dictionary<string, SyncTableChanges>?`.
- `CorePushResponsePayload`: no JSON attributes, so host camelCase (`customerId`, `batchId`, `syncTimestamp`, `createdCount`, `updatedCount`, `deletedCount`, `errors`, `warnings`). Defaults: `Errors`/`Warnings` = `[]`.
- 18 table payloads implement `ICorePushSyncTablePayload`, are `sealed`, and use snake_case `[JsonPropertyName]` values matching property meaning (`core_id`, `created_at`, `updated_at`, `deleted_at`, plus table fields). Defaults are CLR defaults (`null` for nullable refs/values, `false` for `ProfilePhotoSpecified`).
- `CorePushCustomerDefaultCurrencyPayload.CoreId` is `[JsonIgnore]`.
- Person/patient/appointment payloads are reused by first-sync and Core pull; no pull copies exist.
- Contract-test evidence: `CorePushApiContractTests`, engine tests under `Clinic.Tests.Engine`.

Family 3 pre-move evidence:
- `CorePullRequestPayload`: `customer_id`, `tables`, `limit`; nullable.
- `CorePullResponsePayload`: no JSON attributes (host camelCase). Defaults: `Changes` = `[]`, `Errors`/`Warnings` = `[]`.
- Contract-test evidence: `CorePullAckApiContractTests`.

Family 4 pre-move evidence:
- `CoreAckRequestPayload`: `customer_id`, `batch_id`, `created`, `errors`, `conflicts`.
- `CoreAckCreatedIdentity`: `table`, `mobile_id`, `core_id`.
- `CoreAckIssue`: `table`, `mobile_id`, `core_id`, `code`, `message`, `core_payload` (`JsonElement?`).
- `CoreAckResponsePayload`: no JSON attributes (host camelCase). Defaults: `Errors`/`Warnings` = `[]`.
- Contract-test evidence: `CorePullAckApiContractTests`.

Family 5 pre-move evidence:
- `CoreFirstSyncRequestPayload`: `customer_id`, `batch_id`, `changes` as `Dictionary<string, List<JsonElement>>?`.
- `CoreFirstSyncResponsePayload`: no JSON attributes (host camelCase). Defaults: `Errors`/`Warnings` = `[]`.
- Contract-test evidence: `CoreFirstSyncApiContractTests`.

Family 6 pre-move evidence:
- Cohesive group in `PersonPhotoBatchPayload.cs`: `PersonPhotoBatchPayload` (`customer_id`, `batch_id`, `photos` default `[]`), `PersonPhotoPayload` (`core_id`, `profile_photo`, `source_updated_at`), `PersonPhotoBatchResponsePayload` (no JSON attributes, host camelCase; `Errors` default `[]`).
- Contract-test evidence: `PersonPhotoApiContractTests`. `PersonPhotoSqlServerWorkflowTests` remains excluded.

Family 7 pre-move evidence:
- `MobilePullRequestPayload`: `customer_id`, `last_pulled_at`, `schema_version`, `migration` (`JsonElement?`), `sync_scope`, `limit`, `patient_after_id`, `include_profile_photos`.
- `MobilePullMigrationPayload`: `from` default `0`, `tables` default `[]`, `columns` default `[]`. `MobilePullMigrationColumnPayload`: `table`, `columns` default `[]`. Kept as a cohesive group.
- `MobilePullResponsePayload`: no JSON attributes; Mobile serializer uses snake_case policy. Defaults: `Changes` = `[]`, `AppliedSyncScope` = `"full_clinic"`, `ScopeVersion` = `1`.
- Pull records use snake_case `[JsonPropertyName]`. `MobilePullPatientRecord.IncludeProfilePhoto` is `[JsonIgnore]` with default `true`.
- Contract-test evidence: `MobileSyncApiContractTests`, `MobilePullPatientRecordSerializationTests`, `MobilePullChangeMergerTests`.

Family 8 pre-move evidence:
- `MobilePushRequestPayload`: `customer_id`, `last_pulled_at`, `changes`.
- Push records are separate types from pull records and use snake_case `[JsonPropertyName]`.
- Contract-test evidence: `MobileSyncApiContractTests`.

Family 9 pre-move evidence:
- Cohesive group in `MobilePatientPhotoPayloads.cs`: request (`customer_id`, `limit`, `after_patient_id`, `updated_after`); response/record have no JSON attributes and serialize with host camelCase (`photos`, `hasMore`, `nextPatientId`, `updatedAfter`, `id`, `profilePhoto`). Response `Photos` default `[]`.
- Contract-test evidence: `MobilePatientPhotoEndpointTests`, `MobileSyncApiContractTests`.

B06 moved files (namespaces match destination folders):

| Destination | Namespace |
| --- | --- |
| `src/Clinic.Contracts/Sync/Common/SyncTableChanges.cs` | `Clinic.Contracts.Sync.Common` |
| `src/Clinic.Contracts/Sync/Core/Push/ICorePushSyncTablePayload.cs` | `Clinic.Contracts.Sync.Core.Push` |
| `src/Clinic.Contracts/Sync/Core/Push/CorePushRequestPayload.cs` | `Clinic.Contracts.Sync.Core.Push` |
| `src/Clinic.Contracts/Sync/Core/Push/CorePushResponsePayload.cs` | `Clinic.Contracts.Sync.Core.Push` |
| `src/Clinic.Contracts/Sync/Core/Push/{Appointments,AppointmentTypes,BloodTypes,Currencies,CustomerDefaultCurrencies,Genders,Locations,Patients,PaymentMethods,Payments,PaymentTypes,Persons,Providers,ProviderWorkingHours,Recalls,Services,ServiceStatuses,Titles}/CorePush*Payload.cs` | `Clinic.Contracts.Sync.Core.Push.{Table}` |
| `src/Clinic.Contracts/Sync/Core/Pull/CorePullRequestPayload.cs` | `Clinic.Contracts.Sync.Core.Pull` |
| `src/Clinic.Contracts/Sync/Core/Pull/CorePullResponsePayload.cs` | `Clinic.Contracts.Sync.Core.Pull` |
| `src/Clinic.Contracts/Sync/Core/Ack/CoreAckRequestPayload.cs` | `Clinic.Contracts.Sync.Core.Ack` |
| `src/Clinic.Contracts/Sync/Core/Ack/CoreAckResponsePayload.cs` | `Clinic.Contracts.Sync.Core.Ack` |
| `src/Clinic.Contracts/Sync/Core/Ack/CoreAckCreatedIdentity.cs` | `Clinic.Contracts.Sync.Core.Ack` |
| `src/Clinic.Contracts/Sync/Core/Ack/CoreAckIssue.cs` | `Clinic.Contracts.Sync.Core.Ack` |
| `src/Clinic.Contracts/Sync/Core/FirstSync/CoreFirstSyncRequestPayload.cs` | `Clinic.Contracts.Sync.Core.FirstSync` |
| `src/Clinic.Contracts/Sync/Core/FirstSync/CoreFirstSyncResponsePayload.cs` | `Clinic.Contracts.Sync.Core.FirstSync` |
| `src/Clinic.Contracts/Sync/Core/PersonPhotos/PersonPhotoBatchPayload.cs` | `Clinic.Contracts.Sync.Core.PersonPhotos` |
| `src/Clinic.Contracts/Sync/Mobile/Pull/MobilePullRequestPayload.cs` | `Clinic.Contracts.Sync.Mobile.Pull` |
| `src/Clinic.Contracts/Sync/Mobile/Pull/MobilePullMigrationPayload.cs` | `Clinic.Contracts.Sync.Mobile.Pull` |
| `src/Clinic.Contracts/Sync/Mobile/Pull/MobilePullResponsePayload.cs` | `Clinic.Contracts.Sync.Mobile.Pull` |
| `src/Clinic.Contracts/Sync/Mobile/Pull/MobilePull{Patient,Location,AppointmentType,Appointment,Service,Payment,Recall,ProviderWorkingHours}Record.cs` | `Clinic.Contracts.Sync.Mobile.Pull` |
| `src/Clinic.Contracts/Sync/Mobile/Push/MobilePushRequestPayload.cs` | `Clinic.Contracts.Sync.Mobile.Push` |
| `src/Clinic.Contracts/Sync/Mobile/Push/MobilePush{Patient,Location,AppointmentType,Appointment,Service,Payment,Recall,ProviderWorkingHours}Record.cs` | `Clinic.Contracts.Sync.Mobile.Push` |
| `src/Clinic.Contracts/Sync/Mobile/Photos/MobilePatientPhotoPayloads.cs` | `Clinic.Contracts.Sync.Mobile.Photos` |

Retained in Sync: validators, `CorePushSyncOperationRecord`, `*SyncEntity` types, contexts, registries, repository ports, `SyncChangeCounter`, Unix-millisecond converters, `MobileSyncJsonSerializerOptions`, `TimeHelper`, `CorePullOutboxItem`, `MobilePushSyncOutboxEntry`, `MobilePullTableChange<TRecord>`, handlers, and orchestrators.

Consumer using updates included `SyncController.cs`, `CoreSyncAuthorizeAttribute.cs`, `MobileSyncAuthorizeAttribute.cs`, `Infrastructure/DependencyInjection.cs`, Core/Mobile pull and push repositories, Core pull person/patient/appointment repositories, person-photo and mobile-photo repositories, Sync services, contexts, handlers, validators, registries, DI registrations, `SyncChangeCounter.cs`, `MobilePullChangeMerger.cs`, `MobilePullMigrationResolver.cs`, and tests `CoreFirstSyncPayloadReleaseTests.cs`, `CorePushFlushSizeTests.cs`, `CorePullAckPerformanceTests.cs`, `CorePushPerformanceTests.cs`, `Phase3PerformanceTests.cs`, `MobilePullPatientRecordSerializationTests.cs`, `MobilePullChangeMergerTests.cs`, and `UnixMillisecondsJsonConverterTests.cs`.

### B07 — Proven-safe unused-code removal

| Field | Value |
| --- | --- |
| Status | completed |
| Files changed | Removed `src/Clinic.Api/Clinic.Api.http`, `src/Clinic.Api/dotnet-tools.json`, and `src/Clinic.Api/Auth/README.md`. Removed the leftover empty `src/Clinic.Api/Auth` folder after the README deletion. Tracker: `backend-api/docs/maintenance/implementation-plan.md`. Prior B01–B06 work was preserved. Retained `LoginResponse`, `ApiMetaData`, `GET /api/sync`, `AddApplicationAuth`, `GuidValidator`, `SyncOperationSource`, and all `SyncEntityType` members, including `ProviderLocation`. Deferred `.vscode/settings.json`, `ProviderRoleDefaults`, and unused public members. No application logic, contracts, migrations, dependencies, tests, CI, or files outside `backend-api` were modified. |
| Verification commands and outcomes | Final reference check before removal: `Clinic.Api.http` contained only the template request `GET {{Clinic.Api_HostAddress}}/weatherforecast/`. No `weatherforecast` endpoint exists in `Program.cs` or controllers. Repository search found no references from C# code, `Clinic.Api.csproj`, `Clinic.slnx`, `Properties/launchSettings.json`, `.github/workflows/backend-api.yml`, `deploy/publish-iis.ps1`, `deploy/windows-server-2022.md`, tests, `mobile-app`, or `sync-service`. The file was not copied to build output. `dotnet-tools.json` declared `"tools": {}` and is not the standard `.config/dotnet-tools.json` location. No `dotnet tool restore` or other tool command appears in CI, deploy scripts, project files, or documentation. The SDK copied the empty manifest into build/publish output as content; no runtime, test, or deploy consumer reads that copy. `src/Clinic.Api/Auth` contained only `README.md`, which states that authorize attributes moved to `Security`. No `Clinic.Api.Auth` namespace, type, project include, launch setting, CI step, or deploy script referenced the folder. Current module docs (`Clinic.Api/Security/MODULE.md`, Application Security `MODULE.md`) do not depend on the leftover README. Remaining mentions are historical assessment text, B01 tracker wording, and the B07 removal instruction. After removal, source paths are absent. Code, project, launch, CI, and deploy searches found no remaining consumers. Historical assessment and plan text were left unchanged. Diff inspection of this batch showed only the three file deletions. From `backend-api`: `dotnet build Clinic.slnx -c Debug` succeeded with exit code 0, 1 warning, 0 errors, elapsed 00:00:11.00. `dotnet build Clinic.slnx -c Release` succeeded with exit code 0, 1 warning, 0 errors, elapsed 00:00:12.57. Warning identity remains `xUnit2031` at `tests/Clinic.Tests/Auth/DevicePairingServiceTests.cs(174,9)`. `dotnet test tests/Clinic.Tests/Clinic.Tests.csproj -c Debug --nologo --filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"` exited 1 with Total 346, Passed 344, Failed 1, Skipped 1, duration 9 s. Failed identity remains `Clinic.Tests.Engine.CorePushEngineTests.Payment_MissingRequiredCurrency_SkipsTheRow` (`Assert.NotEmpty()` at line 888). Skipped identity remains `Clinic.Tests.Performance.SqlServerFirstSyncBenchmark.Measure_WideAppointmentsAndPackedRequests`. Counts and identities match the filtered B00 baseline. `PersonPhotoSqlServerWorkflowTests` was not executed. No regressions from this batch were found, so no corrective edits were required. |
| Blockers | None |
| Deferred work | `.vscode/settings.json` remains deferred and was left unchanged (`{}`). `ProviderRoleDefaults` remains deferred and was left unchanged. Unused public members remain deferred. `LoginResponse`, `ApiMetaData`, `GET /api/sync`, `AddApplicationAuth`, `GuidValidator`, `SyncOperationSource`, and all `SyncEntityType` members were retained. `PersonPhotoSqlServerWorkflowTests` remains excluded until an isolated test SQL resource is confirmed. ISSUE-001 / ISSUE-014 payment-test failure remains deferred and was not treated as a cleanup regression. A stale generated copy may remain at `src/Clinic.Api/bin/Release/net9.0/publish/dotnet-tools.json` from an earlier publish; it is build output, not a source consumer. |

### B08 — Final backend verification

| Field | Value |
| --- | --- |
| Status | completed |
| Files changed | `backend-api/docs/maintenance/implementation-report.md`; `backend-api/docs/maintenance/implementation-plan.md`. Module documentation was reviewed and left unchanged because `src/Clinic.Api/Security/MODULE.md` and `src/Clinic.Application/Security/MODULE.md` already describe the post-B05/B06 structure. No application source, tests, contracts, migrations, dependencies, CI, cleanup-protocol files, or `AGENTS.md` cleanup references were modified in B08. Prior B01–B07 work and existing user changes were preserved. |
| Verification commands and outcomes | Full diff inspection used `git status` and `git diff` against HEAD `1e7dac206809790dca1f57c7cdd6302bdd200fd8`. Changes are documentation alignment, file moves, namespace/using updates, encapsulation, sealing, first-sync internal renames, direct Contracts project references, and proven-unused file removal. No migration, schema, package-version, solution, SDK pin, appsettings, launch-settings, or deploy diffs were present. UTF-8 body comparison of moved B05, B06, and B02 test files found 0 content differences after allowing for namespaces, usings, and authorized type splits. Architecture checks: `Clinic.Contracts` has no project or package references and no Api/Application/Infrastructure/Sync/Domain source references; Debug and Release Contracts assemblies reference only `System.Runtime`, `System.Text.Json`, and `System.Collections`. Application Security is consolidated under `Security`, with `Auth/DependencyInjection.cs` remaining as the `AddApplicationAuth` shim. Photo repositories remain concrete injections on `SyncController` and scoped Infrastructure registrations. Audit wiring remains `AddApplicationSecurity`, then Infrastructure, then `HttpContextAuthAuditDecorator` wrapping `EfAuthAuditService`. Core push scanning still uses assembly `GetTypes` discovery of `ICorePushSyncTableRepository<>` implementations. From `backend-api`: `dotnet build Clinic.slnx -c Debug` succeeded with exit code 0; the incremental run reported 0 warnings because outputs were already current. `dotnet build Clinic.slnx -c Debug --no-incremental` succeeded with exit code 0, 1 warning, 0 errors, elapsed 00:00:20.92. `dotnet build Clinic.slnx -c Release` succeeded with exit code 0; the incremental run reported 0 warnings because outputs were already current. `dotnet build Clinic.slnx -c Release --no-incremental` succeeded with exit code 0, 1 warning, 0 errors, elapsed 00:00:16.70. Warning identity remains `xUnit2031` at `tests/Clinic.Tests/Auth/DevicePairingServiceTests.cs(174,9)`. `dotnet test tests/Clinic.Tests/Clinic.Tests.csproj -c Debug --nologo --filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"` exited 1 with Total 346, Passed 344, Failed 1, Skipped 1, duration 8 s. Failed identity remains `Clinic.Tests.Engine.CorePushEngineTests.Payment_MissingRequiredCurrency_SkipsTheRow` (`Assert.NotEmpty()` at line 888). Skipped identity remains `Clinic.Tests.Performance.SqlServerFirstSyncBenchmark.Measure_WideAppointmentsAndPackedRequests`. Counts and identities match the filtered B00 baseline. `PersonPhotoSqlServerWorkflowTests` was not executed. `powershell -NoProfile -File ../.github/scripts/Invoke-NuGetVulnerabilityAudit.ps1 -Solution Clinic.slnx -OutputDirectory artifacts/audit` exited 1 with the known High advisory `GHSA-jhxf-6qff-p2jg` on transitive `Microsoft.Bcl.Cryptography` 10.0.2 for `Clinic.Api` and `Clinic.Tests`. No regressions from earlier batches were found, so no corrective edits were required. Report: `backend-api/docs/maintenance/implementation-report.md`. |
| Blockers | None |
| Deferred work | `PersonPhotoSqlServerWorkflowTests` remains excluded until an isolated test SQL resource is confirmed. ISSUE-001 / ISSUE-014 payment-test failure remains deferred and was not treated as a cleanup regression. ISSUE-004 High NuGet advisory remains deferred. B07 deferred `.vscode/settings.json`, `ProviderRoleDefaults`, and unused public members. B01 documentation discrepancies for CI SQL comments and `CUTOVER.md` JWT claim wording remain deferred. Empty leftover directories remain at `src/Clinic.Sync/Core/Ack/Records`, `src/Clinic.Sync/Core/FirstSync/Records`, and `src/Clinic.Sync/Core/PersonPhotos`. Cleanup protocol remains Active; `AGENTS.md` cleanup references were not removed. |

## 19. Batch status summary

| Batch | Status |
| --- | --- |
| write-plan | completed |
| B00 | completed |
| B01 | completed |
| B02 | completed |
| B03 | completed |
| B04 | completed |
| B05 | completed |
| B06 | completed |
| B07 | completed |
| B08 | completed |
