# Ecosystem Inventory

Status: A01 discovery. Read-only. No architecture or technology has been selected for replacement.

| Field | Value |
| --- | --- |
| Baseline | `1c77f210efce67a46ec084567cdc450c8c580f3a` |
| Branch at pin | `refactor/codebase-standrization` |
| Commit date | 2026-12-17T11:18:55+02:00 |
| Discovery date | 2026-12-17 |
| Subject | `Message: docs(audit): establish comprehensive engineering audit governance` |
| Tracked files | 1,628 (`git ls-files -s`) |
| Working tree | Diverges. See [Concurrent work](#concurrent-work). Conclusions about dirty paths are provisional. |

This inventory describes the committed snapshot. It does not mark source files as substantively reviewed. File-level coverage is in [progress](progress.md) and the source-file registers.

## 1. System map

Dentrooper 360 in this repository is three applications plus an external Core clinic system and an external CRM. The applications do not reference one another's projects.

```mermaid
flowchart LR
  subgraph clinic [Clinic site or cloud host]
    Core[(Core SQL Server)]
    Sync[sync-service Windows Service]
    Mgr[Manager and Wizard]
    Sync --> Core
    Mgr --> Sync
  end
  subgraph cloud [Documented API host]
    Api[backend-api Clinic.Api]
    Db[(Clinic SQL Server)]
    Api --> Db
  end
  Phone[mobile-app Android and iOS]
  Crm[External CRM]
  Phone -->|HTTPS JSON| Api
  Sync -->|HTTPS JSON| Api
  Api -->|HTTPS validate| Crm
```

| System | Repository path | Runtime | Role on this baseline |
| --- | --- | --- | --- |
| Backend API | `backend-api/` | ASP.NET Core, `net9.0` | Cloud HTTP API for mobile sessions and both sync directions. Owns the clinic cloud database. |
| Synchronization service | `sync-service/` | .NET Worker, Windows Service, `net10.0` | Connects one or more Core databases to the API. Installs SQL procedures into Core. |
| Mobile application | `mobile-app/` | Expo SDK 57, React Native 0.86, iOS and Android | Provider client. Offline clinic databases. Production web is not an approved target. |
| Core clinic system | Not in this repo | SQL Server reached by the sync service | Desktop clinical database. Schema is not vendored. The installer SQL package is the in-repo interface. |
| CRM | Not in this repo | HTTP `GET {Crm:BaseUrl}/api/customers/validate` | Customer validation for Core-facing auth. No local customer master was found in `backend-api`. |
| GitHub Actions | `.github/workflows/` | Hosted runners | Verify builds and tests. The installer workflow compiles a bundle and does not publish a release. |

Root `README.md` is the title only. There is no root solution that builds all three products. `global.json` pins SDK `10.0.402` with `rollForward: disable` for both .NET products. The mobile app uses Node `24.22.1` and npm `11.19.1` (`mobile-app/.nvmrc`, `mobile-app/package.json` `engines`).

## 2. Applications and module boundaries

### 2.1 Backend API

Solution: `backend-api/Clinic.slnx`. Approved ownership is in `backend-api/docs/engineering/architecture.md` (2026-12-13). Dependency direction below is the approved diagram, not a fresh reference audit of every file.

| Project | Responsibility |
| --- | --- |
| `src/Clinic.Api` | HTTP, JWT bearer, rate limits, host composition. Web SDK. |
| `src/Clinic.Application` | Security use cases, ports, validators. No separate clinical use-case tree was found. |
| `src/Clinic.Contracts` | Public transport DTOs. No project references. |
| `src/Clinic.Domain` | Enums, constants, small abstractions. No persistence package. |
| `src/Clinic.Sync` | Core and mobile sync orchestration, handlers, validators, registries. |
| `src/Clinic.Infrastructure` | EF Core SQL Server, repositories, CRM HTTP client, migrations. |
| `tests/Clinic.Tests` | One test project for the API, engine, contracts, and infrastructure. |

`Clinic.Api/Program.cs` composes security, infrastructure, sync, JWT, a development-only CORS policy, forwarded headers, and controller routing. OpenAPI is mapped only when the host is in Development. Kestrel `MaxRequestBodySize` is 16 MB. There is no health-check endpoint and no minimal-API route.

Deployment procedure: `backend-api/deploy/windows-server-2022.md` and `backend-api/deploy/publish-iis.ps1`. Profile `src/Clinic.Api/Properties/PublishProfiles/IIS-Mobile.pubxml` is framework-dependent `net9.0`, not single-file. Documented host: IIS on Windows Server 2022, ASP.NET Core Module, .NET 9 Hosting Bundle, SQL Server on the same machine, public name `https://mobile.dentrooper.com`. CI does not deploy.

### 2.2 Synchronization service

Solution: `sync-service/Dentrooper360SyncService.slnx`. Approved ownership is in `sync-service/docs/engineering/architecture.md`.

| Project | TFM | Responsibility |
| --- | --- | --- |
| `Dentrooper360SyncService.Sync` | `net10.0` | Scheduling, tenant lock, engine abstraction, IPC protocol, status, registry types. |
| `Dentrooper360SyncService.Worker` | `net10.0` (`Microsoft.NET.Sdk.Worker`) | Windows Service host. Concrete engine, Core SQL, Clinic HTTP, licensing, logging. Assembly name `Dentrooper360SyncService`. |
| `Dentrooper360SyncService.Management` | `net10.0-windows` | Service control, tenant stores, DPAPI, ACLs, IPC client. |
| `Dentrooper360SyncService.Manager` | `net10.0-windows`, WinForms, `win-x64` | Local administration UI. Depends on Management, not on Worker. |
| `Dentrooper360SyncService.Wizard` | `net10.0-windows`, WinForms, `win-x64` | Burn bootstrapper UI, SQL provisioning, silent setup. |
| `Dentrooper360SyncService.Installer` | WiX 5.0.2 | MSI, service registration. |
| `Dentrooper360SyncService.Bundle` | WiX 5.0.2 | Burn bundle. Chains the desktop runtime and the MSI. Bootstrapper is the Wizard executable. |

Test projects: Worker tests, Sync tests, Management tests, Wizard tests. No Manager test project and no WiX test project.

On the baseline, the concrete engine type is `ClinicPullSyncEngine` in `sync-service/src/Dentrooper360SyncService.Worker/Sync/ClinicPullSyncEngine.cs`. The committed architecture document still describes a reusable engine and durable recovery in general terms. Those sentences are not a line-by-line description of `ClinicPullSyncEngine`. See [Documentation discrepancies](#7-documentation-discrepancies).

### 2.3 Mobile application

Package name `dentrooper360`. Entry `expo-router/entry`. Routes live under `mobile-app/src/app`. Approved layout is the technical-layer tree in `mobile-app/docs/engineering/architecture.md` (FE-DEC-001): `app`, `components`, `hooks`, `helpers`, `stores`, `api`, `database`, `security`, `session`, `services`, `providers`, `types`, `constants`, `theme`, `tokens`, `i18n`.

There is no project reference to `backend-api` or `sync-service`. Wire compatibility is by duplicated HTTP paths and field names.

Native additions in-repo:

- `mobile-app/modules/clinic-file-protection` (Android Kotlin and iOS Swift).
- Config plugins `mobile-app/plugins/withClinicBackupRules.js` and `mobile-app/plugins/withReleaseTransport.js`.

`mobile-app/eas.json` defines development, preview, and production profiles. CI does not build native binaries or run EAS.

### 2.4 External Core

The Core product source, database project, and desktop client are not in this repository. What is in-repo:

- Wizard SQL package `sync-service/src/Dentrooper360SyncService.Wizard/sql/`, package version file `version.txt` (value 10 on this baseline), applied in filename order.
- Worker calls those procedures through `Microsoft.Data.SqlClient`. `ServerDate` is an inline `GETDATE()` query rather than a packaged procedure.
- License reads use `SP_GetLicenseData` and a TripleDES cipher aimed at the existing Core license format (`sync-service/src/Dentrooper360SyncService.Worker/Cryptography/TripleDesCipher.cs`). Algorithm details are deliberately not repeated here. See known issue ISSUE-022.
- The sync service does not call a separate license HTTP service.

The Core catalog's tables, owners, and edition are not fully visible from this repo. Procedure names imply Core tables such as locations, persons, providers, patients, appointments, currencies, and payments. A live Core database was not inspected.

## 3. Communication

| Path | Mechanism | Baseline evidence |
| --- | --- | --- |
| Mobile to API | HTTPS, Axios, 30s timeout, bearer access token attached by `mobile-app/src/api/httpClient.ts` | Paths under `/api/auth/*` and `/api/sync/mobile/*` |
| Sync service to API | HTTPS, named `ClinicApi` client, 3 minute timeout, `X-Api-Key` | `ClinicApiClient`: `api/sync/core/pull`, `push`, `first-sync`, `person-photos`, `ack`; `api/auth/verify-customer`; `api/auth/refresh` |
| API to CRM | `HttpClient` built in infrastructure, 15s timeout, header `X-Platform-Api-Key` | `CrmCustomerValidationClient` |
| API to SQL | EF Core SQL Server, `ConnectionStrings:DefaultConnection`, retry on failure | `Clinic.Infrastructure` registration. The key is not in committed appsettings. |
| Sync service to Core SQL | SqlClient. Wizard browse also uses ODBC driver 18. | `TenantScopedCoreDatabase`, Wizard provisioning |
| Manager to service | Named pipe `Dentrooper360SyncService.Management` | `ManagementIpcProtocol` operations: `GetStatus`, `TriggerSync`, `ReloadHostSettings`, `InvalidateCaches` |
| Installer to host | MSI service `Dentrooper360SyncService`, account `NT SERVICE\Dentrooper360SyncService` | `Package.wxs` |

ASP.NET controller route template `api/[controller]` yields `api/Sync`. Client paths use `api/sync`. Conventional routing is case-insensitive; this was not re-tested against a running host.

Auth surface (`backend-api/src/Clinic.Api/Controllers/AuthController.cs`):

| Method and route | Auth attribute |
| --- | --- |
| `GET api/auth/verify-customer` | Anonymous, CRM API key filter, auth rate limit |
| `POST api/auth/login` | `[Authorize]`, auth rate limit |
| `POST api/auth/refresh` | Anonymous, auth rate limit |
| `POST api/auth/logout` | Anonymous, no rate-limit attribute |
| `POST api/auth/pair` | Anonymous, auth rate limit |
| `GET api/auth/me` | Authorize |
| `GET api/auth/clinics` | Authorize |
| `POST api/auth/switch-clinic` | Authorize |
| `POST api/auth/unpair-clinic` | Authorize |

Sync surface (`SyncController`, class `[Authorize]`, sync rate limit): `GET api/Sync` returns an empty success; `POST` core push, first-sync, person-photos, pull, ack; `POST` mobile pull, patient-photos, push. Core routes add `CoreSyncAuthorize`. Mobile routes add `MobileSyncAuthorize`.

`CUTOVER.md` states that anonymous mobile sync is not supported. The login action requires an existing principal. The mobile client restores a saved session before posting login (`mobile-app/src/api/functions/auth.ts`). The exact token kind required for that call was not traced end to end in this phase.

## 4. Data ownership

EP-011 requires an authoritative owner per concept. The following is the ownership implied by the current flows. It is not a confirmed business policy. See REQ-Q-001 in the [requirements register](requirements-register.md).

| Data | Writer that originates it | Replica or cache | Notes |
| --- | --- | --- | --- |
| Core clinical rows | Core desktop system, outside this repo | Cloud SQL via core push and first sync; mobile WatermelonDB via mobile pull | Cloud-to-Core apply procedures exist for patients, persons, and appointments only. |
| Mobile-originated clinical edits | WatermelonDB, then mobile push into cloud SQL | Core, only where a pull/ack/apply path exists | Payments, recalls, and services are in the mobile table set. No Core apply procedure for those names was found in the SQL package. |
| Person profile photo bytes | Core photo procedures and `POST api/Sync/core/person-photos` | `persons` byte column; mobile patient-photo pages | No object store client was found. |
| Provider password material | Core/desktop formats accepted by `ProviderPasswordProtector` | Cloud `providers` | `CUTOVER.md` says hashes stay interchangeable with desktop. |
| Device pairing, refresh tokens, auth audit | API | Mobile SecureStore for refresh tokens | Access token is documented as memory-only in the mobile security module. That module file is dirty on the working tree; re-read the committed blob before relying on wording. |
| Tenant registry, SQL secrets, checkpoints | Sync service ProgramData files, DPAPI | None in the cloud API | Run history shown to Manager is in-process (`InMemorySyncStatusStore`). |
| Customer identity for verify-customer | CRM HTTP | Not stored as a local customer table in the API search performed for A01 | Failure mapping is a known deferred issue (ISSUE-015), not re-assessed here. |
| License | Core `SP_GetLicenseData` | Short-lived in-process cache in the worker | Unavailable and invalid both deny. A grace period is not current behavior. |

Cloud tables are EF-mapped in `ClinicDbContext` (clinical tables, lookups, `mobile_sync_outbox`, pairing, refresh tokens, memberships, `auth_audit_logs`). Migrations from `20260813124626_InitialBaseline` through `20261208220000_AddSessionRefreshTokens` are protected in the source register. Two later migrations have no Designer file (ISSUE-011).

Mobile schema version is 7 in `mobile-app/src/database/schema.ts`. Tables: `appointment_types`, `locations`, `provider_working_hours`, `patients`, `appointments`, `services`, `payments`, `recalls`. Migrations are steps in `mobile-app/src/database/migrations.ts`, not a migrations directory. Native files use SQLCipher. The web adapter is unencrypted, and web is not a production target.

## 5. Cross-project features

Canonical IDs live here. Project inventories record local entry points and do not restate this flow.

| ID | Feature | Status on baseline | Participants |
| --- | --- | --- | --- |
| XFEAT-001 | Device pairing | Implemented | Mobile `POST /api/auth/pair`; API `DevicePairingService`; table `device_pairings` |
| XFEAT-002 | Provider session | Implemented | Mobile login/refresh/logout; API `AuthService`; refresh token tables. Login is `[Authorize]`. |
| XFEAT-003 | Multi-clinic membership | Implemented | Mobile clinic list, switch, unpair; API membership service; per-clinic mobile database |
| XFEAT-004 | Mobile clinical sync | Implemented for eight tables | Mobile `synchronize`; API mobile pull and push. Tables: appointment types, locations, provider working hours, patients, appointments, services, payments, recalls. |
| XFEAT-005 | Mobile patient photos | Implemented | Mobile photo page helper; API `POST api/Sync/mobile/patient-photos` reads `persons` photo bytes |
| XFEAT-006 | Core to cloud clinical sync | Implemented, with gaps | Worker first sync and push; API core first-sync and core push. Push name list includes `customer_default_currencies` without a worker claim handler. |
| XFEAT-007 | Cloud to Core incremental sync | Partial | Worker pull then ack; API core pull and ack; SQL apply procedures for person, patient, appointment. Other mobile tables are not applied back to Core by a matching procedure in the package. |
| XFEAT-008 | Core person photos to cloud | Implemented | Worker background photo sync after first sync completes; API person-photo batch writes the person row. The worker start call is not awaited. |
| XFEAT-009 | CRM customer verification | Implemented | Sync service `GET api/auth/verify-customer`; API calls CRM. |
| XFEAT-010 | License gate | Implemented | Worker reads Core license data before a tenant run. No separate license server. |
| XFEAT-011 | Install and provision Core access | Implemented | Wizard, MSI, Burn, SQL package version 10. |
| XFEAT-012 | Local operations | Implemented | Scheduler, manual IPC trigger, Manager pages, file logs. Activity history is in memory. |

Sync run order inside `ClinicPullSyncEngine` on the baseline: establish a Clinic session if needed, open the ambient tenant scope, run first sync when its checkpoint is incomplete, start person photos without waiting once first sync has completed, pull, ack when pull returns changes, then push unless pull or ack stopped the run. A failed first sync does not skip incremental sync. The license check sits in the scheduler, not in that method. This order was taken from the committed engine and worker composition, not from the dirty architecture rewrite.

Default schedule values found in the scheduler: interval 2 minutes, maximum 4 concurrent tenants, idle backoff 5 minutes. Whether those numbers are requirements is unknown (REQ-Q-004).

## 6. Technology inventory

Direct names and versions below were read from project files on this baseline. `dotnet list package` and `npm ls` were not run. The transitive graph is not complete. Known advisory identifiers already recorded in `docs/maintenance/known-issues.md` are pointers for A03, not a new vulnerability analysis.

### 6.1 Shared toolchain

| Tool | Pin |
| --- | --- |
| .NET SDK | `10.0.402`, roll-forward disabled (`global.json`) |
| Backend TFM | `net9.0` (DEC-011) |
| Sync TFM | `net10.0` and `net10.0-windows` |
| WiX | 5.0.2 |
| Node / npm | 24.22.1 / 11.19.1 |
| Expo | `expo` and `expo-router` `~57.0.15` |
| React / React Native | 19.2.3 / 0.86.2 |
| TypeScript | `~6.0.3` (devDependency) |

### 6.2 Backend direct packages

| Project | Packages |
| --- | --- |
| Clinic.Api | `Microsoft.AspNetCore.Authentication.JwtBearer` 9.0.23, `Microsoft.AspNetCore.OpenApi` 9.0.23 |
| Clinic.Application | `FluentValidation` 12.1.1, `Microsoft.Extensions.Options.ConfigurationExtensions` 9.0.23, `System.IdentityModel.Tokens.Jwt` 8.14.0 |
| Clinic.Sync | `FluentValidation` 12.1.1, `Microsoft.Extensions.DependencyInjection` 9.0.23, `Microsoft.Extensions.Logging.Abstractions` 9.0.23 |
| Clinic.Infrastructure | `Microsoft.Data.SqlClient` 5.2.2, EF Core / SQL Server / Design / Tools 9.0.23 |
| Clinic.Tests | `Microsoft.AspNetCore.Mvc.Testing` 9.0.23, EF InMemory 9.0.23, Test SDK 17.14.1, xUnit 2.9.3, runner 3.1.4 |
| Clinic.Contracts, Clinic.Domain | No package references |

### 6.3 Sync-service direct packages

| Project | Packages |
| --- | --- |
| Sync | `Microsoft.Extensions.Logging.Abstractions` 10.0.12 |
| Worker | SqlClient 6.1.7; Hosting, Hosting.WindowsServices, Http, ProtectedData 10.0.12 |
| Management | AccessControl 5.0.0, ProtectedData 10.0.12, ServiceController 10.0.12 |
| Wizard | SqlClient 6.1.7, ODBC 10.0.12, AccessControl 5.0.0, ServiceController 10.0.12, BootstrapperApplicationApi 5.0.2 |
| Installer / Bundle | WiX SDK 5.0.2 plus Util, Bal, and Netfx extensions as referenced by the wixproj files |
| Tests | Test SDK 17.14.1, xUnit 2.9.3, runner 3.1.4; Worker tests also reference SqlClient and configuration/logging packages |

Bundle prerequisite recorded by discovery: .NET desktop runtime 10.0.9, which is not the same version as SDK 10.0.402. Whether that skew is intentional is unknown.

### 6.4 Mobile direct dependencies

Runtime libraries include WatermelonDB `^0.28.0`, TanStack Query `^5.101.4`, Zustand `^5.0.15`, Axios `^1.19.0`, NativeWind `^4.2.7`, Tailwind 3.4, i18next `^26.4.2`, React Hook Form, Reanimated 4, screens, gesture handler, pager view, calendars, gifted charts, expo-sqlite, expo-secure-store, expo-camera, expo-local-authentication, and expo-screen-capture. Versions are the ranges in `mobile-app/package.json`. `babel-preset-expo`, NativeWind, Tailwind, and the Tailwind Prettier plugin are dependencies rather than devDependencies. DevDependencies are the decorator plugin, React types, ESLint 9, `eslint-config-expo`, and TypeScript.

`mobile-app/package-lock.json` is the generated transitive lock and is excluded from source review. It was not expanded in A01.

### 6.5 Persistence and host technologies

| Store | Technology |
| --- | --- |
| Cloud clinic data | SQL Server via EF Core 9 |
| Core clinic data | SQL Server via stored procedures installed by the sync service |
| Mobile clinic data | WatermelonDB on SQLite, SQLCipher for iOS and Android |
| Mobile secrets | expo-secure-store. Non-native fallback is `sessionStorage` (ISSUE-044). |
| Sync secrets and tenant files | DPAPI and ProgramData files |
| Sync run history | Process memory |

### 6.6 CI

| Workflow | Runner | What it does | What it does not do |
| --- | --- | --- | --- |
| `.github/workflows/backend-api.yml` | `ubuntu-latest` | Debug and Release build, `dotnet test` of Clinic.Tests, NuGet audit | Deploy. SQL benchmark and integration opt-ins are asserted unset. |
| `.github/workflows/sync-service.yml` | `windows-latest` | Four test projects, Manager Release build, NuGet audit | Install, SQL provisioning. Destructive opt-ins asserted unset. |
| `.github/workflows/sync-service-installer.yml` | `windows-latest`, manual | Release bundle compile and checksum | Tests, SQL, install, release publish. Signing secrets are optional. |
| `sync-service/.github/workflows/installer.yml` | Not loaded by GitHub from a nested directory | Older workflow text | The root installer workflow is the active one (ISSUE-024, SS-DEC-009). |
| `.github/workflows/mobile-app.yml` | `ubuntu-latest` | `npm ci --engine-strict`, typecheck, hardening tests, i18n check, lint baseline, `npm audit` | Native Android/iOS builds, EAS, store publish. |

Scripts: `.github/scripts/Assert-CiOptInsUnset.ps1`, `.github/scripts/Invoke-NuGetVulnerabilityAudit.ps1`.

Historical test and audit results in `docs/maintenance/known-issues.md` and the project cleanup plans were not re-executed. They belong to earlier commits (`c505aba451167b10153895d16a87e48b7c06ffef` for the backend assessment, `c9caaf1bdb14d8c09ec5fef8107601f83f52f1d8` cited by the sync engineering architecture). They are reported evidence, not an A01 baseline run.

## 7. Documentation discrepancies

| Topic | Documents | Implementation on `1c77f210` |
| --- | --- | --- |
| Sync engine shape | Committed `Synchronization-Service-Architecture.md` speaks of a reusable engine and of recovery state that can resume interrupted work. | Engine is `ClinicPullSyncEngine` inside the Worker. Run history is in memory. First-sync and photo checkpoints are files. |
| Tenant API key | Committed `Tenant-Registry.md`: cloud tenants must have `clinic-api-secret.bin`; incomplete tenants are skipped; no shared appsettings API key fallback. | `TenantClinicSettingsResolver` falls back to host `Clinic:ApiKey`. SS-DEC-011 says keep that fallback until policy is verified. ISSUE-023. |
| Working copies of those two docs | Dirty on the discovery date. The working architecture text uses `ClinicSyncEngine` and `CoreFirstSyncOrchestrator`. | Those types are untracked. The committed files and the index still contain `ClinicPullSyncEngine` and `CoreFirstSyncSyncOrchestrator`. |
| Backend assessment | `backend-api/docs/maintenance/codebase-assessment.md` is historical at `c505aba`. It describes older project references and says there is no `.editorconfig`. | Current csproj references include Contracts from Sync, Infrastructure, and Tests. `backend-api/.editorconfig` exists. The cleanup plan says to keep the assessment historical. |
| API smoke test | `deploy/windows-server-2022.md` tells the operator to open `https://mobile.dentrooper.com/` or a health route. | `Program.cs` maps controllers only. `GET api/Sync` is authorized and returns an empty body. |
| Mobile architecture vs folders | Architecture says auth screens live under `components/auth`. | That directory was not present. Login and QR UI are under `components/app` and the route files. FE-DEC-005 makes extraction conditional. |
| Mobile assessment vs package | Assessment dated 2026-12-13 says `typecheck`, `lint:ci`, and `engines` are missing, and that EditorConfig is absent. | `package.json` now has those scripts and engines. `mobile-app/.editorconfig` exists. |
| `CLAUDE.md` | Project structure still says to remove it during integration. | The file is not in `git ls-files`. |
| Mobile README | Still an Expo starter, including `npm run reset-project`. | `scripts/reset-project.js` is not tracked. README is also dirty on the working tree. |
| Token stylesheet comment | `generated-colors.css` says it is generated from `src/tokens/colors.js`. | `colors.js` is tracked. Regeneration was not run. |
| Permission hook | `IsPermissionAllowed` returns true for any authenticated principal. `CUTOVER.md` calls this a future hook. | Matches the stub. Not a hidden second implementation. |
| Core push currency table | Worker `SyncTableNames.CorePush` includes `customer_default_currencies`. | No claim handler and no SQL script for that table. ISSUE-028. |

## 8. Source-file classification

Registers use the header required by `docs/audit/assessment-standards.md`. Every row has `review_status=pending`. Inventory is not substantive review.

| Register | Rows |
| --- | --- |
| `backend-api/docs/audit/source-file-register.csv` | 587 |
| `sync-service/docs/audit/source-file-register.csv` | 418 |
| `mobile-app/docs/audit/source-file-register.csv` | 605 |
| `docs/audit/source-file-register.csv` | 18 root files (governance, CI, SDK pin) |

| Eligibility | Count | Meaning for later phases |
| --- | ---: | --- |
| eligible | 1,452 | Handwritten source, tests, scripts, localization, configuration, build, CI, and installer authoring. Substantive review denominator. Reviewed in A01: 0. |
| protected | 115 | EF migrations and generated EF metadata, SQL package and its manifests, mobile `LICENSE`. Architectural and contract review remains obligatory. Not in the eligible fraction. |
| excluded | 61 | Documentation, images, generated lockfile and generated styles, placeholders. Classified only. |

Per-project eligible / protected / excluded: backend 515 / 59 / 13; sync service 352 / 55 / 11; mobile 578 / 1 / 26; root 7 / 0 / 11.

No tracked path remained `unclassified`. Responsibilities in the CSV are classification labels, not file reviews. Dependencies, findings, recommendation IDs, and dispositions are empty on purpose.

## 9. Concurrent work

Recorded from `git status --porcelain` while the registers were regenerated on 2026-12-17. Do not reset or stash this tree.

Sync service, in addition to documentation edits (`Synchronization-Service-Architecture.md`, `Tenant-Registry.md`, `tests/LifecycleTestMatrix.md`, untracked `docs/maintenance/implementation-plan.md`):

- Deleted in the working tree, still in the index: `ClinicPullSyncEngine.cs`, `CoreFirstSyncSyncOrchestrator.cs`, `ICoreFirstSyncSyncOrchestrator.cs`, `CoreFirstSyncSyncResult.cs`, and the matching test files.
- Untracked replacements: `ClinicSyncEngine.cs`, `CoreFirstSyncOrchestrator.cs`, `ICoreFirstSyncOrchestrator.cs`, `CoreFirstSyncResult.cs`, photo interfaces, `NoOpPersonPhotoSyncOrchestrator.cs`, pull/ack result types, and renamed tests.
- Other dirty Worker, Wizard, and test files, including `Program.cs` and `CoreAuthSessionService.cs`.

This matches SS-DEC-007 (rename engine, first-sync, and photo symbols when compatibility holds). A01 does not judge whether the uncommitted rename is equivalent.

Mobile working tree is also dirty: `README.md`, `docs/maintenance/implementation-plan.md`, several `src/components/ui/*` files, `src/security/MODULE.md`, and auth helpers/tests (`pairPayload.ts`, `sessionUser.ts`, and nearby tests). Those paths need revalidation before A02 treats working-tree text as baseline behavior.

Untracked audit deliverables from this phase are expected and are not product changes.

## 10. Coverage, access limits, and revalidation

Inspected for this inventory: solution files, project manifests, both API controllers, sync HTTP client paths, mobile schema and HTTP client, deploy and CI workflows, engineering architecture and project-structure documents, cleanup decision tables, `CUTOVER.md`, and `git ls-files -s` for every tracked path. Feature entry points were traced at type and route level. Individual methods, SQL bodies, and UI components were not substantively reviewed.

Not accessed:

- A running Core database, CRM, IIS host, or production tenant.
- Installer execution, service registration, and SQL provisioning.
- Builds, tests, NuGet audit, npm audit, and Expo export. Not run in A01.
- Full transitive dependency graphs.
- Commit history beyond the baseline commit, the two assessment SHAs cited by existing docs, and the dirty-tree file list.

Revalidate before A02 conclusions are treated as stable:

- Every path in section 9.
- Committed versus working sync architecture and tenant-registry documents.
- Whether `POST api/auth/login` is always preceded by a device token in production builds.
- Case-insensitive routing between `api/Sync` and `api/sync` on the IIS host.
- Bundle desktop runtime 10.0.9 versus SDK 10.0.402.
- Historical test totals from pre-baseline assessments.

## 11. Related registers

- Requirements: [requirements-register.md](requirements-register.md)
- Decisions: [decision-register.md](decision-register.md)
- Features: `backend-api/docs/audit/feature-inventory.md`, `sync-service/docs/audit/feature-inventory.md`, `mobile-app/docs/audit/feature-inventory.md`
- Progress: [progress.md](progress.md)
