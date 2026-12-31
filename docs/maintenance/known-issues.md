# Known Issues and Deferred Findings

This register tracks findings discovered during structural cleanup. Recording an issue does not authorize remediation. Avoid including credentials, patient information or sensitive exploit details; report sensitive findings through an appropriate restricted channel.

ISSUE-001 through ISSUE-069 are the register. Thirteen are Remediated: ISSUE-006, ISSUE-015, ISSUE-024, ISSUE-027, ISSUE-030, ISSUE-039, ISSUE-045, ISSUE-049, ISSUE-060, ISSUE-061, ISSUE-065, ISSUE-068, and ISSUE-069. The rest are Deferred. The ISSUE-000 block at the bottom is the copy template, not an open issue. These findings stay deferred until a separate remediation task is authorized.

Findings below were recorded during the backend assessment. See `backend-api/docs/maintenance/codebase-assessment.md` for the structural findings recorded there.

Findings recorded during the synchronization-service assessment begin at ISSUE-017. See `sync-service/docs/maintenance/codebase-assessment.md` for the structural findings recorded there.

Findings recorded during the mobile application assessment begin at ISSUE-030. See `mobile-app/docs/maintenance/codebase-assessment.md` for the structural findings recorded there.

## Urgent security notes

A High NuGet advisory was reported for a transitive package used by the backend. Details are in ISSUE-004. Dependency upgrades require a separate authorized remediation task.

A local photo-workflow test recreates a dedicated database on the developer machine. Details are in ISSUE-008. No production credentials or patient data are recorded here.

A High NuGet advisory was reported for a transitive package used by the synchronization service. Details are in ISSUE-019. Dependency upgrades require a separate authorized remediation task.

A local synchronization-service photo-workflow test recreates a dedicated database on the developer machine. Details are in ISSUE-017. Lifecycle integration tests can write ProgramData. Details are in ISSUE-018.

Critical and High npm advisories were reported for mobile-app dependencies. Details are in ISSUE-032. Dependency upgrades require a separate authorized remediation task.

## ISSUE-001 — Core push payment test expects errors for skipped missing-currency rows

- Project: backend-api
- Location (relative path and symbol/line): `tests/Clinic.Tests/Engine/CorePushEngineTests.cs` `Payment_MissingRequiredCurrency_SkipsTheRow` line 888; `src/Clinic.Infrastructure/Repositories/Sync/Core/Push/CorePushSyncPaymentRepository.cs`
- Category: Bug
- Severity: Medium
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Backend codebase assessment (BE-025)



### Description

The baseline test run failed because the test expected payment error codes after a missing required currency. Current payment persistence records missing foreign keys as warnings and can create missing currency rows before validation.

### Evidence (sanitized)

`dotnet test` result: Failed `Payment_MissingRequiredCurrency_SkipsTheRow` with `Assert.NotEmpty()` on error codes. Assessment finding BE-025.

### Potential impact

The CI test baseline is red. Cleanup verification must treat this failure as pre-existing.

### Suggested follow-up or investigation

Authorize a separate remediation task to decide whether the test expectation or the payment skip/create behavior is authoritative.

### Related references

BE-025, BE-035

## ISSUE-002 — Core push validation message contains a spelling error

- Project: backend-api
- Location (relative path and symbol/line): `src/Clinic.Sync/Core/Push/Validation/CorePushRequestPayloadValidator.cs`
- Category: Bug
- Severity: Low
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Backend codebase assessment (BE-026)



### Description

The empty-changes validation message contains `ar least` instead of `at least`. The message is client-visible.

### Evidence (sanitized)

Validator text: `changes must contain ar least one table.`

### Potential impact

Clients or logs may surface the misspelled message. Changing it is a contract-text change.

### Suggested follow-up or investigation

Correct the message only in an authorized remediation task.

### Related references

BE-026

## ISSUE-003 — Mobile push supported-table message omits provider working hours

- Project: backend-api
- Location (relative path and symbol/line): `src/Clinic.Sync/Mobile/Push/Validation/MobilePushRequestPayloadValidator.cs`
- Category: Bug
- Severity: Low
- Confidence: Suspected
- Status: Deferred
- Discovered during: Backend codebase assessment (BE-027)



### Description

The invalid-table message lists supported mobile tables and omits `provider_working_hours`, while `MobileSyncTableNames` includes that table.

### Evidence (sanitized)

Validator message lists appointment types, locations, patients, appointments, services, payments, and recalls.

### Potential impact

Clients may receive incomplete guidance when a table name is rejected.

### Suggested follow-up or investigation

Confirm whether the message is part of the public contract, then correct it in a remediation task if needed.

### Related references

BE-027

## ISSUE-004 — High NuGet advisory on transitive cryptography package

- Project: backend-api
- Location (relative path and symbol/line): `src/Clinic.Api/Clinic.Api.csproj`, `tests/Clinic.Tests/Clinic.Tests.csproj`; transitive `Microsoft.Bcl.Cryptography` 10.0.2
- Category: Security
- Severity: High
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Backend codebase assessment (BE-028)



### Description

The repository NuGet audit reported a High advisory for a transitive package. Advisory identifier is recorded without exploit details.

### Evidence (sanitized)

Audit reported GHSA-jhxf-6qff-p2jg against `Microsoft.Bcl.Cryptography` 10.0.2.

### Potential impact

The dependency may carry a known vulnerability until a reviewed upgrade is authorized. Cleanup protocol CL-007 forbids dependency changes.

### Suggested follow-up or investigation

Authorize a separate dependency remediation task and re-run the audit afterwards.

### Related references

BE-028

## ISSUE-005 — Provider password verification accepts legacy hash formats

- Project: backend-api
- Location (relative path and symbol/line): `src/Clinic.Application/Security/Crypto/ProviderPasswordProtector.cs`, `DesktopOperateurPassword.cs`
- Category: Security
- Severity: Medium
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Backend codebase assessment (BE-029)



### Description

Password verification accepts legacy desktop and Core hash formats so credentials remain interchangeable with the desktop application.

### Evidence (sanitized)

The verifier iterates legacy algorithms and desktop hash formats. `CUTOVER.md` documents interchangeability as a current requirement.

### Potential impact

Weaker legacy hashes remain valid by design. Changing verification would alter authentication behavior.

### Suggested follow-up or investigation

Review in a dedicated security remediation task. Do not change hashing during cleanup.

### Related references

BE-029

## ISSUE-006 — Provider login updates load rows by provider id only

- Project: backend-api
- Location (relative path and symbol/line): `src/Clinic.Infrastructure/Repositories/Auth/AuthProviderRepository.cs` `UpdateLoginSuccessAsync`, `UpdateLoginFailureAsync`, `UpdatePasswordHashAsync`
- Category: Security
- Severity: Medium
- Confidence: Confirmed
- Status: Remediated
- Discovered during: Backend codebase assessment (BE-030)



### Description

Login success, login failure, and password-hash updates look up a provider by id without a `CustomerId` predicate. Reads used for authentication do filter by customer.

### Evidence (sanitized)

Update methods query `Providers` by `item.Id == providerId` only.

### Potential impact

If provider ids were ever reused across customers, a write could target the wrong tenant row. Current ids are usually customer-qualified.

### Suggested follow-up or investigation

Confirm identifier uniqueness, then add tenant predicates only in an authorized remediation task.

### Remediation evidence

Recorded 2026-12-24 during Authentication Refactoring — Phase 5. `IAuthProviderRepository.UpdateLoginSuccessAsync` and `UpdateLoginFailureAsync` (and `AuthProviderRepository`) now require `Guid customerId` and filter by `item.CustomerId == customerId && item.Id == providerId`. Unreferenced `UpdatePasswordHashAsync` was removed.

### Related references

BE-030

## ISSUE-007 — Development JWT secret is committed

- Project: backend-api
- Location (relative path and symbol/line): `src/Clinic.Api/appsettings.Development.json`
- Category: Security
- Severity: Low
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Backend codebase assessment (BE-031)



### Description

The development settings file contains a local JWT secret placeholder. Production settings leave the secret empty and expect environment configuration.

### Evidence (sanitized)

Development settings include a non-empty local secret value. The value is not repeated here.

### Potential impact

The development secret must not be reused outside local development.

### Suggested follow-up or investigation

Review secret handling in a security task. Do not change configuration during cleanup.

### Register note (2026-12-24)

Authentication Refactoring — Phase 5 added `JwtOptionsValidator.ContainsDevelopmentPlaceholder` and a startup `IHostEnvironment` check (`ClinicAuthenticationExtensions.AddClinicAuthentication`) that refuses to start outside `Development`/`Testing` when `Jwt:CoreSigningKey` or `Jwt:DeviceSigningKey` contains development placeholder markers (`dev-only-`, `change-in-production`, `changeme`, `replace-me`, `placeholder`). `appsettings.Development.json` retains local-only development keys, so this entry stays Deferred as an operational hygiene note.

### Related references

BE-031

## ISSUE-008 — Photo workflow test recreates a local SQL database without an opt-in guard

- Project: backend-api
- Location (relative path and symbol/line): `tests/Clinic.Tests/Contracts/PersonPhotoSqlServerWorkflowTests.cs` `SqlServerPhotoFactory`
- Category: Security
- Severity: Medium
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Backend codebase assessment (BE-032)



### Description

The photo workflow test connects to local SQL Server, drops and recreates a dedicated database, and runs as part of the default test suite.

### Evidence (sanitized)

The factory uses `Server=localhost` and database name `Dentrooper360_Mobile_PhotoTest`. CI comments mention SQL opt-in variables that this test does not read.

### Potential impact

A default `dotnet test` mutates a local database. The target is a dedicated test database name, not a production catalog, but the operation is destructive.

### Suggested follow-up or investigation

Add an explicit opt-in or skip guard in a later test-infrastructure task.

### Related references

BE-032, BE-022

## ISSUE-009 — First-sync batch receipts are stored in process memory

- Project: backend-api
- Location (relative path and symbol/line): `src/Clinic.Sync/Common/FirstSyncBatchReceipts.cs`
- Category: Technical debt
- Severity: Medium
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Backend codebase assessment (BE-033)



### Description

First-sync idempotency receipts are kept in a process-local concurrent dictionary so a retried batch id can return the earlier result.

### Evidence (sanitized)

`FirstSyncBatchReceipts` stores receipts in memory for the current process.

### Potential impact

A retry that reaches another process or a recycled process would not see the earlier receipt.

### Suggested follow-up or investigation

Evaluate durable idempotency in a later reliability task. Do not change retry behavior during cleanup.

### Related references

BE-033

## ISSUE-010 — Auth audit persistence failures are swallowed

- Project: backend-api
- Location (relative path and symbol/line): `src/Clinic.Infrastructure/Security/Audit/EfAuthAuditService.cs` `RecordAsync`
- Category: Technical debt
- Severity: Medium
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Backend codebase assessment



### Description

If writing an auth audit row fails, the service logs the error and returns so the auth flow can continue.

### Evidence (sanitized)

`RecordAsync` catches persistence exceptions, logs them, and returns.

### Potential impact

Authentication can succeed without a durable audit record.

### Suggested follow-up or investigation

Decide the required audit failure policy in a later reliability task.

### Related references

Assessment section 16

## ISSUE-011 — Later EF migrations are missing Designer files

- Project: backend-api
- Location (relative path and symbol/line): `src/Clinic.Infrastructure/Persistence/Migrations/20261128180000_AddPersonProfilePhotoUpdatedAt.cs`, `20261208220000_AddSessionRefreshTokens.cs`
- Category: Technical debt
- Severity: Low
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Backend codebase assessment (BE-023)



### Description

Two later migrations have no accompanying Designer file, unlike earlier migrations.

### Evidence (sanitized)

Designer file listing does not include those two migrations.

### Potential impact

Generated migration metadata is inconsistent. Migrations are a protected compatibility boundary.

### Suggested follow-up or investigation

Inspect with EF tooling in a later maintenance task. Do not edit migrations during cleanup.

### Related references

BE-023

## ISSUE-012 — Unused domain enum members remain declared

- Project: backend-api
- Location (relative path and symbol/line): `src/Clinic.Domain/Enums/SyncOperationSource.cs`, `src/Clinic.Domain/Enums/SyncEntityType.cs` `ProviderLocation`
- Category: Technical debt
- Severity: Low
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Backend codebase assessment (BE-017)



### Description

`SyncOperationSource` and `SyncEntityType.ProviderLocation` are declared and unused in the backend.

### Evidence (sanitized)

Repository search found declarations only.

### Potential impact

Unused domain surface remains. Enum numeric values can be persistence-sensitive.

### Suggested follow-up or investigation

Confirm no stored values or external consumers before any later removal.

### Related references

BE-017

## ISSUE-013 — Permission hook currently allows any authenticated principal

- Project: backend-api
- Location (relative path and symbol/line): `src/Clinic.Application/Security/Authorization/MobileSyncAuthorizationService.cs` `IsPermissionAllowed`
- Category: Architecture
- Severity: Low
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Backend codebase assessment



### Description

`IsPermissionAllowed` returns true for any authenticated principal. Comments describe it as a future RBAC hook.

### Evidence (sanitized)

The method ignores the permission code and returns the authentication state.

### Potential impact

Fine-grained permission checks are not enforced yet. This matches the documented current phase.

### Suggested follow-up or investigation

Implement RBAC only as a later authorized feature task.

### Related references

Assessment section 16

## ISSUE-014 — Baseline test suite has one failure and one analyzer warning

- Project: backend-api
- Location (relative path and symbol/line): `tests/Clinic.Tests/Auth/DevicePairingServiceTests.cs` line 176; `tests/Clinic.Tests/Engine/CorePushEngineTests.cs` line 888
- Category: Test gap
- Severity: Medium
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Backend codebase assessment (BE-035)



### Description

The current baseline is not fully green. One test fails, and one xUnit analyzer warning is emitted during build.

### Evidence (sanitized)

Debug and Release builds reported `xUnit2031`. The CI test command reported 345 passed, 1 failed, 1 skipped.

### Potential impact

Cleanup verification must compare against this baseline rather than an assumed all-pass suite.

### Suggested follow-up or investigation

Fix the failing test or production mismatch only in a remediation task. Do not suppress the warning during cleanup.

### Related references

BE-025, BE-034, BE-035

## ISSUE-015 — CRM validation maps transport failures to invalid customer

- Project: backend-api
- Location (relative path and symbol/line): `src/Clinic.Infrastructure/Crm/CrmCustomerValidationClient.cs` `ValidateAsync`
- Category: Technical debt
- Severity: Low
- Confidence: Confirmed
- Status: Remediated
- Discovered during: Backend codebase assessment



### Description

CRM HTTP failures, timeouts, and JSON errors are returned as an invalid-customer result.

### Evidence (sanitized)

Catch blocks for request, timeout, and JSON failures return `CrmCustomerValidationResult.Invalid()`.

### Potential impact

A temporary CRM outage can be presented as an invalid customer.

### Suggested follow-up or investigation

Review failure classification in a later reliability task.

### Related references

Assessment section 16

### Remediation evidence

Recorded 2026-12-24 during Authentication Refactoring — Phase 4, by maintainer decision. `CrmCustomerValidationClient.ValidateAsync` now returns `CrmCustomerValidationResult.Unavailable()` for transport failures, timeouts, unparseable or empty bodies, non-success statuses other than 404, and CRM 401/403 (rejected platform key). A CRM 404 remains `Invalid()`. `CoreCustomerAuthService.VerifyAsync` and `DevicePairingService.PairAsync` return `503 CUSTOMER_VALIDATION_UNAVAILABLE`; pairing does not count it as a failed attempt. The Windows Sync Service treats that code as transient and keeps stored credentials. Tests: `CrmCustomerValidationClientTests`, `CoreCustomerAuthServiceTests.VerifyAsync_Returns503WhenCrmIsUnavailable`, `DevicePairingServiceTests.PairAsync_ReturnsRetryableErrorWithoutCountingFailureWhenCrmIsUnavailable`.

## ISSUE-016 — Authenticated GET /api/sync returns an empty success response

- Project: backend-api
- Location (relative path and symbol/line): `src/Clinic.Api/Controllers/SyncController.cs` `Get`
- Category: Technical debt
- Severity: Low
- Confidence: Suspected
- Status: Deferred
- Discovered during: Backend codebase assessment (BE-040)



### Description

`GET /api/sync` returns `Ok()` with no payload. Its operational purpose is not documented.

### Evidence (sanitized)

The action is authorized and returns an empty success result.

### Potential impact

An undocumented endpoint remains part of the HTTP surface.

### Suggested follow-up or investigation

Confirm whether any client or monitor depends on this route before later removal.

### Related references

BE-040

## ISSUE-017 — Photo workflow test recreates a local SQL database without an opt-in guard

- Project: sync-service
- Location (relative path and symbol/line): `sync-service/tests/Dentrooper360SyncService.Tests/PersonPhotoSqlServerWorkflowTests.cs` `CreateDatabaseAsync`
- Category: Security
- Severity: Medium
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Synchronization service codebase assessment (SS-030)

### Description

The photo workflow test connects to local SQL Server, drops and recreates a dedicated database, and is part of the default Worker test project. The assessment excluded this test from the safe baseline.

### Evidence (sanitized)

The factory uses local SQL Server and database name `Dentrooper360_Core_PhotoTest`. CI comments mention `D360_RUN_SQLSERVER_TESTS`, which this test does not read.

GitHub Actions run [50041005695](https://github.com/vGybs137/Dentrooper360MobileProject/actions/runs/50041005695) on `e93c9e659d5be5d7cd9882c9b323a52b9681e920` executed this test. It failed at `Fifty_thousand_persons_sync_photos_and_resume_after_a_failed_batch` line 34 with `Microsoft.Data.SqlClient.SqlException` error 40 (Named Pipes Provider) while opening `Server=localhost`. The Worker result was Failed 1, Passed 162, Total 163. The stack stops at `CreateDatabaseAsync` before `DROP DATABASE`. On that runner the catalog was not dropped. The connection string and the drop/create statements are unchanged from the pre-standardization baseline `70c45fbed38f695a8ae7c6b9e410c3417c3f55fc`. The standardization diff of this file is usings, `sealed`, and `Start` to `StartAsync`. Status remains Deferred. The missing skip is ISSUE-048.

### Potential impact

A default `dotnet test` of the Worker tests can mutate a local database. The target is a dedicated test database name, not a production catalog, but the operation is destructive.

### Suggested follow-up or investigation

Add an explicit opt-in or skip guard in a later test-infrastructure task. Do not change test behavior during cleanup.

### Related references

SS-030, SS-021

## ISSUE-018 — Lifecycle integration tests write ProgramData and attempt SQL provisioning

- Project: sync-service
- Location (relative path and symbol/line): `sync-service/tests/Dentrooper360SyncService.Wizard.Tests/LifecycleIntegrationTests.cs`
- Category: Test gap
- Severity: Medium
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Synchronization service codebase assessment (SS-031)

### Description

Lifecycle integration tests write ProgramData when no runtime secret exists and attempt SQL provisioning against local or unreachable servers. They are marked as integration tests but are not skipped unless filtered. The assessment excluded them from the safe baseline.

### Evidence (sanitized)

The tests use the installed ProgramData root and call provisioning helpers. CI comments mention `D360_RUN_LIFECYCLE_INTEGRATION_TESTS`, which the tests do not read.

Run [50041005695](https://github.com/vGybs137/Dentrooper360MobileProject/actions/runs/50041005695) executed both facts. Wizard totals were Failed 1, Passed 160, Total 161. `Provisioning_does_not_write_a_secret_when_sql_is_unreachable_or_untrusted` passed, so on that runner `CoreSql.Provision` against `.\SQLEXPRESS` / `master` returned a connection failure and did not write the runtime secret. `ProgramData_secret_is_restricted_to_the_service_and_omits_the_provisioning_password` failed later, at the tenant-index assertion (ISSUE-047). That fact calls `RuntimeConfigStore.Save` and does not open SQL or register the Windows service. It writes `C:\ProgramData\Dentrooper360` and deletes that tree in `finally` when the root did not already exist. The standardization diff of this file is `sealed` only. Status remains Deferred. The missing skip is ISSUE-048.

### Potential impact

A default Wizard test run can alter local machine configuration.

### Suggested follow-up or investigation

Add an explicit opt-in or skip guard in a later test-infrastructure task. Do not change installer test behavior during cleanup.

### Related references

SS-031, SS-021

## ISSUE-019 — High NuGet advisory on transitive cryptography package

- Project: sync-service
- Location (relative path and symbol/line): `sync-service/src/Dentrooper360SyncService.Worker/Dentrooper360SyncService.Worker.csproj`, `sync-service/tests/Dentrooper360SyncService.Tests/Dentrooper360SyncService.Tests.csproj`; transitive `System.Security.Cryptography.Pkcs` 9.0.11
- Category: Security
- Severity: High
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Synchronization service codebase assessment (SS-029)

### Description

The repository NuGet audit reported High and Moderate advisories for a transitive package used by the Worker and Worker tests. Advisory identifiers are recorded without exploit details.

### Evidence (sanitized)

Audit reported GHSA-846f-f764-76mx and GHSA-2fmv-rv2c-59x7 against `System.Security.Cryptography.Pkcs` 9.0.11. Debug and Release builds emitted NU1903 and NU1902 for the same package.

### Potential impact

The dependency may carry known vulnerabilities until a reviewed upgrade is authorized. Cleanup protocol CL-007 forbids dependency changes.

### Suggested follow-up or investigation

Authorize a separate dependency remediation task and re-run the audit afterwards.

### Related references

SS-029

## ISSUE-020 — SQL connections trust the server certificate

- Project: sync-service
- Location (relative path and symbol/line): `sync-service/src/Dentrooper360SyncService.Worker/Data/CoreDatabase.cs` `ApplyTransportSecurity`; `sync-service/src/Dentrooper360SyncService.Wizard/Provisioning/Sql/SqlTransportSecurity.cs`
- Category: Security
- Severity: Medium
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Synchronization service codebase assessment (SS-026)

### Description

Runtime and provisioning SQL connections enable encryption and also trust the server certificate. Comments describe the trust setting as temporary.

### Evidence (sanitized)

Both helpers set certificate trust while keeping encryption mandatory.

### Potential impact

A machine-in-the-middle certificate would not be rejected by the current client settings.

### Suggested follow-up or investigation

Review certificate policy in a dedicated security task. Do not change SQL transport behavior during cleanup.

### Related references

SS-026

## ISSUE-021 — Runtime SQL credential is derived from the generated login identity

- Project: sync-service
- Location (relative path and symbol/line): `sync-service/src/Dentrooper360SyncService.Wizard/Provisioning/Sql/CoreSql.cs` `CreateSyncIdentity`
- Category: Security
- Severity: Medium
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Synchronization service codebase assessment (SS-027)

### Description

Provisioning creates a generated runtime SQL login and derives its password from that generated identity. The lifecycle matrix documents this as current product behavior.

### Evidence (sanitized)

`CreateSyncIdentity` builds the login and password from the same generated value. The credential values are not repeated here.

### Potential impact

Anyone who can read the login name can reconstruct the current runtime password. Changing the derivation would alter provisioning and installed-secret compatibility.

### Suggested follow-up or investigation

Review credential generation in a dedicated security task. Do not change provisioning during cleanup.

### Related references

SS-027

## ISSUE-022 — License decryption uses TripleDES with compiled key material

- Project: sync-service
- Location (relative path and symbol/line): `sync-service/src/Dentrooper360SyncService.Worker/Cryptography/TripleDesCipher.cs`
- Category: Security
- Severity: Medium
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Synchronization service codebase assessment (SS-028)

### Description

License records are decrypted with TripleDES and compiled key material so the service can read the existing Core license format.

### Evidence (sanitized)

The cipher constructs TripleDES with fixed key and IV material. The values are not repeated here.

### Potential impact

The current license format depends on this algorithm. Changing it would alter license validation behavior.

### Suggested follow-up or investigation

Review in a dedicated security remediation task. Do not change license cryptography during cleanup.

### Related references

SS-028

## ISSUE-023 — Cloud tenant Clinic API key can fall back to host configuration

- Project: sync-service
- Location (relative path and symbol/line): `sync-service/src/Dentrooper360SyncService.Worker/Clinic/TenantClinicSettingsResolver.cs` `Resolve`; `sync-service/docs/Tenant-Registry.md`
- Category: Security
- Severity: Medium
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Synchronization service codebase assessment (SS-020)

### Description

The tenant settings resolver uses a tenant Clinic API key when present and otherwise falls back to host configuration. The tenant-registry document states that incomplete Cloud tenants are skipped and that there is no shared appsettings API key fallback.

### Evidence (sanitized)

`Resolve` null-coalesces the tenant secret with `Clinic:ApiKey`. The registry document describes a stricter Cloud rule.

### Potential impact

A Cloud tenant without its own API secret may authenticate with a host-level key. Changing the fallback would alter synchronization eligibility.

### Suggested follow-up or investigation

Decide whether the fallback or the stricter policy is authoritative, then remediate in a later task. Do not change configuration behavior during cleanup.

### Register note (2026-12-17)

SS-B01 updated `sync-service/docs/Tenant-Registry.md` so it records host `Clinic:ApiKey` as current `Resolve` behavior and labels a tenant-only key as intended policy, not current behavior. The resolver was not changed. This issue stays Deferred for the behavior. The original sentence above that says the registry document denies the fallback is the pre-SS-B01 assessment and is no longer the document's text.

### Related references

SS-020

## ISSUE-024 — Nested installer workflow is unused and differs from the root packaging workflow

- Project: sync-service
- Location (relative path and symbol/line): `sync-service/.github/workflows/installer.yml`; `.github/workflows/sync-service-installer.yml`
- Category: Documentation
- Severity: Low
- Confidence: Confirmed
- Status: Remediated
- Discovered during: Synchronization service codebase assessment (SS-022)

### Description

A nested installer workflow was in the project tree. The root packaging workflow states that GitHub Actions does not load workflows from a nested project directory. The nested file described an older packaging sequence.

### Evidence (sanitized)

The nested workflow runs tests and builds the bundle on `main`. The root installer workflow is manual, builds the bundle, and does not run the test suite.

### Potential impact

Contributors may follow stale packaging instructions. Changing CI files can alter release behavior.

### Suggested follow-up or investigation

Align or retire the nested workflow only in an authorized CI documentation task.

### Remediation evidence

Recorded 2026-12-17 during synchronization-service standardization closure. The description and discovery evidence above are the historical assessment.

`e93c9e659d5be5d7cd9882c9b323a52b9681e920` deleted `sync-service/.github/workflows/installer.yml` after SS-B07 found no script, project, test, or WiX reference and confirmed that GitHub Actions does not load that nested file. Root `.github/workflows/sync-service-installer.yml` was not edited. No nested behavior was copied into active CI.

Residual documentation still describes the deleted file: `sync-service/docs/audit/feature-inventory.md`, `sync-service/docs/maintenance/codebase-assessment.md`, and `sync-service/docs/maintenance/cleanup-plan.md`. Those historical texts were not rewritten.

### Related references

SS-022

## ISSUE-025 — Synchronization run history is stored in process memory

- Project: sync-service
- Location (relative path and symbol/line): `sync-service/src/Dentrooper360SyncService.Sync/Status/InMemorySyncStatusStore.cs`
- Category: Technical debt
- Severity: Low
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Synchronization service codebase assessment (SS-024)

### Description

Manager activity history is kept in an in-memory status store with a bounded history list.

### Evidence (sanitized)

`InMemorySyncStatusStore` records results in process memory and does not persist them.

### Potential impact

A service restart clears recent run history shown to the Manager.

### Suggested follow-up or investigation

Evaluate durable status history in a later reliability task. Do not change status behavior during cleanup.

### Related references

SS-024

## ISSUE-026 — Runtime log write failures are swallowed

- Project: sync-service
- Location (relative path and symbol/line): `sync-service/src/Dentrooper360SyncService.Worker/Logging/RollingFileLoggerProvider.cs` `Write`
- Category: Technical debt
- Severity: Low
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Synchronization service codebase assessment (SS-025)

### Description

If appending a runtime log line fails, the logger catches the I/O or access exception and continues.

### Evidence (sanitized)

`Write` catches `IOException` and `UnauthorizedAccessException` and returns.

### Potential impact

The service can continue without durable diagnostics. The current behavior prefers service availability over log durability.

### Suggested follow-up or investigation

Decide the required logging failure policy in a later reliability task.

### Related references

SS-025

## ISSUE-027 — User license activation helper is unused by the host

- Project: sync-service
- Location (relative path and symbol/line): `sync-service/src/Dentrooper360SyncService.Worker/Licensing/Activation/UserLicenseActivation.cs`
- Category: Technical debt
- Severity: Low
- Confidence: Confirmed
- Status: Remediated
- Discovered during: Synchronization service codebase assessment (SS-014)

### Description

`UserLicenseActivation` was declared and was not referenced by Worker composition or tests.

### Evidence (sanitized)

Repository search found the declaration only.

### Potential impact

Unused licensing surface remains. Removal requires proof that no reflection or future host path depends on it.

### Suggested follow-up or investigation

Confirm lack of use before any later removal.

### Remediation evidence

Recorded 2026-12-17 during synchronization-service standardization closure. The description and discovery evidence above are the historical assessment.

`e93c9e659d5be5d7cd9882c9b323a52b9681e920` removed `UserLicenseActivation` and the emptied `Licensing/Activation` folder after a repository search found no production, test, reflection, configuration, or packaging consumer. `IClientLicenseValidator` and `ClientLicenseValidator` remain. `sync-service/docs/audit/feature-inventory.md` and `sync-service/docs/maintenance/codebase-assessment.md` still describe the type as present and unused. Those historical texts were not rewritten.

### Related references

SS-014

## ISSUE-028 — Core push lists customer default currencies without a claim handler

- Project: sync-service
- Location (relative path and symbol/line): `sync-service/src/Dentrooper360SyncService.Worker/Sync/Common/Tables/SyncTableNames.cs` `CorePush`; `sync-service/src/Dentrooper360SyncService.Worker/Sync/Core/Push/Sql/CorePushTableHandlers.cs`
- Category: Technical debt
- Severity: Low
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Synchronization service codebase assessment (SS-023)

### Description

The Core push table order includes `customer_default_currencies`. No claim handler or packaged claim procedure is registered for that table, and missing push handlers are skipped.

### Evidence (sanitized)

`SyncTableNamesTests` asserts the table is present in `CorePush`. `CorePushTableHandlers.Registrations` omits it.

### Potential impact

Changes for that table are not claimed by the current push loop.

### Suggested follow-up or investigation

Confirm whether the table is intentionally deferred, then implement support only in a later feature or remediation task.

### Related references

SS-023

## ISSUE-029 — Historical photo sync depends on ambient tenant runtime

- Project: sync-service
- Location (relative path and symbol/line): `sync-service/src/Dentrooper360SyncService.Worker/Sync/ClinicPullSyncEngine.cs`; `sync-service/src/Dentrooper360SyncService.Worker/Sync/Core/PersonPhotos/PersonPhotoSyncOrchestrator.cs` `Start`
- Category: Architecture
- Severity: Medium
- Confidence: Suspected
- Status: Deferred
- Discovered during: Synchronization service codebase assessment (SS-040)

### Description

Photo synchronization is started in the background from a tenant run and reads SQL through the tenant-scoped database accessor, which requires the ambient tenant runtime.

### Evidence (sanitized)

`Start` uses `Task.Run`. Photo reads go through `ICoreDatabase`, implemented by `TenantScopedCoreDatabase`.

### Potential impact

If the ambient runtime is unavailable when the background read executes, photo synchronization can fail for that slice.

### Suggested follow-up or investigation

Confirm runtime lifetime under concurrent tenant runs in a later reliability investigation. Do not change photo scheduling during cleanup.

### Related references

SS-040, SS-002

## ISSUE-030 — Mobile CI workflow references missing package scripts and engine pins

- Project: mobile-app
- Location (relative path and symbol/line): `mobile-app/package.json`; `.github/workflows/mobile-app.yml`
- Category: Documentation
- Severity: Medium
- Confidence: Confirmed
- Status: Remediated
- Discovered during: Mobile application codebase assessment (FE-001)

### Description

The mobile CI workflow runs `npm ci --engine-strict`, `npm run typecheck`, and `npm run lint:ci`, and verifies `engines.node` and `engines.npm`. The current package manifest does not declare `engines`, `typecheck`, or `lint:ci`.

### Evidence (sanitized)

`npm run typecheck` failed with `Missing script: "typecheck"`. `npm run lint:ci` failed with `Missing script: "lint:ci"`. `package.json` has no `engines` field.

### Potential impact

The documented CI verification sequence cannot run against the current package scripts. Changing scripts or CI can alter build acceptance.

### Suggested follow-up or investigation

Restore or realign the CI scripts and engine pins only in an authorized tooling task. Do not change CI configuration during cleanup.

### Remediation evidence

Recorded 2026-12-17 during FE-DEC-003. The description, discovery evidence, and impact above are the historical assessment and are unchanged.

`mobile-app/package.json` now declares `engines.node` `24.22.1`, `engines.npm` `11.19.1`, `"typecheck": "tsc --noEmit"`, and `"lint:ci": "node scripts/check-lint-baseline.mjs"`. Re-verification on this machine: `node -v` `v24.22.1`, `npm -v` `11.19.1`, Node's bundled npm package `11.19.1`, and `mobile-app/.nvmrc` `24.22.1`. The pins match. `.nvmrc`, the GitHub workflow, the lint baseline, and application source were not changed. `package-lock.json` was not modified. npm 11.19.1 `npm ci` lockfile validation compares package name and version only, and the workflow reads `engines` from `package.json`, so the lockfile root did not need an `engines` entry for this restoration. Resolved versions, integrity hashes, and the dependency graph are unchanged.

`npm run typecheck` invoked `tsc --noEmit` and exited 0. `npm run lint:ci` invoked `node scripts/check-lint-baseline.mjs` and exited 1. Summary: `eslint: 134 errors, 72 warnings, 6 suppressed`. Added groups, with no removed groups: `src/components/ui/ThemedText.tsx` `react-hooks/rules-of-hooks` conditional `useNativeColors`; `src/providers/ClinicSessionProvider.tsx` `react-hooks/exhaustive-deps` unnecessary `managerVersion`. The baseline was not rewritten. `npm audit --json` exited 1 with 38 advisories: 2 critical, 15 high, 21 moderate, 0 low, 0 info. That is one moderate advisory more than the historical ISSUE-032 count. `npm audit fix` was not run. `npm ci --engine-strict` was not run; `node_modules` was already present and the local engine checks matched.

ISSUE-031, ISSUE-032, and ISSUE-033 remain deferred. Restoring the scripts makes the workflow able to invoke them. Lint and audit are still expected to fail.

### Related references

FE-001, FE-040

## ISSUE-031 — ESLint baseline does not match current diagnostics

- Project: mobile-app
- Location (relative path and symbol/line): `mobile-app/eslint-baseline.json`; `mobile-app/scripts/check-lint-baseline.mjs`
- Category: Test gap
- Severity: Medium
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Mobile application codebase assessment (FE-002)

### Description

The tracked lint baseline is the CI lint gate. Current diagnostics do not match that baseline.

### Evidence (sanitized)

`node scripts/check-lint-baseline.mjs` exited 1 with `eslint: 134 errors, 72 warnings, 6 suppressed`. Added groups: `src/components/ui/ThemedText.tsx` `react-hooks/rules-of-hooks`; `src/providers/ClinicSessionProvider.tsx` `react-hooks/exhaustive-deps` unnecessary `managerVersion`.

Phase 4 update: at commit `d1877d3` the check exits 1 with `eslint: 134 errors, 70 warnings, 6 suppressed` and 21 added groups, with no removed groups. They are in `src/design-system/` (`ActionMenu`, `DeleteConfirmationDialog`, `InlineSelect`, `SearchBar`, `ThemedText`, `useBottomSheetMotion`, `useInlineCollapse`), `src/localization/` (`i18n/index.ts`, `pickLocalizedName.ts`), `src/shared/utils/safeAreaInsets.ts`, and `ClinicSessionProvider` (now `src/bootstrap/providers/`). The baseline has no entries for these diagnostics. After Phase 4 the check reports `eslint: 133 errors, 68 warnings, 6 suppressed` and the same 21 groups. The maintainer kept the baseline unchanged.

### Potential impact

Cleanup verification must treat the lint baseline as currently red rather than assuming a match.

### Suggested follow-up or investigation

Review the added diagnostics and refresh the baseline only after a reviewed lint change. Do not disable rules or rewrite the baseline during cleanup.

### Related references

FE-002, FE-004

## ISSUE-032 — npm audit reports critical and high advisories

- Project: mobile-app
- Location (relative path and symbol/line): `mobile-app/package-lock.json`; direct packages include `axios`, `expo-router`, `expo`, `@nozbe/watermelondb`, and `react-native-svg`
- Category: Security
- Severity: High
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Mobile application codebase assessment (FE-003)

### Description

The npm audit reported known advisories in direct and transitive packages. Advisory counts are recorded without exploit details.

### Evidence (sanitized)

`npm audit --json` exited 1 with 37 total advisories: 2 critical, 15 high, 20 moderate, 0 low, 0 info. Direct packages with advisories include `axios` (high), `expo-router` (high), `expo` (moderate), `@nozbe/watermelondb` (moderate), and `react-native-svg` (moderate). Critical reports name transitive `cross-spawn` and `shell-quote`.

### Potential impact

Dependencies may carry known vulnerabilities until a reviewed upgrade is authorized. Cleanup protocol CL-007 forbids dependency changes.

### Suggested follow-up or investigation

Authorize a separate dependency remediation task and re-run the audit afterwards.

### Related references

FE-003

## ISSUE-033 — ThemedText input path is reported as a conditional hook call

- Project: mobile-app
- Location (relative path and symbol/line): `mobile-app/src/components/ui/ThemedText.tsx` `ThemedText`
- Category: Bug
- Severity: Medium
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Mobile application codebase assessment (FE-004)

### Description

Lint reports that `useNativeColors` is called conditionally in `ThemedText`. The display path calls the hook after an early return for the input path.

### Evidence (sanitized)

The lint baseline comparison added `react-hooks/rules-of-hooks` on `ThemedText.tsx`. The component returns input elements before the display-path hook call.

### Potential impact

Conditional hook order can break input rendering. Changing hook order would alter UI behavior and must not be done during cleanup.

### Suggested follow-up or investigation

Confirm runtime impact and correct the hook order only in an authorized remediation task.

### Related references

FE-004, FE-002

## ISSUE-034 — Some fallback and sync messages remain hardcoded English

- Project: mobile-app
- Location (relative path and symbol/line): `mobile-app/src/hooks/auth/useRemoveClinicMutation.ts` `removeClinicErrorMessage`; `mobile-app/src/database/synchronize.ts` `SYNC_WIFI_ONLY_MESSAGE`; `mobile-app/src/constants/patientForm.ts` `PATIENT_FORM_VALIDATION_MESSAGES`
- Category: Technical debt
- Severity: Low
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Mobile application codebase assessment (FE-005)

### Description

Most UI copy is translated. Some fallback or internal messages remain English, and the deprecated patient validation messages are English literals.

### Evidence (sanitized)

`removeClinicErrorMessage` returns `Unable to remove this clinic from the device.` when no error message is available. `SYNC_WIFI_ONLY_MESSAGE` is an English sentence. Deprecated validation messages include `First name is required`.

### Potential impact

Users on French or Arabic locales may see English fallback text. Changing copy alters user-facing behavior.

### Suggested follow-up or investigation

Translate remaining user-visible fallbacks only in an authorized localization task.

### Related references

FE-005, FE-036

## ISSUE-035 — Android RECORD_AUDIO permission is declared without a matching source usage

- Project: mobile-app
- Location (relative path and symbol/line): `mobile-app/app.json` Android `permissions`
- Category: Security
- Severity: Low
- Confidence: Suspected
- Status: Deferred
- Discovered during: Mobile application codebase assessment (FE-006)

### Description

The Android permission list includes `CAMERA` and `RECORD_AUDIO`. Camera access is used by QR pairing. Source search found no microphone or audio-recording usage.

### Evidence (sanitized)

`app.json` declares `android.permission.RECORD_AUDIO`. Repository search of `src` found no `RECORD_AUDIO`, `recordAudio`, or microphone usage.

### Potential impact

The installed app may request or declare a permission that current features do not use. Permissions are a protected compatibility boundary.

### Suggested follow-up or investigation

Confirm whether a native dependency requires the permission, then remove it only in an authorized native-configuration task.

### Related references

FE-006

## ISSUE-036 — Hardening test runner omits several passing unit tests

- Project: mobile-app
- Location (relative path and symbol/line): `mobile-app/scripts/run-hardening-tests.mts`
- Category: Test gap
- Severity: Low
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Mobile application codebase assessment (FE-007)

### Description

The CI hardening list does not include every colocated `*.test.ts` file. The omitted tests passed when executed individually.

### Evidence (sanitized)

Omitted files include `offlineHelpers.test.ts`, `overlap.test.ts`, `scheduleEvents.test.ts`, `layoutTimedDayColumn.test.ts`, `monthViewLayout.test.ts`, and `assignColumns.test.ts`. Each exited 0 when run with `tsx`.

### Potential impact

CI does not execute the full local unit-test set. Adding files to the runner changes the verification contract.

### Suggested follow-up or investigation

Decide whether the omitted tests belong in the hardening suite, then update the runner only in an authorized test-infrastructure task.

### Related references

FE-007

## ISSUE-037 — Quick-add parser script fails under tsx

- Project: mobile-app
- Location (relative path and symbol/line): `mobile-app/scripts/test-quick-add-parser.ts`
- Category: Test gap
- Severity: Low
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Mobile application codebase assessment (FE-029)

### Description

A manual parser script is present and is not part of the hardening runner. Running it with `tsx` currently fails while loading React Native.

### Evidence (sanitized)

`npx --yes tsx --tsconfig tsconfig.json scripts/test-quick-add-parser.ts` failed with `Unexpected "typeof"` from `react-native/index.js`.

Mobile Phase 5 updated the script's imports to `src/features/appointments/quick-add/parseQuickAddAppointment` and `src/features/appointments/utils/calendar`. It still fails with the same error.

### Potential impact

Quick-add parser checks are not part of the automated baseline.

### Suggested follow-up or investigation

Repair or replace the script only in a later test-infrastructure task.

### Related references

FE-029

## ISSUE-038 — Web export fails on native pager-view

- Project: mobile-app
- Location (relative path and symbol/line): `mobile-app/src/components/schedule/monthView/MonthPager.tsx`; `mobile-app/app.json` web configuration
- Category: Technical debt
- Severity: Low
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Mobile application codebase assessment (FE-030)

### Description

The project declares a web target. A local web export fails because `react-native-pager-view` imports a native-only module during static rendering.

### Evidence (sanitized)

`npx expo export --platform web --output-dir artifacts/web-export` failed with an import of `react-native/Libraries/Utilities/codegenNativeCommands` from `PagerViewNativeComponent`.

### Potential impact

Web is configured but not currently bundleable. Changing pager usage would alter schedule behavior.

### Suggested follow-up or investigation

Decide whether web is a supported target, then address the export failure only in a later platform task.

### Related references

FE-030

## ISSUE-039 — Deprecated patient validation message uses zip wording for country code

- Project: mobile-app
- Location (relative path and symbol/line): `mobile-app/src/constants/patientForm.ts` `PATIENT_FORM_VALIDATION_MESSAGES.countryCodeRequired`
- Category: Bug
- Severity: Low
- Confidence: Confirmed
- Status: Remediated
- Discovered during: Mobile application codebase assessment (FE-036)

### Description

The deprecated English validation map labels the country-code requirement as a zip requirement. Current forms prefer translation keys.

### Evidence (sanitized)

`countryCodeRequired` is set to `Zip is required`.

### Potential impact

Any remaining caller of the deprecated map would show misleading copy.

### Suggested follow-up or investigation

Correct or remove the deprecated message only in an authorized remediation task after confirming callers.

### Remediation evidence

Recorded 2026-12-17 during frontend standardization closure. The description, discovery evidence, and impact above are the historical assessment and are unchanged.

FE-B08 removed the unused `PATIENT_FORM_VALIDATION_MESSAGES` object from `mobile-app/src/constants/patientForm.ts` and its re-export from `mobile-app/src/constants/index.ts`. That object was the only carrier of `Zip is required`. The wording was not copied onto another constant. `PATIENT_FORM_VALIDATION_KEYS.countryCodeRequired` remains `validation:patients.countryCodeRequired` and is still used by the patient form. No caller of the deleted map remains.

This closure did not change validation copy, form behavior, or translation catalogs. No further assessment of this finding is required unless a later change reintroduces an English country-code message.

### Related references

FE-036, FE-013

## ISSUE-040 — Background synchronization failures are swallowed

- Project: mobile-app
- Location (relative path and symbol/line): `mobile-app/src/helpers/sync/requestSync.ts` `flushRequestSync`; `mobile-app/src/services/periodicSync.ts` `tick`; `mobile-app/src/services/connectivitySync.ts` `syncOnReconnect`
- Category: Technical debt
- Severity: Medium
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Mobile application codebase assessment (FE-025)

### Description

Debounced, periodic, and reconnect sync catch failures and continue. Comments state that a later trigger will retry.

### Evidence (sanitized)

Each path uses an empty `catch` around `synchronize`.

### Potential impact

A failed background sync may leave local changes unsynced until the next trigger, with limited user-visible diagnostics.

### Suggested follow-up or investigation

Decide the required background-sync failure policy in a later reliability task. Do not change retry behavior during cleanup.

### Related references

FE-025

## ISSUE-041 — HTTP requests have no cancellation

- Project: mobile-app
- Location (relative path and symbol/line): `mobile-app/src/api/httpClient.ts`
- Category: Technical debt
- Severity: Low
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Mobile application codebase assessment (FE-024)

### Description

The Axios client does not attach abort signals. Source search found no `AbortController` usage.

### Evidence (sanitized)

Search of `src` for `AbortController` and `signal:` returned no matches.

### Potential impact

In-flight requests can complete after navigation, logout, or clinic switch.

### Suggested follow-up or investigation

Evaluate request cancellation in a later reliability task. Do not change HTTP behavior during cleanup.

### Related references

FE-024

## ISSUE-042 — Development API logs include request bodies after limited redaction

- Project: mobile-app
- Location (relative path and symbol/line): `mobile-app/src/api/httpClient.ts` `logBody`, `redact`
- Category: Security
- Severity: Medium
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Mobile application codebase assessment (FE-026)

### Description

Development builds log request and response bodies. Redaction covers a fixed set of credential keys. Sync payloads are summarized by row counts.

### Evidence (sanitized)

`REDACTED_KEYS` includes authorization, password, and token fields. Other body fields are logged when `__DEV__` is true.

### Potential impact

Development logs can include clinical fields from non-sync requests.

### Suggested follow-up or investigation

Review development logging in a dedicated security task. Do not change logging behavior during cleanup.

### Register note (2026-12-24)

Authentication Refactoring — Phase 5 expanded `REDACTED_KEYS` in `src/core/api/httpClient.ts` with `api_key` and `device_api_key`, parsed serialized JSON string bodies before redaction/summarization (preventing unredacted credential or clinical bodies when Axios retries serialized payloads after a 401 refresh), and enabled count-only payload summarization on `patient-photos` (`patientPhotoSync.ts`). Non-sync JSON endpoints in `__DEV__` still log non-credential fields, so this issue remains Deferred.

### Related references

FE-026

## ISSUE-043 — Preference and registry persistence uses the SecureStore helper

- Project: mobile-app
- Location (relative path and symbol/line): `mobile-app/src/stores/themePreferencesStore.ts`; `mobile-app/src/database/ClinicRegistry.ts`; `mobile-app/src/security/vault/secureStorage.ts`
- Category: Architecture
- Severity: Low
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Mobile application codebase assessment (FE-027)

### Description

Several non-secret persisted values, including theme preferences and the clinic registry, are stored through the SecureStore helper.

### Evidence (sanitized)

Preference stores create Zustand persistence adapters that call `getItem` and `setItem` from `secureStorage`.

### Potential impact

Settings storage is coupled to the secret store. Changing storage would alter persistence behavior.

### Suggested follow-up or investigation

Review storage ownership in a later security or persistence task. Do not change storage during cleanup.

### Related references

FE-027

## ISSUE-044 — Non-native secure storage falls back to sessionStorage

- Project: mobile-app
- Location (relative path and symbol/line): `mobile-app/src/security/vault/secureStorage.ts` `getItem`, `setItem`
- Category: Security
- Severity: Low
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Mobile application codebase assessment (FE-028)

### Description

When the platform is not iOS or Android, the secure-storage helper reads and writes `sessionStorage`.

### Evidence (sanitized)

`isNativeSecureStorageAvailable` returns true only for iOS and Android. Other platforms use `sessionStorage`.

### Potential impact

A web session would store values in browser session storage rather than native SecureStore. Production secrets are documented as native-only.

### Suggested follow-up or investigation

Confirm whether web is a supported target before any storage change. Do not change storage behavior during cleanup.

### Related references

FE-028, FE-030

## ISSUE-045 — Mobile README remains the Expo starter template

- Project: mobile-app
- Location (relative path and symbol/line): `mobile-app/README.md`; `mobile-app/package.json` `reset-project`
- Category: Documentation
- Severity: Low
- Confidence: Confirmed
- Status: Remediated
- Discovered during: Mobile application codebase assessment (FE-019)

### Description

The project README still describes the Expo starter application and a reset command. The referenced reset script file is absent.

### Evidence (sanitized)

README instructs `npm run reset-project`. `scripts/reset-project.js` is not present. The README does not describe clinic pairing, sync, or current verification commands.

### Potential impact

Contributors may follow template instructions that do not match the clinic application.

### Suggested follow-up or investigation

Replace the template README in an authorized documentation task. Do not restore the destructive reset script unless asked.

### Remediation evidence

Recorded 2026-12-17 during frontend standardization closure. The description, discovery evidence, and impact above are the historical assessment and are unchanged.

FE-B01 replaced `mobile-app/README.md`. The current README describes clinic pairing, provider login, per-clinic WatermelonDB, and mobile sync, and it lists the verification commands. It warns that `npm run reset-project` must not be run because `scripts/reset-project.js` is missing. `LICENSE` was not changed.

The residual limitation is intentional and still open for a later tooling decision: `mobile-app/package.json` still has `"reset-project": "node ./scripts/reset-project.js"`, and that file is still absent. This closure did not restore the script and did not remove the package script. A future assessment must decide whether to delete that script entry or restore a non-destructive script. Until then, the README warning is the accepted guard.

### Related references

FE-019

## ISSUE-046 — Composite performance index creation failures are logged and ignored

- Project: mobile-app
- Location (relative path and symbol/line): `mobile-app/src/database/performanceIndexes.ts` `ensurePerformanceIndexes`
- Category: Performance
- Severity: Low
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Mobile application codebase assessment (FE-038)

### Description

After a clinic database opens, composite indexes are created with raw SQL. If creation fails, the error is logged and opening continues.

### Evidence (sanitized)

`ensurePerformanceIndexes` catches failures and writes `[ClinicDatabase] Performance indexes were not created`.

### Potential impact

Schedule and service queries can run without the intended composite indexes.

### Suggested follow-up or investigation

Decide the required index-failure policy in a later reliability task. Do not change database open behavior during cleanup.

### Related references

FE-038

## ISSUE-047 — Lifecycle secret test expects an empty tenant index after Cloud registration

- Project: sync-service
- Location (relative path and symbol/line): `sync-service/tests/Dentrooper360SyncService.Wizard.Tests/LifecycleIntegrationTests.cs` `ProgramData_secret_is_restricted_to_the_service_and_omits_the_provisioning_password` line 128; `sync-service/src/Dentrooper360SyncService.Wizard/Provisioning/Config/CloudInstallationTenant.cs` `EnsureRegistered`
- Category: Test gap
- Severity: Medium
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Synchronization service standardization closure, GitHub Actions run 50041005695

### Description

The ProgramData secret test saves a Cloud setup and then requires `tenants.json` to contain `"tenants":[]`. `RuntimeConfigStore.Save` for Cloud calls `CloudInstallationTenant.EnsureRegistered`, which creates one enabled tenant when the index is empty. The assertion does not match that behavior.

### Evidence (sanitized)

Run 50041005695 failed `Assert.Contains` at line 128. The actual index began with a `tenants` array and a `customerId` value. The expected substring was `"tenants":[]`. The assertion dates from `3919b70` (2026-11-04). `EnsureRegistered` dates from `266bea0` (2026-11-26) and was already called from `RuntimeConfigStore.Save` at baseline `70c45fbed38f695a8ae7c6b9e410c3417c3f55fc`. The standardization diff of the test, `RuntimeConfigStore.cs`, and `CloudInstallationTenant.cs` is `sealed` and the Wizard provisioning namespace only.

The failure is a stale test expectation. The written index is the tenant `Save` just created, so this is not a cross-tenant isolation mix-up and not an application regression from standardization. The product behavior is the one described by `CloudInstallationTenant`: register the installation database when the registry is empty.

### Potential impact

Unfiltered Wizard tests fail on a clean machine. Updating the assertion without a separate test change would also hide the fact that this fact writes the real ProgramData tenant layout (ISSUE-018).

### Suggested follow-up or investigation

In a later test task, expect the single installation tenant that `EnsureRegistered` writes, and move the fact off the installed ProgramData root. Do not change `EnsureRegistered` to satisfy the empty-index assertion.

### Related references

ISSUE-018, ISSUE-048, SS-031

## ISSUE-048 — CI opt-in check does not skip destructive sync tests

- Project: sync-service
- Location (relative path and symbol/line): `.github/workflows/sync-service.yml`; `.github/scripts/Assert-CiOptInsUnset.ps1`; `sync-service/tests/Dentrooper360SyncService.Tests/PersonPhotoSqlServerWorkflowTests.cs`; `sync-service/tests/Dentrooper360SyncService.Wizard.Tests/LifecycleIntegrationTests.cs`
- Category: Test gap
- Severity: Medium
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Synchronization service standardization closure, GitHub Actions run 50041005695

### Description

The sync-service workflow says guarded SQL and installer-lifecycle tests are skipped because `D360_RUN_SQLSERVER_TESTS` and `D360_RUN_LIFECYCLE_INTEGRATION_TESTS` stay unset. The tests do not read those variables. `Assert-CiOptInsUnset.ps1` succeeds when the variables are empty and does not filter `dotnet test`. The workflow then runs all four test projects with no `--filter`.

### Evidence (sanitized)

Run 50041005695 on `windows-latest`, head `e93c9e659d5be5d7cd9882c9b323a52b9681e920`, concluded failure. The photo workflow test and the ProgramData secret test both ran. Local standardization verification used `FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests` and `FullyQualifiedName!~LifecycleIntegrationTests`, so those 357 passed results do not cover the tests CI executed. The same unfiltered commands are in the workflow at `9f1ee79`. That commit only changed `docs/rehabilitation/` and does not match the workflow path filters, so its success conclusion is not a passing unfiltered suite. Path-matching runs on 2026-12-10 and 2026-12-13, and run 50024741324 on `4a0e7d3` (2026-12-17, before the standardization commit), concluded failure. Their logs were not re-downloaded for this closure.

The photo test can drop and recreate `Dentrooper360_Core_PhotoTest` on `localhost` when SQL Server answers. The lifecycle provision fact targets `.\SQLEXPRESS` and database `master`, and `CoreSql.Provision` continues into login, script, and ProgramData writes only after the provisioning connection succeeds. Neither fact registers a Windows service. On run 50041005695 the photo test failed before `DROP DATABASE`, and the provision fact returned a connection failure. A developer machine or a runner with SQL Server listening would not have that protection.

### Potential impact

CI fails for reasons outside the filtered local baseline, and a default test run can drop a catalog or provision `master` and write ProgramData when a local instance accepts the connection.

### Suggested follow-up or investigation

Do not edit the workflow or suppress these tests without a separate approval. A later test-infrastructure change should make the tests skip unless the named variable is set, and the workflow should use the same trait or name filter as local verification. Comments should say that an unset variable is not itself a skip. Destructive SQL should refuse `master` and any Core or demonstration catalog, and lifecycle facts should use a temporary root. A green filtered run remains silent about the excluded tests.

### Related references

ISSUE-017, ISSUE-018, ISSUE-047, SS-021, SS-030, SS-031

## ISSUE-049 — Route infrastructure patterns still name pre-Phase 3 aliases

- Project: mobile-app
- Location (relative path and symbol/line): `mobile-app/architecture-policy.json` `prohibitedRouteImportPatterns`
- Category: Architecture
- Severity: Low
- Confidence: Confirmed
- Status: Remediated
- Discovered during: Mobile Phase 3 core infrastructure migration

### Description

The patterns are `@/api`, `@/database`, `@/security`, `@/session`, and `axios`. After Phase 3 the first four aliases no longer exist, so only `axios` can match. Switching to `@/core/api`, `@/core/database`, `@/core/security`, and `@/core/session` would report 10 route imports that the baseline cannot absorb: `src/app/index.tsx` (eight, including dynamic imports), `src/app/_layout.tsx` (`useTokenRefresh`), and `src/app/(auth)/qr-scanner.tsx` (`deviceId`).

### Evidence (sanitized)

The maintainer chose to keep the legacy patterns during Phase 3. The two route entries keyed to `@/database/ClinicDatabaseManager` and `@/security` moved to resolved history. `ARCH-LAYER` still reports every app-to-core import, so those route imports stay recorded in the baseline.

### Potential impact

`ARCH-ROUTE-INFRASTRUCTURE` reports only `axios` until the patterns are updated. New route imports of core modules are still rejected by `ARCH-LAYER`.

### Suggested follow-up or investigation

Switch the patterns to `@/core/...` when Phase 4 thins `src/app/index.tsx` and moves startup recovery to bootstrap.

### Resolution

Phase 4 moved every route import of core modules into `src/bootstrap/` and the features. The patterns are now `@/core/api`, `@/core/database`, `@/core/security`, `@/core/session`, and `axios`. `npm run check:architecture` reports no new findings with the updated patterns.

### Related references

`mobile-app/docs/phase-3-migration-results.md`, `mobile-app/docs/phase-4-migration-results.md`

## ISSUE-050 — Core modules call localization directly

- Project: mobile-app
- Location (relative path and symbol/line): `mobile-app/src/core/api/httpClientInterceptors.ts`; `mobile-app/src/core/session/refresh/sessionRefresh.ts`; `mobile-app/src/core/session/switchClinic.ts`; `mobile-app/src/core/session/biometricLogin.ts`
- Category: Architecture
- Severity: Low
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Mobile Phase 3 core infrastructure migration

### Description

These core files import `t` from `@/localization/i18n` for user-facing error text. Core may depend only on shared and on approved core modules.

### Evidence (sanitized)

The existing `ARCH-LAYER` and `ARCH-PUBLIC-ENTRY` entries were relocated with path mappings. The maintainer deferred the fix during Phase 3.

### Potential impact

Core error text depends on the localization runtime. Moving translation to callers changes where error messages are produced.

### Suggested follow-up or investigation

Return error codes from core and translate them in features or bootstrap in a separately authorized task.

### Related references

`mobile-app/docs/phase-3-migration-results.md`

## ISSUE-051 — Feature add-sheets import a bootstrap provider

- Project: mobile-app
- Location (relative path and symbol/line): `mobile-app/src/features/patients/components/add-patient/AddPatientSheet.tsx` and `mobile-app/src/features/appointments/components/add-appointment/AddAppointmentSheet.tsx` (`ClinicSheetDatabaseProvider` import); `mobile-app/src/bootstrap/providers/ClinicDatabaseBoundary.tsx`; `mobile-app/src/bootstrap/providers/ClinicSessionProvider.tsx`; `mobile-app/src/features/appointments/state/addAppointmentStore.ts`
- Category: Architecture
- Severity: Low
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Mobile Phase 5 patients and appointments migration

### Description

Both add-sheets deep-import `ClinicSheetDatabaseProvider` from `@/bootstrap/providers/ClinicDatabaseBoundary`, a features → bootstrap edge baselined in Phase 4. If `ClinicDatabaseBoundary`, `ClinicSessionProvider`, or `addAppointmentStore` (re-exported by `@/stores`, which core imports) imports a whole feature entry, the analyzer reports a new file cycle. The cycle runs through bootstrap, core database and sync, `@/stores`, and both features. Those three files therefore keep deep imports of `ActivePatientsProvider`, `prefetchScheduleAppointments`, and `patientDisplay` instead of the public entries.

### Evidence (sanitized)

During Phase 5, `npm run check:architecture` reported a new `ARCH-CYCLE` covering 86 files when those three imports used `@/features/patients` and `@/features/appointments`. Restoring the deep imports removed it. The baselined `clinicSqliteFiles` cycle is unchanged.

### Potential impact

Three baselined `ARCH-DEEP-FEATURE` entries remain. Any future edge that brings a feature entry into the provider or `@/stores` paths can recreate the cycle.

### Suggested follow-up or investigation

In a separately authorized task, give the sheets their clinic database through a prop, context or port supplied by bootstrap, then switch the three files to public entries.

### Related references

`mobile-app/docs/phase-5-migration-results.md`; `mobile-app/docs/phase-4-migration-results.md`

## ISSUE-052 — Appointment record creation has no automated test

- Project: mobile-app
- Location (relative path and symbol/line): `mobile-app/src/features/appointments/services/createAppointmentRecord.ts`; `mobile-app/src/features/appointments/services/createAppointment.ts` `applyNewAppointmentFields`
- Category: Test gap
- Severity: Low
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Mobile Phase 5 patients and appointments migration

### Description

`createAppointmentRecord` creates the appointment inside the add-patient `database.write`. A plain `node:assert` test with a fake database cannot load it under `tsx`: `applyNewAppointmentFields` imports `generateGuid` from `@/shared`, and that barrel loads React Native.

### Evidence (sanitized)

`npx --yes tsx --tsconfig tsconfig.json <test file>` failed with `Unexpected "typeof"` from `react-native/index.js`, matching ISSUE-037.

### Potential impact

The combined patient and appointment save relies on code review and manual device verification.

### Suggested follow-up or investigation

In a test-infrastructure task, add a React Native-capable runner or narrow the GUID import so the test can run.

### Related references

ISSUE-037; `mobile-app/docs/phase-5-migration-results.md`

## ISSUE-053 — Settings, payments and recalls still read legacy preference stores and core internals

- Project: mobile-app
- Location (relative path and symbol/line): `mobile-app/src/features/settings/components/SettingsAppearanceSection.tsx`, `SettingsPrivacySection.tsx`, `SettingsSyncSection.tsx`, `SettingsAccountSection.tsx`; `mobile-app/src/features/payments/**` and `mobile-app/src/features/recalls/**` (`useResolvedLocale`); `mobile-app/src/stores/{themePreferencesStore,localePreferencesStore,privacyPreferencesStore}.ts`
- Category: Architecture
- Severity: Low
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Mobile Phase 6 payments, recalls and settings migration

### Description

The theme, locale and privacy preference stores still live in the legacy `src/stores/` root. They persist through core secure storage, so neither `design-system` nor `localization` can own them without an injected storage port. Settings and the payments and recalls hooks therefore still import them through `@/stores` (baselined `ARCH-LAYER`, `ARCH-LEGACY-BARREL` and `ARCH-PUBLIC-ENTRY` entries). `SettingsAccountSection` and `SettingsSyncSection` also still deep-import `core/sync` hooks (`useSyncStatus`, `useIsOnCellular`) and `helpers/sync/formatLastSyncedAt`, which `core/sync` does not export.

### Evidence (sanitized)

`architecture-baseline.json` retains the relocated entries for these files. Phase 6 added none.

### Potential impact

No runtime impact. Ownership of the preference stores remains unresolved until a storage-port design is approved.

### Suggested follow-up or investigation

In Phase 8 (or a separately authorized task), decide the owner of the three preference stores, export the sync status hooks from `@/core/sync`, and move `formatLastSyncedAt` to its owner. Persisted storage keys and defaults must not change.

### Related references

`mobile-app/docs/phase-6-migration-results.md`

## ISSUE-054 — Payment totals and recall due-date logic have no automated tests

- Project: mobile-app
- Location (relative path and symbol/line): `mobile-app/src/features/payments/utils/paymentDailyTotals.ts`; `mobile-app/src/features/recalls/utils/recallKpis.ts`; `mobile-app/src/features/recalls/utils/recallDisplay.ts`
- Category: Test gap
- Severity: Low
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Mobile Phase 6 payments, recalls and settings migration

### Description

The daily payment totals and the recall KPI, due-date bucket and urgency ordering functions are pure, but have no unit tests. `recallKpis.ts` imports `@/features/appointments`, whose entry loads React Native, so a plain `tsx` test cannot load it (ISSUE-037, ISSUE-052). Phase 6 moved these files with no code change, and pinned only the currency helpers.

### Evidence (sanitized)

The moved files differ from `bf08d05` only in import specifiers. `src/localization/currency.test.ts` covers the currency helpers.

### Potential impact

A future change to payment totals or recall bucketing relies on review and manual device checks.

### Suggested follow-up or investigation

In a test-infrastructure task, narrow the `recallKpis.ts` calendar import or add a React Native-capable runner, then add golden tests for `buildPaymentMonthDailyTotals`, `classifyRecallDueDate`, `computeRecallListKpis` and `compareRecallsByUrgency`.

### Related references

ISSUE-037; ISSUE-052; `mobile-app/docs/phase-6-migration-results.md`

## ISSUE-055 — Add-patient sheet reset effect omits the database dependency

- Project: mobile-app
- Location (relative path and symbol/line): `mobile-app/src/features/patients/hooks/useAddPatientForm.ts` (`useAddPatientSheetStatus` reset/load effect); `mobile-app/src/bootstrap/providers/ClinicDatabaseBoundary.tsx` (`ClinicSheetDatabaseProvider`)
- Category: Bug
- Severity: Low
- Confidence: Suspected
- Status: Deferred
- Discovered during: Mobile Phase 7 `useAddPatientForm` decomposition

### Description

The effect that resets the sheet and loads the patient being edited depends on `[editingPatientId, form, isPresented]` but reads `database`. `ClinicSheetDatabaseProvider` is not keyed per clinic, so after a clinic switch with the sheet open the effect could keep the previous database until one of the listed values changes. Adding `database` to the dependency array would change when the effect runs, so Phase 7 kept the existing dependencies and the baselined `react-hooks/exhaustive-deps` warning.

### Evidence (sanitized)

`eslint-baseline.json` keeps the `useAddPatientForm.ts` warning "React Hook useEffect has a missing dependency: 'database'" with source `}, [editingPatientId, form, isPresented]);`.

### Potential impact

An edit started immediately after a clinic switch may read the patient from the previous clinic's database. Not reproduced.

### Suggested follow-up or investigation

Decide whether sheet providers should remount on clinic change (key by customer ID) or the effect should depend on `database`, then verify on a device with two synthetic clinics.

### Related references

ISSUE-051; `mobile-app/docs/phase-7-migration-results.md`

## ISSUE-056 — Legacy helpers and stores without public entries block further decomposition

- Project: mobile-app
- Location (relative path and symbol/line): `mobile-app/src/helpers/auth/customerId.ts` (`sameCustomerId`); `mobile-app/src/constants/queryKeys.ts`; `mobile-app/src/constants/multiClinicFlags.ts`; `mobile-app/src/helpers/patients/patientInitials.ts`; `mobile-app/src/helpers/i18n/navBackChevron.ts`; `mobile-app/src/helpers/ui/timeFormat.ts`; `mobile-app/src/stores/index.ts` (auth store snapshot, clinic switch store, `hydrateActiveClinicSyncStatus`); deep `@/core/database/models/*` type imports
- Category: Architecture
- Severity: Medium
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Mobile Phase 7 responsibility refactoring

### Description

These modules are reachable only through legacy paths. Any new file that imports them adds a new architecture finding, so Phase 7 kept the code that needs them inside the already-baselined files. `SettingsProfileCard` still owns the switchable-clinic derivation and switch workflow, `ClinicSessionProvider` still owns its open/release effect, and the appointment details screen computes avatar initials and the forward chevron. About 40 files still import WatermelonDB model types through `@/core/database/models/*`; Phase 7 added only `export type { Patient }` to `@/core/database`.

### Evidence (sanitized)

`architecture-baseline.json` entries `ARCH-PUBLIC-ENTRY`, `ARCH-LEGACY-BARREL` and `ARCH-DEEP-CORE` for these targets; `npm run check:architecture` reports 592 accepted findings.

### Potential impact

The remaining large components and the session provider cannot be split further without either new public entries or new accepted findings.

### Suggested follow-up or investigation

In Phase 8, give each module an owner and public entry (for example `sameCustomerId` and the auth snapshot in `@/core/security` or `@/core/session`, query keys with their features), export model types from `@/core/database`, then move the switcher derivation to `features/clinics` and extract `ClinicSessionProvider`'s open/release workflow.

### Related references

ISSUE-053; `mobile-app/docs/phase-7-migration-results.md`

## ISSUE-057 — Responsibility file-size rule cannot record incremental reductions

- Project: mobile-app
- Location (relative path and symbol/line): `mobile-app/scripts/validation/responsibilities/analyze-responsibilities.mts` (ncloc rule)
- Category: Technical debt
- Severity: Low
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Mobile Phase 7 responsibility refactoring

### Description

Files above 400 non-comment lines report `RESP-NCLOC-HARD`; files between 251 and 400 report `RESP-NCLOC-WARN`. The two rules have different fingerprints, so shrinking a hard-limit file into the warning band is reported as a new finding. Reductions are only accepted when a file goes straight to 250 lines or fewer.

### Evidence (sanitized)

During the `SettingsProfileCard` split, 349 and 290 ncloc both failed `check:responsibilities` with "1 new or reintroduced findings" (`RESP-NCLOC-WARN`).

### Potential impact

Partial, low-risk size reductions of large files are discouraged.

### Suggested follow-up or investigation

With maintainer approval, give both size rules one fingerprint (for example `RESP-NCLOC|file|ncloc`) with a ceiling, so lowering the ceiling records progress.

### Related references

`mobile-app/docs/validation.md`; `mobile-app/docs/phase-7-migration-results.md`

## ISSUE-058 — Unused design-system form exports

- Project: mobile-app
- Location (relative path and symbol/line): `mobile-app/src/design-system/components/FormFieldAnchor.tsx`; `mobile-app/src/design-system/components/FormFieldSection.tsx`
- Category: Technical debt
- Severity: Low
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Mobile Phase 7 form primitive move

### Description

The two components moved with the patient form primitives and are exported from `@/design-system`, but no screen imports them. Removing a public export is outside a behavior-preserving refactor.

### Evidence (sanitized)

No import of `FormFieldAnchor` or `FormFieldSection` outside `src/design-system/`.

### Potential impact

Dead public surface.

### Suggested follow-up or investigation

Remove them in Phase 8 legacy cleanup if they stay unused.

### Related references

`mobile-app/docs/phase-7-migration-results.md`

## ISSUE-059 — Delete-with-feedback workflow is duplicated

- Project: mobile-app
- Location (relative path and symbol/line): `mobile-app/src/features/patients/hooks/useDeletePatient.ts`; `mobile-app/src/features/patients/components/PatientCardActionMenu.tsx`; `mobile-app/src/features/appointments/hooks/useDeleteAppointment.ts`
- Category: Technical debt
- Severity: Low
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Mobile Phase 7 details screen decomposition

### Description

The three flows share one state machine: confirmation visibility, an `isDeleting` guard, and loading, success and error feedback. Each uses its own translations and delete operation. Phase 7 consolidated only the identical modal host (`FeedbackOverlayModal`) and kept each workflow inside its feature, because a shared hook would be a new cross-feature abstraction.

### Evidence (sanitized)

`useDeletePatient` and `useDeleteAppointment` differ only in the delete call, the translation keys and the sync request placement.

### Potential impact

A behavior fix to one flow can miss the others.

### Suggested follow-up or investigation

If a third consumer appears or the flows must change together, propose a shared hook for maintainer approval.

### Related references

`mobile-app/docs/phase-7-migration-results.md`

## ISSUE-060 — app.json android.softwareKeyboardLayoutMode uses invalid "adjustResize" value

- Project: mobile-app
- Location (relative path and symbol/line): `mobile-app/app.json` (`expo.android.softwareKeyboardLayoutMode`, line 28)
- Category: Bug
- Severity: Low
- Confidence: Confirmed
- Status: Remediated (native Android UI verification pending device/emulator)
- Discovered during: Mobile Dependency Security Assessment (`npx expo-doctor`)

### Description

`mobile-app/app.json` configures `expo.android.softwareKeyboardLayoutMode` as `"adjustResize"` (the raw Android manifest constant) instead of Expo's schema-defined enum values (`"resize"` or `"pan"`).

### Evidence (sanitized)

`npx expo-doctor` failed its `app.json` schema check with: `Error: Problem with app.json: should be equal to one of the allowed values ("resize", "pan") at "android.softwareKeyboardLayoutMode"`.

### Potential impact

`npx expo-doctor` exits non-zero on schema validation, and Expo prebuild plugins expecting `"resize"` or `"pan"` may ignore or mis-map the Android `windowSoftInputMode` setting.

### Suggested follow-up or investigation

Update `expo.android.softwareKeyboardLayoutMode` from `"adjustResize"` to `"resize"` under separate maintainer authorization and verify Android keyboard behavior on form screens.

### Remediation evidence

Recorded 2026-12-22 under maintainer decision `DEC-DEP-04`.

- Updated `mobile-app/app.json` `expo.android.softwareKeyboardLayoutMode` from `"adjustResize"` to `"resize"`.
- Verified `npx expo-doctor` `app.json` schema check now passes (`0` schema errors).
- Verified `npx expo config --type prebuild --json` resolves `android.softwareKeyboardLayoutMode` to `"resize"`, and inspected `@expo/config-plugins/build/android/WindowSoftInputMode.js` (`MAPPING.resize === "adjustResize"`), confirming generated `AndroidManifest.xml` emits `android:windowSoftInputMode="adjustResize"`.
- Interactive on-device Android soft-keyboard layout verification was not executed during this session because no Android device or running emulator was attached (`adb devices` returned an empty device list); verify on-screen form keyboard resizing during the next Android development-build smoke run.

### Related references

`mobile-app/app.json`, `DEC-DEP-04`

## ISSUE-061 — Windows Sync Service omits installationId on Core verify-customer bootstrap

- Project: sync-service / backend-api
- Location (relative path and symbol/line): `sync-service/src/Dentrooper360SyncService.Worker/Clinic/ClinicApiClient.cs` (`VerifyCustomerAsync`, lines 78–96); `backend-api/src/Clinic.Api/Controllers/AuthController.cs` (`VerifyCustomer`, lines 49–58)
- Category: Security
- Severity: Medium
- Confidence: Confirmed
- Status: Remediated
- Discovered during: Authentication Refactoring — Phase 2 (cutover & installation-binding review)

### Description

`GET /api/auth/verify-customer` accepts an optional `installationId` query parameter and binds `CoreSession.InstallationId` and the `Core` JWT `installation_id` claim when provided, but `ClinicApiClient.VerifyCustomerAsync` in `sync-service` sends only `customerId` and `productId` (alongside the shared static `X-Api-Key` secret; see `ISSUE-023`). Modifying `sync-service` and CRM provisioning was outside authorized Phase 2 scope.

### Evidence (sanitized)

`ClinicApiClient.VerifyCustomerAsync` constructs `api/auth/verify-customer?customerId=...&productId=...` without an `installationId` query parameter, leaving `CoreSession.InstallationId` `null` for Windows Sync Service sessions.

### Potential impact

Core sessions issued to Windows Sync Service cannot distinguish or revoke individual Windows installations independently when multiple hosts possess the shared `X-Api-Key` for a customer, and `installationId` cannot yet be made mandatory on `verify-customer` without breaking existing Windows Sync Service deployments.

### Suggested follow-up or investigation

In a separately authorized Windows Sync Service + CRM provisioning phase, generate/persist a stable per-installation identifier on the Windows Service host, pass `installationId` on `GET /api/auth/verify-customer`, and transition away from shared static `X-Api-Key` bootstrap (`ISSUE-023`).

### Related references

`ISSUE-023`, `backend-api/src/Clinic.Application/Security/CUTOVER.md`

### Remediation evidence

Recorded 2026-12-24 during Authentication Refactoring — Phase 4. `ClinicApiClient.VerifyCustomerAsync` now sends `installationId`. The value is a GUID created once per tenant configuration directory by `FileCoreInstallationIdStore` (`core-installation.json`), so new Windows Sync Service `CoreSession` rows are bound to an installation. Migrated legacy sessions are rebound on first use. Making `installationId` mandatory on the backend, and the shared `X-Api-Key` bootstrap, remain open under `ISSUE-066` and `ISSUE-023`.

## ISSUE-062 — Anonymous failed pair attempts can temporarily lock a valid device registration

- Project: backend-api
- Location (relative path and symbol/line): `backend-api/src/Clinic.Infrastructure/Repositories/Auth/DevicePairingRepository.cs` (`RecordFailureAsync`); `backend-api/src/Clinic.Application/Security/Pairing/DevicePairingService.cs` (`PairAsync`)
- Category: Security
- Severity: Low
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Authentication Refactoring — Phase 3 (pre-integration backend verification)

### Description

`POST /api/auth/pair` is anonymous. Failed attempts that present a known `device_id` increment the failure counter on that device's rows, including already-paired registrations, and after `DevicePairingDefaults.MaxFailedAttempts` (3) lock every pairing of the device for `LockoutDuration` (10 minutes).

### Evidence (sanitized)

Phase 3 removed the destructive effects: failed attempts no longer overwrite a paired registration's product, key hashes or metadata, and a locked pairing makes refresh fail with `DEVICE_LOCKED` without consuming the refresh token or revoking credentials (`AuthCredentialIntegrityContractTests.FailedPairingAttempts_NeverOverwriteValidRegistration_AndLockoutDoesNotRevokeDeviceCredentials`). The temporary lockout itself is unchanged.

### Potential impact

Someone who learns a device identifier can block that device's login, refresh, clinic switch and sync for up to 10 minutes at a time (rate limited to 30 auth requests per minute per client IP). No credential is lost.

### Suggested follow-up or investigation

Decide whether pairing brute-force protection should count failures only against unpaired rows, or be keyed per client address instead of per device, so that paired registrations cannot be locked by unauthenticated callers.

### Related references

`backend-api/src/Clinic.Api/Security/MODULE.md` (`DEVICE_LOCKED`)

## ISSUE-063 — Policy-pinned token recycle still decodes the refresh token and is not scoped

- Project: mobile-app
- Location (relative path and symbol/line): `mobile-app/src/core/session/refresh/sessionRefresh.ts` (`performSessionRefresh`, `recycleTokens`)
- Category: Security
- Severity: Low
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Authentication Refactoring — Phase 3 (mobile integration)

### Description

`sessionRefresh.ts` is covered by a hash-locked architecture exception, so Phase 3 did not edit it. It still calls `readAccessTokenCustomerId(refreshToken)` to capture the clinic, and `recycleTokens` keeps one process-wide single-flight promise that is not keyed by clinic, provider or session generation.

### Evidence (sanitized)

Refresh tokens are opaque, so the decode always returns `null`. `refreshSession` now treats a `null` capture as "use the active clinic", so the decode has no effect. Request retries are scoped outside this file by `runScopedRefresh` and `retryUnauthorizedRequest`, which refuse to refresh or retry once the request's scope has changed. `scopedRequestRetry.test.ts` covers stale scopes.

### Potential impact

A request issued just after a clinic switch can join a refresh started for the previous clinic. `persistSession` discards that stale result, so no credential crosses clinics, but the request may fail once and be returned to the caller instead of being retried.

### Suggested follow-up or investigation

Reassess the exception hash so the residual decode can be removed and the single flight keyed by clinic and session generation.

### Register note (2026-12-24)

Authentication Refactoring — Phase 5 added `handleStaleSessionWrite.ts` (archiving a rotated refresh token into `persistClinicRefreshToken(capturedCustomerId, ...)` when another clinic became active mid-flight while `capturedCustomerId` remains registered, or throwing `CredentialWriteRejectedError` for revocation if removed/wiped) and isolated terminal refresh failures in `refreshSession.ts` so a stale clinic refresh failure clears only that stale clinic's vault without wiping the active clinic (`phase5SessionIsolation.test.ts`). The hash-locked `sessionRefresh.ts` file itself remains unchanged (`Deferred`).

### Related references

`mobile-app/src/core/session/refresh/runScopedRefresh.ts`; `mobile-app/architecture-policy.json` (pinned exceptions).

## ISSUE-064 — Unsynced changes left after provider logout are pushed under the next provider's session

- Project: mobile-app
- Location (relative path and symbol/line): `mobile-app/src/core/session/completeProviderLogout.ts`; `mobile-app/src/core/sync/synchronize.ts`
- Category: Security
- Severity: Medium
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Authentication Refactoring — Phase 3 (mobile integration)

### Description

Provider logout attempts a final synchronization with the departing provider's session, then keeps the clinic database. Changes that could not be pushed (offline, server error) stay local and are pushed after the next sign-in, under whichever provider signs in next.

P1-05 isolates leftover local queues in operator-scoped SQLite files so the next operator cannot open or submit the previous operator's pending rows. P1-05 remediation seals those handles immediately on logout and binds synchronization to the originating session generation. P1-06 adds operator-scoped SQLCipher keys and retains those keys across logout so the original operator can reopen pending work. P1-06 remediation persists encryption-version metadata and serializes database and key lifecycle operations. The Phase 1 completion audit persists definitive encryption provenance only after a successful open, serializes shared pending deletion queues, and seals clinical writes during inspection and removal. Native verification of that isolation and encryption remains outstanding, so this issue stays Deferred until native evidence is recorded.

### Evidence (sanitized)

The previous full device logout deleted those changes after a failed sync. Phase 3 keeps the device and its data; the unsynced-change confirmation now says changes sync after the next sign-in. Provider-specific data filtering is deferred by the Phase 3 scope.

### Potential impact

Server audit attribution for those changes names the next provider rather than the author.

### Suggested follow-up or investigation

Record the authoring provider on local changes and have the server attribute pushes by row author, or block provider logout while unsynced changes remain, as part of the deferred provider-specific data work.

### Related references

`mobile-app/src/core/security/MODULE.md` (Provider logout).

## ISSUE-065 — Offline provider logout does not retry server revocation

- Project: mobile-app
- Location (relative path and symbol/line): `mobile-app/src/core/security/session/revokeProviderSessionBestEffort.ts`; `persistPendingProviderRevocation.ts`; `retryPendingProviderRevocations.ts`
- Category: Security
- Severity: Low
- Confidence: Confirmed
- Status: Remediated
- Discovered during: Authentication Refactoring — Phase 3 (mobile integration)

### Description

Provider logout revokes the provider session best-effort. When the device is offline, the local credential is deleted but the server-side session is not revoked, and the client previously kept no record to retry the revocation later.

### Evidence (sanitized)

Final Acceptance Hardening records a revocation-only SecureStore obligation before local deletion. The live provider session is removed, so the logged-out account is not usable. The next launch retries `POST /api/auth/logout` with `X-Provider-Session` and drops the record on success or a terminal 401. `finalAcceptanceHardening.test.ts` covers the offline queue and retry.

### Potential impact

Until the retry succeeds, a copy of the provider session token obtained before logout remains valid on the server.

### Suggested follow-up or investigation

None for the client retry path. A stolen copy still works until revocation succeeds or the session expires.

### Related references

ISSUE-064.

## ISSUE-066 — Core provisioning with the shared API key cannot enforce revocation

- Project: backend-api / sync-service
- Location (relative path and symbol/line): `backend-api/src/Clinic.Api/Controllers/AuthController.cs` (`VerifyCustomer`); `sync-service/src/Dentrooper360SyncService.Worker/Clinic/Auth/CoreAuthSessionService.cs` (`ProvisionUnlockedAsync`)
- Category: Security
- Severity: Medium
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Authentication Refactoring — Phase 4 (Windows Sync Service integration)

### Description

`GET /api/auth/verify-customer` issues a new `CoreSession` to any caller that presents the shared `X-Api-Key` and a valid customer and product. `installationId` is optional and is not authenticated. After `SESSION_REVOKED` or `REFRESH_TOKEN_REUSE_DETECTED`, the Windows Sync Service persists a blocked state and stops provisioning automatically. That block is client-side only. Saving the tenant in the Manager clears it, and any other holder of the key can provision regardless.

### Evidence (sanitized)

`CrmApiKeyAuthorizeAttribute` compares the header with the single configured `Crm:ApiKey`. `CoreCustomerAuthService.VerifyAsync` checks CRM customer validity only; it does not consult revoked sessions or installation identifiers. The backend accepts a missing `installationId`.

### Potential impact

Revoking a Core session ends that session but does not keep the installation, or a party holding a copied key, from obtaining a new one. Installation binding identifies sessions for audit and revocation, but proves nothing about who requested them.

### Suggested follow-up or investigation

Replace the shared bootstrap key with per-installation provisioning credentials issued by CRM. Then make `installationId` mandatory and reject provisioning for revoked installations.

### Related references

`ISSUE-023`, `ISSUE-061`, `backend-api/src/Clinic.Application/Security/CUTOVER.md`, `sync-service/docs/Synchronization-Service-Architecture.md` (Core authentication).

## ISSUE-067 — A lost refresh response blocks Windows Sync Service authentication

- Project: sync-service / backend-api
- Location (relative path and symbol/line): `sync-service/src/Dentrooper360SyncService.Worker/Clinic/Auth/CoreAuthSessionService.cs` (`RefreshUnlockedAsync`, `PersistActive`); backend `POST /api/auth/refresh`
- Category: Bug
- Severity: Low
- Confidence: Confirmed
- Status: Deferred
- Discovered during: Authentication Refactoring — Phase 4 (Windows Sync Service integration)

### Description

Core refresh credentials are single use and have no reuse grace window. If the server rotates the credential but the response never arrives (a timeout after the server committed), or the service stops between receiving the rotated credential and persisting it, the next refresh presents the consumed credential. The backend answers `REFRESH_TOKEN_REUSE_DETECTED` and revokes the session family. The service then persists a blocked state.

### Evidence (sanitized)

The service persists every rotation atomically before using it, and keeps the rotated credential in memory if the write fails. A write failure followed by a restart, or a lost response, still leads to reuse detection. This is covered by design, not by a test, because it depends on server-side commit timing.

### Potential impact

Synchronization for the tenant stops until an operator saves the tenant in the Manager. No data is lost, and no credential is exposed.

### Suggested follow-up or investigation

Consider a short backend grace window that returns the same rotated pair for an immediate retry of the previous credential, or an idempotency key on refresh.

### Register note (2026-12-24)

Authentication Refactoring — Phase 5 isolated `CoreAuthSessionService.RefreshUnlockedAsync` from short-lived caller slice timers (such as `PersonPhotoSyncOrchestrator`'s 20-second slice budget) with a bounded 30-second rotation completion timeout, preventing client-side slice cancellation from dropping an in-flight single-use rotation (`CoreAuthSessionServiceTests.Short_lived_caller_cancellation_mid_refresh_does_not_abort_single_use_token_rotation`). True network drops or host crashes after server commit remain Deferred.

### Related references

`ISSUE-066`.

## ISSUE-068 — Resetting tenant credentials does not revoke the server-side Core session

- Project: sync-service
- Location (relative path and symbol/line): `TenantAuthSessionProvider.RemoveAsync`; `CoreSessionRevoker`; `ManagerWorkspace`
- Category: Security
- Severity: Low
- Confidence: Confirmed
- Status: Remediated
- Discovered during: Authentication Refactoring — Phase 4 (Windows Sync Service integration)

### Description

Saving a tenant in the Manager previously deleted `clinic-core-refresh.bin` without calling `POST /api/auth/logout`.

### Evidence (sanitized)

Final Acceptance Hardening quiesces the session, reads the active refresh credential, attempts logout with a 2-second timeout, then deletes the local file. The Manager performs the same best-effort revoke when the service is stopped. Network failure, a missing clinic URL, or an already blocked record still allow the local reset. The leftover server session then ends at the 90-day inactivity limit. `TenantResourceTests` and `CoreSessionRevokerTests` cover the success path and the non-blocking failure path.

### Potential impact

If revocation cannot reach the server, a copied refresh credential obtained before the reset remains usable until it expires.

### Suggested follow-up or investigation

None for the local reset path. Enforceable installation revocation still depends on ISSUE-066.

### Related references

`ISSUE-066`.

## ISSUE-069 — Tenants that share a configuration directory share Core credential files

- Project: sync-service
- Location (relative path and symbol/line): `TenantLayout.DirectoriesOverlap`; `TenantRegistryStore.Upsert`; `FileTenantRegistry`
- Category: Bug
- Severity: Low
- Confidence: Confirmed
- Status: Remediated
- Discovered during: Authentication Refactoring — Phase 4 (Windows Sync Service integration)

### Description

Credential and installation files are stored per tenant configuration directory. `tenants.json` previously allowed two entries to resolve to the same folder or to nested folders.

### Evidence (sanitized)

Final Acceptance Hardening canonicalizes resolved directories. The Manager rejects an upsert whose directory overlaps another tenant. The Worker skips a later index entry that overlaps an already loaded tenant. `TenantRegistryStoreTests` and `TenantRegistryTests` cover both paths.

### Potential impact

None while the overlap checks remain in the Manager and Worker.

### Suggested follow-up or investigation

None.

### Related references

`sync-service/docs/Tenant-Registry.md`.

## Entry template

Copy this template for each distinct finding. Use a stable unique identifier and link related entries rather than duplicating them.

```markdown
## ISSUE-000 — Short title
- Project:
- Location (relative path and symbol/line):
- Category: Bug / Security / Architecture / Performance / Technical debt / Documentation / Test gap
- Severity: Critical / High / Medium / Low / Unassessed
- Confidence: Confirmed / Suspected
- Status: Deferred
- Discovered during:

### Description

### Evidence (sanitized)

### Potential impact

### Suggested follow-up or investigation

### Related references
```

