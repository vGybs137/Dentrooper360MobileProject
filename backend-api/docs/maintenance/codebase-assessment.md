# Backend Codebase Assessment

## 1. Document information

| Field | Value |
| --- | --- |
| Document | Backend codebase assessment |
| Status | Assessment baseline; not an approved standards document |
| Scope | `backend-api` only |
| Branch | `refactor/codebase-standrization` |
| Commit | `c505aba451167b10153895d16a87e48b7c06ffef` |
| Assessed on | 2026-12-13 |
| Governing documents | `AGENTS.md`, `docs/engineering/principles.md`, `docs/maintenance/cleanup-plan.md`, `docs/maintenance/known-issues.md` |
| Mode | Read-only source assessment under the active cleanup protocol |

This document records the observed backend organization, conventions, inconsistencies, cleanup candidates, and deferred defects. Proposed conventions in section 20 are candidates only. They are not approved standards.

## 2. Executive summary

The backend is a .NET 9 layered solution that serves authentication and bidirectional synchronization for desktop Core clients and mobile Watermelon clients. The implemented architecture is a pragmatic layered design with dependency inversion for persistence ports. It is not a textbook Clean Architecture domain model: `Clinic.Domain` is a small shared-kernel of enums and entity interfaces, while persistence entities live in `Clinic.Infrastructure`.

The dominant organizational pattern is technical-layer projects with feature folders inside each project. Synchronization is the largest subsystem and uses direction-specific orchestrators, table handlers, and repositories. Equivalent table handlers are highly regular within a direction and intentionally different across Core push, Core pull, mobile pull, and mobile push.

The most useful cleanup work is consistency work that preserves behavior: leftover scaffolding, documentation drift, unused internal types, mixed sealing of equivalent types, mixed interface placement, mixed DI registration styles, and mixed controller field visibility. Architectural boundary changes, contract moves, and defect fixes require separate approval or later remediation.

Build baseline: Debug and Release builds succeeded with one pre-existing xUnit analyzer warning. Test baseline: 345 passed, 1 failed, 1 skipped, 347 total. The NuGet audit reported a High advisory on a transitive package. Those outcomes are recorded and were not changed.

## 3. Assessment scope and methodology

Inspected:

- Solution and project files, target frameworks, package references, and project references.
- All seven projects listed in the request, plus deployment scripts, CI workflow, and repository-level SDK pin.
- Source organization, namespaces, naming, C# conventions, and layer responsibilities.
- Synchronization workflows in `Clinic.Sync` and corresponding infrastructure repositories.
- Test organization and the CI-equivalent local build/test commands.

Method:

- Compared declared project references with observed `using` and type usage.
- Sampled equivalent types across tables and layers rather than treating every formatting difference as a separate finding.
- Distinguished internal names from serialized, database, configuration, and route names.
- Recorded defects without changing them.

Out of scope: separate assessment of `sync-service` and `mobile-app`. Those projects were considered only as consumers of backend contracts.

## 4. Repository and solution structure

### 4.1 Directory tree

```text
backend-api/
  Clinic.slnx
  .gitignore
  .vscode/settings.json
  deploy/
    publish-iis.ps1
    windows-server-2022.md
  src/
    Clinic.Api/
      Program.cs
      Controllers/
      Security/
      Auth/README.md
      Properties/
      appsettings*.json
    Clinic.Application/
      Auth/
      Security/
      Normalization/
      Validation/
    Clinic.Contracts/
      Auth/
      Common/
    Clinic.Domain/
      Auth/
      Enums/
      IAuditableEntity.cs
      IGuidKeyedEntity.cs
      IStringKeyedEntity.cs
    Clinic.Infrastructure/
      Persistence/{Configurations,Models,Migrations}/
      Repositories/{Auth,Sync}/
      Crm/
      Security/Audit/
    Clinic.Sync/
      Common/
      Core/{Ack,FirstSync,PersonPhotos,Pull,Push}/
      Mobile/{Photos,Pull,Push}/
  tests/
    Clinic.Tests/{Auth,Contracts,Engine,Infrastructure,Performance,Security,Sync}/
```

Generated output (`bin/`, `obj/`, `artifacts/`) and local `.artifacts/` snapshots are omitted. `backend-api/.artifacts` currently holds `ref-api-01-before` and `ref-api-01-after` comparison trees.

### 4.2 Projects

| Project | Responsibility | TFM | Direct project references |
| --- | --- | --- | --- |
| `Clinic.Api` | HTTP host, controllers, auth filters, rate limiting | `net9.0` | Application, Contracts, Infrastructure, Sync |
| `Clinic.Application` | Auth/session use cases, validators, security ports | `net9.0` | Domain, Contracts |
| `Clinic.Contracts` | Auth HTTP contracts and response envelopes | `net9.0` | none |
| `Clinic.Domain` | Shared enums, role constants, entity marker interfaces | `net9.0` | none |
| `Clinic.Infrastructure` | EF Core, SQL Server, repositories, CRM client, audit persistence | `net9.0` | Domain, Application, Sync |
| `Clinic.Sync` | Sync orchestration, handlers, payloads, validators | `net9.0` | Application |
| `Clinic.Tests` | xUnit unit, contract, engine, and performance tests | `net9.0` | Api, Infrastructure, Sync |

All projects enable nullable reference types and implicit usings. There is no `Directory.Build.props`, `.editorconfig`, or analyzer package that enforces style. The repository SDK is pinned by root `global.json` to `10.0.402` with roll-forward disabled. Projects still target `net9.0`.

### 4.3 External dependencies

| Project | Packages |
| --- | --- |
| `Clinic.Api` | `Microsoft.AspNetCore.Authentication.JwtBearer` 9.0.23, `Microsoft.AspNetCore.OpenApi` 9.0.23 |
| `Clinic.Application` | FluentValidation 12.1.1, Options.ConfigurationExtensions 9.0.23, System.IdentityModel.Tokens.Jwt 8.14.0 |
| `Clinic.Infrastructure` | Microsoft.Data.SqlClient 5.2.2, EF Core / Design / SqlServer / Tools 9.0.23 |
| `Clinic.Sync` | FluentValidation 12.1.1, DI abstractions 9.0.23, Logging.Abstractions 9.0.23 |
| `Clinic.Tests` | Mvc.Testing 9.0.23, EF InMemory 9.0.23, Test.Sdk 17.14.1, xunit 2.9.3, xunit.runner.visualstudio 3.1.4 |

### 4.4 Deployment, documentation, and enforcement

- Deployment is documented for IIS on Windows Server 2022 in `deploy/windows-server-2022.md`, with `deploy/publish-iis.ps1` and publish profile `IIS-Mobile`.
- CI is `.github/workflows/backend-api.yml`: Debug build, Release build, `dotnet test` of `Clinic.Tests`, and NuGet vulnerability audit. The workflow does not deploy.
- Existing backend documentation is module-level: `Clinic.Api/Security/MODULE.md`, `Clinic.Api/Auth/README.md`, `Clinic.Application/Security/MODULE.md`, `Clinic.Application/Security/CUTOVER.md`, and the deployment notes. There is no backend architecture overview.
- Enforcement is compile-time plus CI. There is no formatting or architecture-test gate.

## 5. Architecture and dependency analysis

### 5.1 Observed architecture

The backend is a layered ASP.NET Core API with:

- Presentation and composition in `Clinic.Api`.
- Auth/session application services in `Clinic.Application`.
- A thin domain kernel in `Clinic.Domain`.
- Auth transport contracts in `Clinic.Contracts`.
- Persistence and external I/O in `Clinic.Infrastructure`.
- Synchronization as a separate application-style engine in `Clinic.Sync`, with repository implementations in Infrastructure.

This matches a layered design more closely than a rich domain model. Persistence models are EF entities with navigation properties. Domain types are shared markers and enums used by Infrastructure and Sync.

### 5.2 Declared project dependencies

```mermaid
flowchart TD
  Api[Clinic.Api]
  App[Clinic.Application]
  Contracts[Clinic.Contracts]
  Domain[Clinic.Domain]
  Infra[Clinic.Infrastructure]
  Sync[Clinic.Sync]
  Tests[Clinic.Tests]

  Api --> App
  Api --> Contracts
  Api --> Infra
  Api --> Sync
  App --> Domain
  App --> Contracts
  Infra --> Domain
  Infra --> App
  Infra --> Sync
  Sync --> App
  Tests --> Api
  Tests --> Infra
  Tests --> Sync
```

No circular project references were found.

### 5.3 Observed implementation-level dependencies

| Observation | Evidence | Assessment against principles |
| --- | --- | --- |
| API composes Infrastructure directly | `Program.cs` calls `AddInfrastructure` and `AddSyncInfrastructure(CorePushRepositoryAssembly.Value)` | Acceptable for a composition root (EP-006, EP-009) |
| API uses concrete Infrastructure types | `SyncController` injects `PersonPhotoBatchRepository` and `MobilePatientPhotoRepository`; `HttpContextAuthAuditDecorator` depends on `EfAuthAuditService` | Boundary leak relative to the otherwise port-based design (EP-009) |
| Sync owns repository abstractions | `ICorePushSyncTableRepository<T>`, mobile pull/push repository interfaces | Dependency inversion is present; ports live with the consumer |
| Infrastructure implements Sync ports | Sync repositories live under `Repositories/Sync` | Consistent with inversion, but Infrastructure depends on Sync rather than Sync depending only on Application |
| Application owns auth repository ports | `Auth/Abstractions/I*Repository` | Conventional inversion |
| Domain does not own persistence entities | Models live in `Persistence/Models` and implement Domain interfaces | Existing pattern; moving entities would be an architectural change |
| Sync payloads are not in Contracts | Core/mobile request and response types live in `Clinic.Sync` | Existing compatibility boundary; do not relocate during cleanup without approval |
| Application references Domain enums | `MobileSyncScopeMapper`, membership records | Expected |

### 5.4 Comparison with approved principles

The current design already practices separation of concerns at project level (EP-006), uses composition and focused handlers (EP-010), and keeps tenant filtering explicit in queries (EP-013). Deviations that matter for later standards are ownership of ports, concrete Infrastructure usage from the API, and the split between `Auth` implementations and `Security` ports. Those are existing patterns, not automatic defects (EP-020).

## 6. Build and test baseline

Environment: Windows, SDK `10.0.402`, working tree on the assessed commit. Commands were run from `backend-api`. `CLINIC_SYNC_SQL_INTEGRATION`, `CLINIC_SYNC_SQL_TEST_SERVER`, and `CLINIC_SYNC_BENCHMARK_CONNECTION` were unset.

| Command | Outcome |
| --- | --- |
| `dotnet build Clinic.slnx -c Debug -bl:artifacts/logs/debug.binlog` | Succeeded. 1 warning: `xUnit2031` in `tests/Clinic.Tests/Auth/DevicePairingServiceTests.cs` line 176 |
| `dotnet build Clinic.slnx -c Release -bl:artifacts/logs/release.binlog` | Succeeded. Same warning |
| `dotnet test tests/Clinic.Tests/Clinic.Tests.csproj -c Debug --nologo --results-directory artifacts/test-results --logger "console;verbosity=minimal" --logger "trx;LogFileName=Clinic.Tests.trx" -bl:artifacts/logs/tests.binlog` | Failed. Passed 345, Failed 1, Skipped 1, Total 347, duration 33 s |
| `powershell -NoProfile -File ../.github/scripts/Invoke-NuGetVulnerabilityAudit.ps1 -Solution Clinic.slnx -OutputDirectory artifacts/audit` | Failed with exit code 1. High advisory on transitive `Microsoft.Bcl.Cryptography` 10.0.2 for `Clinic.Api` and `Clinic.Tests` |

Failed test: `Clinic.Tests.Engine.CorePushEngineTests.Payment_MissingRequiredCurrency_SkipsTheRow` at line 888, `Assert.NotEmpty()` on error codes. See ISSUE-001.

Skipped test: `Clinic.Tests.Performance.SqlServerFirstSyncBenchmark.Measure_WideAppointmentsAndPackedRequests`, because the benchmark connection variable was unset.

`pwsh` is not installed on this machine. CI uses `pwsh`; the audit script was executed with Windows PowerShell instead.

`PersonPhotoSqlServerWorkflowTests` ran as part of the suite and did not fail locally, which indicates a local SQL Server was reachable. That test creates and drops `Dentrooper360_Mobile_PhotoTest` on `localhost`.

## 7. File and folder organization

### 7.1 Dominant patterns

- One type per file is the usual rule, with intentional exceptions for closely related types.
- Namespaces generally match folder paths.
- Sync is organized by client (`Core` / `Mobile`), then direction, then technical role (`Abstraction`, `Orchestration`, `Tables`, `Records`, `Validation`, `Context`).
- Infrastructure persistence is organized by technical role: `Models`, `Configurations`, `Migrations`.
- Application auth is organized by technical role: `Services`, `Tokens`, `Validation`, `Abstractions`, `Security`, `Helpers`, `Options`.

### 7.2 Exceptions and inconsistencies

| Pattern | Dominant | Exceptions |
| --- | --- | --- |
| Feature vs technical folders | Technical folders inside projects | Application also has a parallel `Security` feature/module tree |
| Interface placement | Own file for many ports | Some orchestrator interfaces share the implementation file |
| DI registration | Per-feature extension methods | Names differ: `AddApplicationSecurity`, `AddInfrastructure`, `AddSyncInfrastructure`, `AddCorePushInfrastructure` |
| Photo workflows | Sync owns photo payload types | Controllers call Infrastructure photo repositories directly |
| Empty or leftover folders | — | `Clinic.Api/Auth` contains only a legacy README |
| Generic folders | `Helpers`, `Common`, `Records` | Used consistently enough to keep, but responsibilities vary |

Misplaced or leftover items:

- `Clinic.Api/Clinic.Api.http` still calls `/weatherforecast/`.
- `Clinic.Api/dotnet-tools.json` declares an empty tool manifest.
- `Clinic.Api/Auth/README.md` says authorize attributes moved to `Security`.

Files with multiple related types are common and usually justified: response envelopes plus factories, orchestrator plus interface, photo payload groups, and `CoreAckRepositories`.

## 8. Naming conventions

### 8.1 Observed conventions

| Element | Dominant convention | Examples |
| --- | --- | --- |
| Projects | `Clinic.<Layer>` | `Clinic.Sync` |
| Namespaces | Project name plus folders | `Clinic.Sync.Core.Push.Tables.Patients` |
| Types | PascalCase | `CorePushPatientTableHandler` |
| Interfaces | `I` prefix | `IAuthSessionService` |
| Methods | PascalCase; async methods usually end with `Async` | `LoginAsync`, `ApplyAsync` |
| Private fields | `_camelCase` | `_sessionService` |
| Constants | PascalCase | `AuthErrorCodes.InvalidCredentials` |
| Files | Match primary type | `AuthService.cs` |
| Serialized contracts | snake_case JSON names | `customer_id`, `access_token` |
| Database columns | snake_case via configuration | `customer_id`, `created_at` |

### 8.2 Representative inconsistencies

- `SyncController` stores dependencies in `public readonly` fields named `_corePushValidator`. `AuthController` uses `private readonly` fields.
- `GuidValidator` is a type name for a static helper; nearby helpers use names such as `StringNormalizer`.
- `CoreFirstSyncSyncContext`, `CoreFirstSyncSyncOrchestrator`, and `ICoreFirstSyncSyncOrchestrator` repeat `Sync`.
- `AddSyncInfrastructure` registers sync services, while `AddInfrastructure` registers persistence.
- File names that do not match the first declared type: `SessionRefreshInspection.cs`, `SyncAuthorizationDecision.cs`, `ProviderRoleDefaults.cs`, `CoreAckRepositories.cs`, `CorePushUpsert.cs`.
- Core pull reuses `CorePush*Payload` types as pull payloads.
- Repository names mix `*Sync*Repository` and `*Repository`.
- Test folders mix HTTP contract tests, helper unit tests, and serialization tests under `Contracts`.

Public, serialized, database, and configuration names must remain unchanged during cleanup (EP-012). Internal type, file, and folder names may be aligned later if behavior and reflection/DI discovery remain equivalent.

## 9. C# coding conventions

Counts below cover 551 `.cs` files, including tests and migrations.

| Topic | Dominant usage | Competing usage |
| --- | --- | --- |
| Namespaces | File-scoped (`namespace X;`), 495 files | Block-scoped only in EF migrations, 55 files |
| Constructors | Primary constructors on services, handlers, repositories, controllers | Traditional constructors remain on some orchestrators, for example `CorePushSyncOrchestrator` |
| Sealing | Most services, handlers, repositories, and DTOs are `sealed` | Controllers, `AuthSessionResponse`, most clinical table configurations, and `CorePushSyncContextResults` are unsealed |
| Records | Used for definitions, table changes, and receipts | Most payloads and entities are classes |
| Nullability | Enabled everywhere | EF models use `= null!` for required strings |
| Required / init | Common on contracts and records | Persistence models use mutable `set` properties |
| Typing | Explicit types dominate | `var` is used in services and handlers |
| Members | Explicit access modifiers | Interface members occasionally repeat `public`, as on `ICorePushSyncTableHandler.ProcessAsync` |
| Async | `Async` suffix is the common style | Cancellation tokens are usually present; some defaults use `= default` |
| Exceptions | Cancellation is rethrown | Broad `catch (Exception)` exists at sync boundaries |
| Comments | Sparse XML docs on security and contract types | Clinical EF configurations use banner comments |
| Formatting | 4-space indentation, no tabs, no trailing whitespace in scanned files | Banner comments and blank-line grouping vary by folder |
| Usings | Implicit usings enabled | Scaffolded models still declare `using System;` and `using System.Collections.Generic;` |

Primary constructors usually copy parameters into `_camelCase` fields rather than using the parameter names directly. That is a consistent local pattern.

These differences look accidental except where a generator owns the shape, as with migrations and scaffolded EF models.

## 10. API layer assessment

Two controllers exist:

- `AuthController`, route `api/auth`.
- `SyncController`, route `api/[controller]`.

Auth endpoints validate with FluentValidation, call application services, and map `ServiceResponse<T>` to `ApiResponse<T>`. Validation failures return 422. Logout and unpair can return 204 with an empty body.

Sync endpoints use a similar `ExecuteAsync` helper, pass FluentValidation warnings into the sync services, and convert unexpected exceptions to `SYNC_FAILED`. Person-photo batch handling is separate and calls `PersonPhotoBatchRepository` directly.

Authentication is JWT bearer. Authorization is attribute-based:

- `[Authorize]` / `[AllowAnonymous]` on auth routes.
- `[CrmApiKeyAuthorize]` on `verify-customer`.
- `[CoreSyncAuthorize]` on Core sync routes.
- `[MobileSyncAuthorize]` on mobile sync routes.

There is no global exception middleware and no MVC filter pipeline beyond the authorize attributes. Rate limiting is configured in `ClinicRateLimiter`. JSON serialization uses ASP.NET Core defaults plus explicit `[JsonPropertyName]` on contracts.

Equivalent responsibilities with inconsistent patterns:

- Auth `ExecuteAsync` does not catch unexpected exceptions; sync `ExecuteAsync` does.
- Auth maps 204 to `NoContent()`; sync success always returns `Ok(...)`.
- Controller dependency storage differs as noted in section 8.
- `GET /api/sync` returns `Ok()` and is a health-style leftover relative to the POST sync surface.

Protected public API contracts include routes, status codes, `ApiResponse<T>` shape, auth JSON names, query names such as `device_id`, and sync routes under `/api/sync/...`.

## 11. Application layer assessment

Application code is almost entirely authentication, pairing, clinic membership, tokens, and sync authorization. There is no general clinical application-service layer; clinical writes arrive through Sync.

Patterns that are consistent:

- Services are `sealed` and use primary constructors plus private fields.
- Use cases return `ServiceResponse<T>`.
- Validators live in `Auth/Validation` and implement FluentValidation.
- Mapping is local (`AuthUserMapper`, `MobileSyncScopeMapper`) rather than a mapping framework.
- Persistence is accessed through repository ports.

Patterns that are inconsistent:

- Ports are split between `Auth/Abstractions` and `Security/{Sessions,Pairing,Clinics,Authorization,Audit,Crypto}`.
- Implementations remain under `Auth/Services` and `Auth/Tokens` while `Security/MODULE.md` describes Security as the canonical surface.
- `AddApplicationAuth` forwards to `AddApplicationSecurity` and is unused by the host.
- `AuthService` implements both `IAuthSessionService` and `IClinicMembershipService`.
- Transaction coordination for auth writes is inside repositories via `SaveChangesAsync`, not an application unit of work.

Business logic for login, lockout, refresh rotation, pairing limits, and clinic switching lives in application services. Sync business rules live in `Clinic.Sync` and Infrastructure repositories.

## 12. Domain layer assessment

`Clinic.Domain` contains:

- Marker interfaces: `IAuditableEntity`, `IGuidKeyedEntity`, `IStringKeyedEntity`.
- Enums: `MobileSyncScope`, `SyncEntityType`, `SyncEntityOperation`, `SyncOperationSource`, `SyncOperationStatus`.
- Role constants: `ProviderRoleIds`, `ProviderRoleNormalizedNames`, `ProviderRoleDefaults`.

There are no domain entities, value objects, or domain services. Clinical entities are anemic EF models. Audit and sync fields are defined by `IAuditableEntity` and implemented by clinical models.

Structural inconsistencies:

- `SyncOperationSource` is unused.
- `SyncEntityType.ProviderLocation` is unused.
- Clinical models are `partial`; later auth/audit models are `sealed` classes.
- `IAuditableEntity` members are mutable, matching EF usage.

These are existing domain structures. Changing them is outside structural cleanup unless a later standards decision says otherwise.

## 13. Contracts layer assessment

`Clinic.Contracts` holds auth requests/responses, error codes, scope codes, and envelopes:

- `ApiResponse<T>` with `Success`, `Data`, `Errors`, `MetaData`.
- `ServiceResponse<T>` with `StatusCode`.
- `ResponseError` with `Code`, `Message`, optional `CoreId`.
- `ApiMetaData` is an empty type.

Auth contracts generally use `[JsonPropertyName]` snake_case and `required`/`init` properties. `VerifyCustomerRequest` has no JSON names because it is bound from query parameters. Envelope properties have no JSON attributes and therefore serialize with the host default camelCase (`success`, `data`, `errors`). Tests read `data` with camelCase.

There is no pagination contract in `Clinic.Contracts`. Mobile pull paging fields live on Sync payloads (`limit`, `patient_after_id`, `has_more`).

Sync payload contracts live in `Clinic.Sync`, not `Clinic.Contracts`. Request payloads use explicit snake_case names. Several response payloads, including `CorePushResponsePayload` and `MobilePullResponsePayload`, rely on host naming. Tests read `createdCount`, which indicates camelCase responses.

Compatibility rule: serialized names, envelope property names, error codes, and route contracts must not change during cleanup. Internal type names such as `LoginResponse` can be considered only after confirming no serializer or external consumer depends on the type name.

## 14. Infrastructure layer assessment

`ClinicDbContext` exposes clinical, auth, pairing, audit, and outbox sets. Configurations are applied explicitly, one class per table, named `*TableConfiguration`.

Persistence models:

- Clinical tables are `partial` classes implementing audit and key interfaces.
- Auth, pairing, roles, outbox, and audit tables are `sealed` classes with narrower interfaces.

Repositories:

- Auth repositories implement Application ports and filter by `CustomerId` on reads.
- Core push repositories implement `ICorePushSyncTableRepository<T>` and share helpers `CorePushLookups`, `CorePushAudit`, and `CorePushUpsert`.
- Core pull, ack, first-sync bulk write, mobile pull, mobile push, and photo repositories follow direction-specific interfaces.
- `CorePushSyncUnitOfWork` owns transactions for sync operations.

Registration is explicit in `DependencyInjection.AddInfrastructure`, except Core push repositories, which are discovered by assembly scan from `CorePushRepositoryAssembly`.

Inconsistencies:

- Clinical configurations are unsealed; later configurations are sealed.
- Core push registration is reflective; other repositories are registered manually.
- Photo repositories are concrete types without Application or Sync interfaces.
- `CoreAckRepositories.cs` contains two repository classes.
- Two later migrations have no Designer file: `AddPersonProfilePhotoUpdatedAt` and `AddSessionRefreshTokens`.

Migrations are generated artifacts and a compatibility boundary (CL-006). They must not be rewritten during cleanup.

## 15. Synchronization engine assessment

### 15.1 Lifecycle

```mermaid
sequenceDiagram
  participant Client
  participant Api as SyncController
  participant Svc as CoreSyncService / MobileSyncService
  participant UoW as CorePushSyncUnitOfWork
  participant Orch as Direction orchestrator
  participant Handler as Table handler
  participant Repo as Table repository

  Client->>Api: POST /api/sync/...
  Api->>Api: Authorize and validate
  Api->>Svc: Push/Pull/Ack/FirstSync
  Svc->>UoW: ExecuteInTransactionAsync
  UoW->>Orch: HandleAsync
  Orch->>Handler: ProcessAsync in table order
  Handler->>Repo: ApplyAsync or LoadAsync
  Repo-->>Handler: Persist or rows
  Handler-->>Orch: Results / changes
  Orch-->>Svc: Context results
  Svc-->>Api: ServiceResponse
  Api-->>Client: ApiResponse
```

Supported operations:

| Direction | Endpoint | Orchestration |
| --- | --- | --- |
| Core push | `POST /api/sync/core/push` | `CorePushSyncOrchestrator` over 18 tables ordered by `SyncTableDefinitions.Order` |
| Core first sync | `POST /api/sync/core/first-sync` | `CoreFirstSyncSyncOrchestrator` adapts created-only rows into the Core push pipeline with bulk persist |
| Core pull | `POST /api/sync/core/pull` | `CorePullSyncOrchestrator` claims outbox rows and runs person, patient, and appointment handlers |
| Core ack | `POST /api/sync/core/ack` | `CoreAckSyncOrchestrator` applies created identities, errors, and conflicts |
| Core person photos | `POST /api/sync/core/person-photos` | Controller to `PersonPhotoBatchRepository` |
| Mobile pull | `POST /api/sync/mobile/pull` | `MobilePullSyncOrchestrator` over 8 tables in `MobilePullTableRegistry` order |
| Mobile push | `POST /api/sync/mobile/push` | `MobilePushSyncOrchestrator` uses the same table order, then enqueues outbox rows |
| Mobile patient photos | `POST /api/sync/mobile/patient-photos` | Controller to `MobilePatientPhotoRepository` |

### 15.2 Component map

| Component | Location | Notes |
| --- | --- | --- |
| Facades | `Common/Services/CoreSyncService`, `MobileSyncService` | Build context, run unit of work, map failures |
| Table registry | `CorePushTableRegistry`, `MobilePullTableRegistry`, `CorePullTableMap` | Core push is type-based; mobile order is a name list |
| Handler bases | `CorePushSyncTableHandlerBase`, `CorePullSyncTableHandlerBase`, `MobilePullSyncTableHandlerBase`, `MobilePushSyncTableHandlerBase` | Shared per direction |
| Contexts | Per-direction `*SyncContext` | First sync reuses `CorePushSyncContextResults` |
| Payloads | Per-table Core push payloads; mobile records | Core pull reuses Core push payloads |
| Validators | Request validators plus per-table Core push validators | Mobile handlers deserialize without per-row FluentValidation |
| Accumulators | No type named Accumulator | Counts live on `CorePushSyncContextResults` and change dictionaries |
| Audit | `AuditHelper`, `CorePushAudit`, `MobilePushAudit` | Shared last-modified cursor behavior |
| DI | `AddSyncInfrastructure` plus per-direction extensions | Core push handlers/validators/repositories registered from the table registry |

### 15.3 Handler comparison

Within Core push, handlers are structurally equivalent: sealed class, primary constructor, table name, `MapDelete`, `MapCreateOrUpdate`. Differences are entity-specific mapping, identifier strategy (`CoreSyncIdHelper.BuildId` versus `Guid.Parse(mobile_id)`), and delete placeholders for required fields.

Within mobile pull and mobile push, handlers are thin subclasses that only set `TableName`. Behavior lives in the base class and repository. That is intentional.

Across directions, differences are intentional: Core push validates and maps; mobile push deserializes and delegates persistence; pull handlers load and classify changes.

Accidental differences:

- Missing Core push handlers record an error; missing mobile handlers are skipped.
- Core push registration is data-driven; mobile handlers are listed manually.
- `MobilePushRequestPayloadValidator` error text omits `provider_working_hours` even though that table is supported.
- Interface and implementation sometimes share a file for orchestrators, and sometimes do not.

Synchronization algorithms, validation rules, transaction behavior, processing order, retry policy, idempotency, and conflict handling were inspected only. They were not changed.

## 16. Cross-cutting concerns

| Concern | Current organization | Notes |
| --- | --- | --- |
| Authentication | JWT bearer in `Program.cs`; token services in Application | Device, provider, and Core token kinds |
| Authorization | API filters plus `ISyncAuthorizationService` | `IsPermissionAllowed` currently allows any authenticated principal |
| Tenant isolation | `CustomerId` filters in repositories; no EF global query filters | Isolation depends on each query |
| Provider scoping | `MobileSyncScope` and `MobilePullProviderPanelRules` | Device sessions currently resolve to full-clinic scope |
| Logging | `ILogger` on sync services, controller, and audit writer | No correlation-id middleware observed |
| Auditing | `IAuthAuditService` / `EfAuthAuditService` / HTTP decorator | Persistence failures are logged and swallowed |
| Exception handling | Per-controller and per-service | No global handler |
| Validation | FluentValidation in Application and Sync | Controllers invoke validators directly |
| Configuration | `JwtOptions`, `CrmOptions`, rate-limit keys, connection string | Secrets expected from environment in production |
| DI | Extension methods per module | Host also replaces `IAuthAuditService` with the HTTP decorator |
| Date/time | `DateTimeOffset.UtcNow` and `TimeHelper` | Sync timestamps are UTC |
| Error codes | `AuthErrorCodes` plus inline sync codes | Two styles coexist |
| Constants | Defaults classes and static tables | Scattered by feature |
| Shared utilities | `StringNormalizer`, `GuidValidator`, `TimeHelper`, `ColorHelper` | Small and local |

Significant risks are listed in section 18 and in the known-issues register. Credentials and patient data are omitted here.

## 17. Test organization

There is one test project, `Clinic.Tests`, with folders `Auth`, `Contracts`, `Engine`, `Infrastructure`, `Performance`, `Security`, and `Sync`.

- Test classes are `sealed` and named `*Tests`.
- Methods use `Method_Scenario` or behavior phrases.
- HTTP tests use `CorePushWebApplicationFactory` and EF InMemory.
- Shared helpers live in `Infrastructure`.
- Mocking is mostly hand-written fakes, such as `FakeCrmCustomerValidationClient` and `NoOpSessionRefreshTokenService`.
- Unit and integration-style tests are separated by folder, not by project.
- Coverage is strongest for auth contracts, Core push/pull/ack, and mobile pull/push. Domain and configuration classes have little direct unit coverage.
- `Contracts` contains both HTTP contract tests and helper tests.

The CI test command is the baseline command in section 6. SQL benchmark execution is opt-in. The photo workflow test is not opt-in and uses local SQL Server.

## 18. Consolidated findings

| ID | Category | Project | Location | Description | Evidence | Impact | Principles | Confidence | Disposition |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| BE-001 | Architectural boundary violation | Clinic.Api | `SyncController`, photo repositories | API depends on concrete Infrastructure repositories | Controller constructor and usings | Harder to keep HTTP independent of persistence types | EP-009 | Confirmed | Requires architectural decision |
| BE-002 | Architectural boundary violation | Clinic.Api | `HttpContextAuthAuditDecorator` | API decorator depends on `EfAuthAuditService` | Decorator constructor | Couples HTTP composition to a concrete persistence service | EP-009 | Confirmed | Requires architectural decision |
| BE-003 | Structural inconsistency | Clinic.Application | `Auth/` and `Security/` | Ports and implementations are split across two trees | `MODULE.md` and folder layout | Navigation and ownership are harder to follow | EP-003, EP-007 | Confirmed | Requires architectural decision |
| BE-004 | Structural inconsistency | Clinic.Sync | Orchestrator files | Some interfaces share the implementation file | `CorePullSyncOrchestrator.cs`, mobile orchestrators | Inconsistent file ownership | EP-003 | Confirmed | Include in structural cleanup |
| BE-005 | Structural inconsistency | Clinic.Infrastructure | `DependencyInjection.cs`, `CorePushDependencyInjection.cs` | Manual registration coexists with assembly scanning | Registration code | Two discovery models for equivalent repositories | EP-003 | Confirmed | Intentional difference; retain unless a later decision unifies registration |
| BE-006 | Structural inconsistency | Clinic.Api | Controllers | Auth and Sync use different exception and 204 handling | `AuthController.ExecuteAsync`, `SyncController.ExecuteAsync` | Equivalent request handling is harder to maintain | EP-003 | Confirmed | Include in structural cleanup only if behavior is preserved; otherwise defer |
| BE-007 | Naming inconsistency | Clinic.Api | `SyncController` | Public readonly underscore fields | Field declarations | Breaks the private-field convention used by `AuthController` | EP-003 | Confirmed | Include in structural cleanup |
| BE-008 | Naming inconsistency | Clinic.Sync | First-sync types | Repeated `Sync` in type names | `CoreFirstSyncSyncContext` | Noise only; rename needs reflection/DI review | EP-002 | Confirmed | Include in structural cleanup after reference check |
| BE-009 | Naming inconsistency | Multiple | File names vs first type | Several files contain a differently named first type | Section 8.2 | Searchability | EP-002 | Confirmed | Include in structural cleanup |
| BE-010 | Coding convention inconsistency | Clinic.Infrastructure | `*TableConfiguration` | Clinical configurations unsealed; later ones sealed | Configuration classes | Accidental style split | EP-003 | Confirmed | Include in structural cleanup |
| BE-011 | Coding convention inconsistency | Multiple | Classes | Controllers, `AuthSessionResponse`, and `CorePushSyncContextResults` are unsealed | Type declarations | Accidental style split | EP-003 | Confirmed | Include in structural cleanup if sealing does not affect serialization or inheritance |
| BE-012 | Coding convention inconsistency | Clinic.Infrastructure | Models and configurations | Scaffolded usings and banner comments remain | `Patient.cs`, `PatientTableConfiguration.cs` | Noise; generated-style residue | EP-002 | Confirmed | Include in structural cleanup |
| BE-013 | Coding convention inconsistency | Clinic.Sync | `ICorePushSyncTableHandler` | Interface member repeats `public` | Interface declaration | Style only | EP-003 | Confirmed | Include in structural cleanup |
| BE-014 | Duplication | Clinic.Api | Controllers | Two similar `ExecuteAsync` / `ToActionResult` implementations | Controller helpers | Maintenance duplication; behavior differs | EP-004 | Confirmed | Requires architectural decision before extraction |
| BE-015 | Potential dead code | Clinic.Contracts | `LoginResponse` | Type is declared and never referenced | Search of repository | Unused contract type | EP-005 | Confirmed | Requires further investigation before removal |
| BE-016 | Potential dead code | Clinic.Application | `AddApplicationAuth` | Forwarding method is unused by the host | Search of repository | Unused API | EP-005 | Confirmed | Requires further investigation |
| BE-017 | Potential dead code | Clinic.Domain | `SyncOperationSource`, `SyncEntityType.ProviderLocation` | Declared and unused | Search of repository | Unused domain surface | EP-005 | Confirmed | Defer to future remediation; enum values can be contract-sensitive |
| BE-018 | Potential dead code | Clinic.Contracts | `ApiMetaData` | Empty type always serialized as null metadata | `ApiResponse.MetaData` | Placeholder contract | EP-005 | Confirmed | Intentional difference; retain |
| BE-019 | Potential dead code | Clinic.Api | `Clinic.Api.http`, empty tools file, empty Auth folder | Template and leftover artifacts | File contents | Noise | EP-005 | Confirmed | Include in structural cleanup after confirming no tooling use |
| BE-020 | Documentation discrepancy | Clinic.Api | `Security/MODULE.md` | Documents `CoreApiKeyAuthorizeAttribute`; implementation uses `CoreSyncAuthorizeAttribute` | MODULE.md vs source | Misleading security documentation | EP-019 | Confirmed | Include in structural cleanup |
| BE-021 | Documentation discrepancy | Clinic.Application | `CUTOVER.md` vs `MODULE.md` | Password-storage descriptions differ in emphasis | The two documents | Operators may follow stale notes | EP-019 | Confirmed | Include in structural cleanup |
| BE-022 | Documentation discrepancy | CI / tests | Workflow comments vs tests | CI comments mention `CLINIC_SYNC_SQL_INTEGRATION`; tests do not read that variable | Workflow and test sources | Guard documentation does not match the suite | EP-019 | Confirmed | Include in structural cleanup |
| BE-023 | Technical debt | Clinic.Infrastructure | Migrations | Two later migrations have no Designer file | Migration folder listing | Generated-artifact inconsistency | EP-019 | Confirmed | Defer; migrations are protected |
| BE-024 | Technical debt | Clinic.Sync | Error codes | Auth codes are centralized; sync codes are inline strings | `AuthErrorCodes` vs handler/repository literals | Inconsistent diagnostics vocabulary | EP-016 | Confirmed | Defer; codes may be client-visible |
| BE-025 | Bug | Clinic.Tests / Infrastructure | `Payment_MissingRequiredCurrency_SkipsTheRow` | Test expects error codes; payment FK misses are recorded as warnings, and missing currencies can be created | Test failure plus `CorePushSyncPaymentRepository` | Baseline is red; behavior and expectation disagree | EP-014, EP-017 | Confirmed | Defer to future remediation |
| BE-026 | Bug | Clinic.Sync | `CorePushRequestPayloadValidator` | Message text contains `ar least` | Validator message | Client-visible text defect | EP-012 | Confirmed | Defer to future remediation |
| BE-027 | Bug | Clinic.Sync | `MobilePushRequestPayloadValidator` | Supported-table message omits `provider_working_hours` | Validator message vs `MobileSyncTableNames` | Misleading client-visible text | EP-012 | Suspected | Defer to future remediation |
| BE-028 | Security concern | Clinic.Api / Tests | NuGet audit | High advisory on transitive `Microsoft.Bcl.Cryptography` 10.0.2 | Audit output | Dependency risk; upgrades are out of cleanup scope | EP-013 | Confirmed | Defer to future remediation |
| BE-029 | Security concern | Clinic.Application | `ProviderPasswordProtector` | Verification accepts legacy hash formats required for desktop interchange | Password verifier | Compatibility constraint with weaker algorithms | EP-013, EP-012 | Confirmed | Intentional difference; retain pending security review |
| BE-030 | Security concern | Clinic.Infrastructure | `AuthProviderRepository` updates | Login success/failure/password updates load by provider id only | Update methods | Tenant filter is absent on those writes; ids are usually customer-qualified | EP-013 | Suspected | Requires further investigation |
| BE-031 | Security concern | Clinic.Api | `appsettings.Development.json` | Development JWT secret is committed | Settings file | Acceptable only for local development | EP-013 | Confirmed | Defer; do not reuse outside development |
| BE-032 | Security concern | Tests | `PersonPhotoSqlServerWorkflowTests` | Drops and recreates a local database without an opt-in variable | Test factory | Local destructive test runs by default | EP-013, EP-017 | Confirmed | Defer to future remediation |
| BE-033 | Performance concern | Clinic.Sync | `FirstSyncBatchReceipts` | First-sync idempotency receipts are process memory | Static concurrent dictionary | Multi-instance hosts would not share receipts | EP-015 | Confirmed | Defer to future remediation |
| BE-034 | Test gap | Clinic.Tests | Suite layout | No architecture tests; limited direct Domain coverage | Test project | Structural cleanup has less automated protection | EP-017 | Confirmed | Defer; adding tests is not cleanup |
| BE-035 | Test gap | Clinic.Tests | Baseline | One failing test and one analyzer warning already exist | Section 6 | Cleanup must not treat the current suite as fully green | EP-017 | Confirmed | Defer to future remediation |
| BE-036 | Structural inconsistency | Clinic.Sync | Mobile vs Core handler registration | Manual lists vs registry-driven registration | DI extensions | Equivalent registration is harder to audit | EP-003 | Confirmed | Intentional difference; retain unless approved |
| BE-037 | Structural inconsistency | Clinic.Infrastructure | Photo repositories | Concrete repositories without ports | Controller injection | Same as BE-001 | EP-008, EP-009 | Confirmed | Requires architectural decision |
| BE-038 | Naming inconsistency | Clinic.Application | `GuidValidator` | Type is a static helper named as a validator type | `GuidValidator.cs` | Minor naming inconsistency | EP-002 | Confirmed | Include in structural cleanup |
| BE-039 | Documentation discrepancy | Clinic.Application | `MODULE.md` | Describes Security as canonical while implementations remain under Auth | MODULE.md and folders | Documentation describes intended ownership, not current placement | EP-019 | Confirmed | Requires architectural decision |
| BE-040 | Technical debt | Clinic.Api | `GET /api/sync` | Authenticated no-op endpoint | `SyncController.Get` | Unused or undocumented surface | EP-005 | Suspected | Requires further investigation |

## 19. Structural cleanup recommendations

Recommendations are proposals only. They are not authorized implementation work.

| ID | Current problem | Proposed structural direction | Affected | Benefit | Effort | Risk | Verification | Depends on | Approval |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| REC-001 | Leftover API scaffolding and empty folders | Remove confirmed-unused template files and empty Auth folder after tooling check | Clinic.Api | Less noise | Small | Low | Build, tests, search for references | Standards for dead-code removal | Yes, because removal must prove lack of use |
| REC-002 | Security documentation drift | Align MODULE/README text with current types and routes | Clinic.Api, Clinic.Application | Accurate guidance | Small | Low | Documentation review | None | No, if text-only |
| REC-003 | Public underscore fields on SyncController | Make fields private to match AuthController | Clinic.Api | Consistent encapsulation | Small | Low | Build, tests, InternalsVisibleTo usage | Coding-convention decision | Yes, if tests access those fields |
| REC-004 | Unsealed equivalent types | Seal configurations and internal result types that are not inherited | Infrastructure, Sync, Contracts | Consistent type shape | Small | Low | Build, tests, serialization checks | Sealing decision | Yes for public contract types |
| REC-005 | Interface/implementation file split | Move shared orchestrator interfaces to their own files | Clinic.Sync | Predictable file ownership | Small | Low | Build, tests | File-organization decision | No, if names stay the same |
| REC-006 | File names that do not match the primary type | Rename files to the primary type or split multi-type files | Application, Domain, Infrastructure, Sync | Easier navigation | Medium | Low | Build, tests | File-organization decision | No, if types keep names |
| REC-007 | Scaffolded usings and banner comments | Remove redundant usings and decorative banners | Clinic.Infrastructure | Readability | Small | Low | Build, tests | Formatting decision | No |
| REC-008 | Repeated `Sync` in first-sync type names | Rename internal types only after DI/reflection review | Clinic.Sync | Clearer names | Medium | Medium | Build, tests, DI registration | Naming decision | Yes |
| REC-009 | Auth/Security split | Keep current runtime wiring; optionally regroup files without changing registrations | Clinic.Application | Clearer ownership | Large | Medium | Build, tests, DI | BE-003 decision | Yes |
| REC-010 | API use of concrete photo repositories | Introduce ports only if maintainers approve a boundary change | Api, Sync, Infrastructure | Stronger boundaries | Medium | Medium | Build, tests, photo workflows | BE-001 decision | Yes |
| REC-011 | Duplicate controller helpers | Leave behavior as-is; extract only if equivalence is proven | Clinic.Api | Less duplication | Medium | High | Contract tests for status codes and bodies | BE-006, BE-014 | Yes |
| REC-012 | Test folder placement | Move helper tests out of `Contracts` without changing test behavior | Clinic.Tests | Clearer test organization | Small | Low | Test run compared with baseline | Test-organization decision | No |

Priority order: REC-002, REC-007, REC-003, REC-005, REC-004, REC-006, REC-012, REC-001, REC-008, REC-009, REC-010, REC-011.

## 20. Engineering standards candidates

These are candidates for a future backend standards document. They are not approved standards.

| Topic | Competing conventions | Examples | Recommended candidate | Justification | Principles | Compatibility | Behavior-preserving |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Namespace style | File-scoped vs block-scoped | Hand-written files vs migrations | File-scoped for hand-written code; leave generated migrations unchanged | Already dominant | EP-003 | None | Yes |
| Type sealing | Sealed vs unsealed equivalent types | Repositories vs clinical configurations | Seal types that are not designed for inheritance | Dominant for services and handlers | EP-003 | Public contract types need a serialization check | Usually yes |
| Constructors | Primary vs traditional | Services vs `CorePushSyncOrchestrator` | Prefer the existing primary-constructor-plus-field pattern for new alignment work | Dominant in newer code | EP-003 | None | Yes |
| Field visibility | Private vs public readonly | AuthController vs SyncController | Private fields | Matches most of the codebase | EP-003 | Tests using InternalsVisibleTo must be checked | Yes if no external access |
| Interface files | Own file vs shared file | `ICorePushSyncOrchestrator` vs mobile orchestrators | One public type per file, except tightly coupled nested types | Improves navigation | EP-002 | None | Yes |
| Folder organization | Technical folders with a parallel Security module | Application Auth vs Security | Keep current runtime ownership until a module decision is approved | Avoids accidental architecture change | EP-009, EP-020 | None if files stay put | Yes |
| JSON contracts | Explicit snake_case vs host camelCase | Auth requests vs envelopes and some sync responses | Preserve current serialized names exactly | Existing clients depend on them | EP-012 | High if changed | Yes if unchanged |
| Error codes | Central constants vs inline strings | `AuthErrorCodes` vs sync literals | Document current split; do not rename codes during cleanup | Codes are compatibility surface | EP-012 | High if changed | Yes if unchanged |
| Repository registration | Manual vs assembly scan | Mobile repositories vs Core push | Keep both until a registration decision is approved | Scan is part of current startup behavior | EP-003, EP-020 | Startup behavior | Yes if unchanged |
| Async naming | `Async` suffix | Most public async methods | Keep `Async` suffix | Already dominant | EP-003 | None | Yes |
| Time | UTC `DateTimeOffset` | Services and sync | Keep UTC `DateTimeOffset` | Already dominant | EP-014 | None | Yes |
| Test naming | `*Tests` classes and scenario methods | Entire test project | Keep current test naming | Already consistent | EP-003 | None | Yes |

## 21. Decisions requiring maintainer approval

1. Whether `Clinic.Domain` remains a shared kernel, or persistence entities should later move toward Domain. Cleanup should not move entities.
2. Whether Sync payloads should remain in `Clinic.Sync` or later move to `Clinic.Contracts`.
3. Whether API photo endpoints may depend on concrete Infrastructure repositories.
4. Whether Application `Auth` and `Security` folders should be regrouped.
5. Whether unused types (`LoginResponse`, `AddApplicationAuth`, unused enum members) may be removed after a usage proof.
6. Whether Core push assembly scanning should remain the registration model.
7. Whether sealing public contract types is allowed.
8. Whether controller helper consolidation is in cleanup scope, given status-code differences.
9. Whether first-sync type renames are allowed.
10. Whether the High NuGet advisory should be remediated in a separate dependency task.

## 22. Recommended cleanup execution sequence

1. Approve backend standards candidates that affect file moves, sealing, and naming.
2. Record the current baseline, including the existing test failure and analyzer warning.
3. Apply documentation-only corrections.
4. Apply low-risk formatting and using cleanup in Infrastructure models and configurations.
5. Align field visibility and sealing where behavior is unchanged.
6. Align interface file placement and file names.
7. Revisit leftover files only after unused-code proof.
8. Stop and request approval before any boundary, registration, or contract-type change.
9. Re-run Debug build, Release build, and the CI test command after each batch. Compare with this baseline.
10. Leave defects, dependency upgrades, migrations, and sync behavior unchanged.

## 23. Assessment limitations and unverified areas

- Runtime behavior was not exercised against a running API host beyond the automated test suite.
- Production configuration, IIS hosting, and live CRM calls were not executed.
- The SQL first-sync benchmark was skipped because its opt-in connection was unset.
- Reflection, serializer, and external-client usage of unused types was inferred from repository search, not from deployed clients.
- Query-by-query tenant filtering was sampled, not exhaustively proven for every repository method.
- `pwsh` was unavailable; the audit script ran under Windows PowerShell.
- Coverage percentages were not measured.
- `sync-service` and `mobile-app` consumers were not assessed as projects.
- Generated migration Designer absence was observed; migration correctness was not revalidated against a database.

## 24. Conclusion

The backend is organized well enough to support controlled structural cleanup. The implemented architecture should be treated as the baseline: layered projects, a thin domain kernel, EF models in Infrastructure, auth use cases in Application, and a direction-oriented synchronization engine. Standardization should capture the dominant existing patterns and leave compatibility boundaries, migrations, dependencies, and known defects unchanged until maintainers approve standards and any separate remediation work.
