# Backend feature inventory

Baseline: `1c77f210efce67a46ec084567cdc450c8c580f3a`. Discovery date: 2026-12-17.

Cross-project flows are canonical in [ecosystem inventory](../../../docs/audit/ecosystem-inventory.md). This file records the API's entry points. Status `partial` means a path exists and a documented or observed gap remains. No feature was substantively reviewed.

Tests were not run. The historical Clinic.Tests result (345 passed, 1 failed, 1 skipped) is from the cleanup plan's earlier baseline, not from this commit.

## 1. HTTP and host

| ID | Feature | Status | Entry | Owner | Data | Cross-project |
| --- | --- | --- | --- | --- | --- | --- |
| FEAT-BE-001 | CRM customer verify | implemented | `GET api/auth/verify-customer`, `AuthController.VerifyCustomer` | `CoreCustomerAuthService`, `CrmCustomerValidationClient` | CRM HTTP. No local customer table found. | XFEAT-009 |
| FEAT-BE-002 | Provider login | implemented | `POST api/auth/login`, `[Authorize]` | `AuthService.LoginAsync` | `providers`, refresh-token tables | XFEAT-002. Depends on an existing principal. |
| FEAT-BE-003 | Refresh | implemented | `POST api/auth/refresh` | `AuthService.RefreshAsync` | refresh-token tables | XFEAT-002. Also called by the sync service. |
| FEAT-BE-004 | Logout | implemented | `POST api/auth/logout` | `AuthService.LogoutAsync` | refresh-token tables | XFEAT-002. Anonymous. No auth rate-limit attribute on this action. |
| FEAT-BE-005 | Device pairing | implemented | `POST api/auth/pair` | `DevicePairingService` | `device_pairings` | XFEAT-001 |
| FEAT-BE-006 | Current user | implemented | `GET api/auth/me` | `AuthService.GetCurrentUserAsync` | provider and role data | XFEAT-002 |
| FEAT-BE-007 | Clinic list, switch, unpair | implemented | `GET api/auth/clinics`, `POST api/auth/switch-clinic`, `POST api/auth/unpair-clinic` | `AuthService` as `IClinicMembershipService` | `provider_clinic_memberships`, `device_pairings` | XFEAT-003 |
| FEAT-BE-008 | Auth audit | implemented | `EfAuthAuditService`, decorated from `Program.cs` | Infrastructure audit, API decorator | `auth_audit_logs` | Persistence failures are swallowed (ISSUE-010). Not re-assessed. |
| FEAT-BE-009 | Access tokens | implemented | `JwtTokenService` | Application security | `Jwt` configuration | Shared by mobile and core sync auth. Development settings contain a local secret (ISSUE-007). Value not copied. |
| FEAT-BE-010 | Password verification | implemented | `ProviderPasswordProtector` | Application crypto | `providers` | REQ-005. Legacy formats remain accepted. |
| FEAT-BE-011 | Empty sync probe | implemented, purpose unknown | `GET api/Sync`, `SyncController.Get` | API | none | REQ-Q-016. Returns `Ok()` with no body. |
| FEAT-BE-012 | Rate limiting | implemented | `ClinicRateLimiter` | API | none. Limits default in code. `RateLimiting:*` keys are not in committed appsettings. | Auth 30/min, authenticated sync 600/min, anonymous sync 30/min, as read from the limiter. Not confirmed as requirements. |
| FEAT-BE-013 | OpenAPI | partial | `Program.cs` maps OpenAPI in Development only | API | none | No published contract file was found in the repo. |
| FEAT-BE-014 | Permission checks | planned stub | `MobileSyncAuthorizationService.IsPermissionAllowed` | Application | none | Returns true when the principal is authenticated. `CUTOVER.md`. REQ-Q-017. |
| FEAT-BE-015 | IIS publish | documented and scripted | `deploy/publish-iis.ps1`, `IIS-Mobile.pubxml` | API host | SQL connection from the server environment | REQ-006, REQ-I-010. CI does not deploy. |

## 2. Sync engine

Registration: `Clinic.Sync` `AddSyncInfrastructure`. Table name constants: `SyncTableNames`, `MobileSyncTableNames`.

| ID | Feature | Status | Entry | Owner | Data | Cross-project |
| --- | --- | --- | --- | --- | --- | --- |
| FEAT-BE-016 | Core push | implemented | `POST api/Sync/core/push`, `CorePushSyncOrchestrator` | Sync plus Infrastructure repositories | Eighteen names in the push registry: blood types, genders, locations, currencies, customer default currencies, titles, appointment types, service statuses, payment methods, payment types, persons, providers, provider working hours, patients, appointments, services, payments, recalls | XFEAT-006. Repositories are assembly-scanned (DEC-006). |
| FEAT-BE-017 | Core first sync | implemented | `POST api/Sync/core/first-sync`, `CoreFirstSyncOrchestrator` | Sync | Same push pipeline, bulk persist. Idempotency receipts in `FirstSyncBatchReceipts` (process memory). | XFEAT-006. REQ-Q-012. |
| FEAT-BE-018 | Core person photos | implemented | `POST api/Sync/core/person-photos` | `PersonPhotoBatchRepository` directly, not `ICoreSyncService` | `persons.ProfilePhoto` and `ProfilePhotoUpdatedAt` | XFEAT-008. DEC-003 defers a port. Batch bounds live in code (REQ-I-004). |
| FEAT-BE-019 | Core pull | partial | `POST api/Sync/core/pull`, `CorePullSyncOrchestrator` | Sync | `mobile_sync_outbox` plus persons, patients, appointments | XFEAT-007. Other synced entities are not in `CorePullTableMap`. |
| FEAT-BE-020 | Core ack | partial | `POST api/Sync/core/ack`, `CoreAckSyncOrchestrator` | Sync | Same three entity types and the outbox | XFEAT-007. Missing batch uses `ACK_BATCH_NOT_FOUND`. |
| FEAT-BE-021 | Mobile pull | implemented | `POST api/Sync/mobile/pull`, `MobilePullSyncOrchestrator` | Sync | Eight mobile tables | XFEAT-004. Scope enum `MobileSyncScope`: full clinic and provider panel. |
| FEAT-BE-022 | Mobile push | implemented | `POST api/Sync/mobile/push`, `MobilePushSyncOrchestrator` | Sync | Same eight tables | XFEAT-004. Validator text omits `provider_working_hours` while the handler exists (ISSUE-003). |
| FEAT-BE-023 | Mobile patient photos | implemented | `POST api/Sync/mobile/patient-photos` | `MobilePatientPhotoRepository` | Person photo bytes via patients | XFEAT-005. DEC-003. |

`SyncEntityType` includes `Role` and `ProviderLocation`, which discovery did not find used. It does not include gender, title, or customer default currency, which are push tables. EF has `roles` and no `provider_locations` table. ISSUE-012. Not a feature by itself.

## 3. Persistence features that are not separate HTTP products

| ID | Feature | Status | Evidence |
| --- | --- | --- | --- |
| FEAT-BE-024 | Clinic SQL schema | implemented | `ClinicDbContext`, migrations `20260813124626_InitialBaseline` through `20261208220000_AddSessionRefreshTokens`. Protected files. Two migrations lack Designer files (ISSUE-011). |
| FEAT-BE-025 | Seeded roles | implemented | `roles` and provider role id. Not a mobile sync table. |
| FEAT-BE-026 | Session refresh tokens | implemented | Migration `AddSessionRefreshTokens` and `SessionRefreshTokenService`. |

Connection string `ConnectionStrings:DefaultConnection` is required at startup and is absent from committed appsettings, matching the deploy instruction to set it on the server.

## 4. Planned work named by decisions, not by product screens

| ID | Item | Status | Source |
| --- | --- | --- | --- |
| FEAT-BE-027 | Move remaining public wire types into `Clinic.Contracts` where unblocked | planned cleanup | DEC-002 |
| FEAT-BE-028 | Invert API photo repository dependencies | deferred | DEC-003 |
| FEAT-BE-029 | Real permission catalog | deferred stub | `CUTOVER.md`, FEAT-BE-014 |
| FEAT-BE-030 | .NET 10 API | rejected | DEC-011. Not a planned feature. |

## 5. Tests that name these features

`tests/Clinic.Tests` folders: `Auth`, `Contracts`, `Engine`, `Infrastructure`, `Performance`, `Security`, `Sync`. Contract and engine tests cover auth, core push/first-sync/pull/ack, mobile sync, and photos. `SqlServerFirstSyncBenchmark` is skipped unless `CLINIC_SYNC_BENCHMARK_CONNECTION` is set. `PersonPhotoSqlServerWorkflowTests` is not skipped and recreates a local database (ISSUE-008). Do not run it without isolation.

The failing historical test is `Payment_MissingRequiredCurrency_SkipsTheRow` (ISSUE-001). It was not re-run on this SHA.

## 6. Gaps

- No health endpoint, despite the deploy smoke-test wording.
- No clinical CRUD outside sync and auth. The API is not a general clinic REST surface.
- Photo writes and photo reads bypass the sync service interfaces (DEC-003).
- First-sync idempotency is process-local.
- `customer_default_currencies` is a core push table on the API. The worker does not claim it (sync inventory FEAT-SS-019).
