# Known Issues and Deferred Findings

This register tracks findings discovered during structural cleanup. Recording an issue does not authorize remediation. Avoid including credentials, patient information or sensitive exploit details; report sensitive findings through an appropriate restricted channel.

No findings have been entered in this initial template. This does not imply the codebase is free of defects.

Findings below were recorded during the backend assessment. See `backend-api/docs/maintenance/codebase-assessment.md` for structural findings that remain in cleanup scope.

## Urgent security notes

A High NuGet advisory was reported for a transitive package used by the backend. Details are in ISSUE-004. Dependency upgrades are outside the active cleanup scope.

A local photo-workflow test recreates a dedicated database on the developer machine. Details are in ISSUE-008. No production credentials or patient data are recorded here.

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
- Confidence: Suspected
- Status: Deferred
- Discovered during: Backend codebase assessment (BE-030)



### Description

Login success, login failure, and password-hash updates look up a provider by id without a `CustomerId` predicate. Reads used for authentication do filter by customer.

### Evidence (sanitized)

Update methods query `Providers` by `item.Id == providerId` only.

### Potential impact

If provider ids were ever reused across customers, a write could target the wrong tenant row. Current ids are usually customer-qualified.

### Suggested follow-up or investigation

Confirm identifier uniqueness, then add tenant predicates only in an authorized remediation task.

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
- Status: Deferred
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

