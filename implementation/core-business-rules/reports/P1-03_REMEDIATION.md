# P1-03 operator session security and performance remediation

| Field | Value |
| --- | --- |
| Date | 2026-12-31 |
| Branch | `feature/core-business-rules-integration` |
| Starting commit | `465134c1` |
| Task | [P1-03](../phases/phase-01/P1-03.md) remediation (REV-301, REV-302, REV-303, REV-304, REV-305) |
| Mapping | [CORE_TO_MOBILE_MAPPING.md](../CORE_TO_MOBILE_MAPPING.md) |
| Status | Implemented — Unverified |
| Next task | P1-04 is not started |

## Scope

Operator session security and performance remediation only. The approved operator-session architecture is unchanged. Trusted outbox attribution, local database isolation, Core ingestion, permission evaluation and P1-04 were not started. The EF migration was written and not applied. No Core SQL was executed. No development or Core database was migrated or reset.

Dual-session transport, device pairing, refresh rotation, credential redaction and audit safeguards were preserved.

## Findings addressed

### REV-301 — Database-level tenant isolation

Operator sessions keep `FK_operator_sessions_operator_tenant` on `(customer_id, operator_id)`.

Provider relationships now use `FK_operator_sessions_provider_tenant` on `(customer_id, provider_id)` against `AK_providers_customer_id_id`. Cascade delete from providers is preserved.

Pairing `customer_id` remains nullable so unpaired registrations stay valid. Alternate keys cannot contain nulls, and a computed key column cannot be used because pairing a device changes `customer_id`. The pairing principal is therefore a stored non-null `principal_customer_id`:

- unpaired rows store the empty GUID
- paired rows store the pairing `customer_id`
- `CK_device_pairings_principal_customer_id` keeps the two values aligned
- `AK_device_pairings_id_principal_customer_id_device_id` is the foreign-key target

Operator sessions now use `FK_operator_sessions_pairing_tenant_device` on `(device_pairing_id, customer_id, device_id)`. An unpaired pairing cannot match a session. Cascade delete from pairings is preserved, so registration removal still deletes the associated sessions.

SQL Server cascade-path review: sessions still cascade from providers and pairings; the operator foreign key remains Restrict. The new pairing alternate key does not introduce a second cascade path to `operator_sessions`.

EF cannot modify alternate-key properties. Claiming an unpaired registration therefore updates `customer_id` and `principal_customer_id` in one relational `ExecuteUpdate`. The in-memory test store deletes and reinserts the same pairing id.

Negative SQLite tests prove that cross-tenant provider rows, cross-tenant pairing rows and mismatched device ids cannot be persisted. Matching tenant rows still persist. Unpaired registrations still persist with null `customer_id`. Claiming an unpaired registration still allows a later operator session.

### REV-302 — Monotonic session activity

Relational activity updates are one atomic `ExecuteUpdate`:

- `last_activity_at` becomes the later of the stored value and the request time
- sliding `expires_at` becomes the later of the stored value and the candidate expiry, capped at `absolute_expires_at`
- the `WHERE` clause requires a non-revoked session, a non-empty operator id, and both expirations still in the future

Expired or revoked sessions therefore cannot be revived. Out-of-order updates cannot move `last_activity_at` or sliding expiration backwards.

### REV-303 — Session validation performance

P1-03 `ValidateAndTouchAsync` executed 10 SQLite commands. After remediation the same path executes 6:

| Order | Command | Purpose |
| --- | --- | --- |
| 1 | Session lookup by credential hash | Load session eligibility fields. The projection returns an empty credential hash. |
| 2 | Operator eligibility lookup | Load operator, provider, person and membership eligibility in one query. Password is not selected. |
| 3 | Monotonic activity update | Advance `last_activity_at` and sliding expiration under the REV-302 predicates. |
| 4 | Session reload by id | Re-read session state after the activity update. The projection returns an empty credential hash. |
| 5 | Operator eligibility recheck | Detect concurrent disablement, lockout, expiry or provider reassignment. Password is not selected. |
| 6 | Session confirm by id | Re-read revocation, expiry and identity before the final validation result. |

Login still uses `GetByIdAsync` on the operator repository, which continues to load the stored password hash. Session validation uses `GetEligibilityByIdAsync`.

No cache or new technology was added. Tenant isolation, account eligibility, reassignment detection and revocation checks remain.

Prepared SQL Server verification: `P103RemediationSqlServerTests.SqlServer_SessionValidationLookup_IsPreparedToSeekCredentialHash` inspects the credential-hash query text and the unique `UX_operator_sessions_credential_hash` index. Actual SQL Server execution plans were not captured because SQL Server integration remains unauthorized.

### REV-304 — Issuance and revocation concurrency

Canonical parent-first lock order is now:

1. `device_pairings`
2. `core_sessions` / `device_sessions` when the refresh path is device-bound
3. `operators` / `providers` for session issuance
4. `operator_sessions`
5. `session_refresh_tokens`
6. `registration_recovery_credentials`

Issuance begins a relational transaction, locks the pairing, operator and provider rows, rechecks the active device session and operator eligibility, inserts the session, optionally records login success, then commits.

Operator-wide revocation locks the operator row, then revokes matching sessions. Provider-wide revocation locks the provider row, then revokes matching sessions. Registration-wide revocation in `OperatorSessionRepository` locks the pairing row, then revokes matching sessions. `SessionRefreshTokenRepository` already locked the pairing before registration-wide credential revocation.

Operator-wide and provider-wide revocation do not lock the pairing after the operator or provider row, which preserves the issuance lock order and the existing deadlock-prevention sequence. Relational issuance and revocation continue to use the EF execution strategy and a database transaction.

A security-driven revoke that commits after a concurrent issuance waits on the same parent row, then revokes the newly inserted session. Ordered and concurrent SQLite tests cover disable-then-issue, issue-then-operator-revoke, provider-deactivate-then-issue, issue-then-provider-revoke, registration-revoke-then-issue, issue-then-registration-revoke, and concurrent disable plus issuance plus operator revocation.

### REV-305 — Final session validation

After the confirm reload, `FinalizeValidation` checks current server time, sliding expiration, absolute expiration, revocation, required operator identity and device/customer binding. A missing confirm row is treated as revoked. A valid authorization context is returned only when those checks still pass.

The request-authorization consistency boundary is that completed final validation. A later request observes a subsequent revoke or expiry. Mandatory live Core authorization before clinical writes remains a later requirement.

## Transaction boundaries

| Operation | Boundary |
| --- | --- |
| Login issuance | One relational transaction: lock pairing, operator, provider; recheck device session and eligibility; insert session; record login success; commit or roll back |
| Session validation | Sequential reads and one monotonic activity update. The final in-memory check uses current server time after the confirm reload. |
| Operator-wide revocation | One relational transaction: lock operator; revoke matching sessions |
| Provider-wide revocation | One relational transaction: lock provider; revoke matching sessions |
| Registration-wide session revocation | One relational transaction: lock pairing; revoke matching sessions |
| Pairing claim | One combined update of `customer_id` and `principal_customer_id` for an existing unpaired relational row |

## Changed files

Application and API:

- `backend-api/src/Clinic.Application/Security/Authentication/IAuthOperatorRepository.cs`
- `backend-api/src/Clinic.Application/Security/Sessions/IOperatorSessionRepository.cs`
- `backend-api/src/Clinic.Application/Security/Sessions/OperatorSessionService.cs`
- `backend-api/src/Clinic.Application/Security/MODULE.md`
- `backend-api/src/Clinic.Api/Security/MODULE.md`

Infrastructure:

- `backend-api/src/Clinic.Infrastructure/Persistence/ClinicDbContext.cs`
- `backend-api/src/Clinic.Infrastructure/Persistence/Configurations/DevicePairingTableConfiguration.cs`
- `backend-api/src/Clinic.Infrastructure/Persistence/Configurations/OperatorSessionTableConfiguration.cs`
- `backend-api/src/Clinic.Infrastructure/Persistence/Migrations/20261231054500_HardenOperatorSessionTenantRelationships.cs`
- `backend-api/src/Clinic.Infrastructure/Persistence/Migrations/20261231054500_HardenOperatorSessionTenantRelationships.Designer.cs`
- `backend-api/src/Clinic.Infrastructure/Persistence/Migrations/ClinicDbContextModelSnapshot.cs`
- `backend-api/src/Clinic.Infrastructure/Repositories/Auth/AuthOperatorRepository.cs`
- `backend-api/src/Clinic.Infrastructure/Repositories/Auth/DevicePairingRepository.cs`
- `backend-api/src/Clinic.Infrastructure/Repositories/Auth/OperatorSessionRepository.cs`
- `backend-api/src/Clinic.Infrastructure/Repositories/Auth/SessionRefreshTokenRepository.cs`

Tests:

- `backend-api/tests/Clinic.Tests/Auth/AuthServiceTests.cs`
- `backend-api/tests/Clinic.Tests/Auth/OperatorSessionRelationalTests.cs`
- `backend-api/tests/Clinic.Tests/Auth/OperatorSessionRemediationTests.cs`
- `backend-api/tests/Clinic.Tests/Auth/P103RemediationSqlServerTests.cs`
- `backend-api/tests/Clinic.Tests/Persistence/P103MigrationSourceReviewTests.cs`
- `backend-api/tests/Clinic.Tests/Persistence/P103SqlServerMigrationTests.cs`

Documentation:

- P1-03 specification, mapping, progress, traceability, test matrix, risk register, master plan, workspace README, phase README and this report

## Performance measurements

| Measurement | P1-03 baseline | Remediation |
| --- | --- | --- |
| `ValidateAndTouchAsync` SQLite commands | 10 | 6 |
| Password column in validation SQL | Present on operator lookup | Absent |
| Session credential hash returned to validation | Loaded with the session row | Projected as empty |

## Verification

| Command | P1-03 | P1-03 remediation |
| --- | --- | --- |
| `dotnet build Clinic.slnx -c Debug` | Passed, 0 warnings, 0 errors | Failed. Debug API binaries were locked by `Clinic.Api` PID 2692. Debug builds of `Clinic.Application` and `Clinic.Infrastructure` passed with 0 warnings and 0 errors. |
| `dotnet build Clinic.slnx -c Release` | Passed, 0 warnings, 0 errors | Passed, 0 warnings, 0 errors |
| `dotnet test tests/Clinic.Tests/Clinic.Tests.csproj -c Release --filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"` | 440 passed, 1 failed, 16 skipped, 457 total | 459 passed, 1 failed, 20 skipped, 480 total |

The remaining expected failure is the pre-existing `CorePushEngineTests.Payment_MissingRequiredCurrency_SkipsTheRow`.

Remediation added 23 tests. The filtered total increased from 457 to 480. Passed tests increased from 440 to 459. Skipped tests increased from 16 to 20: the three prepared `P103RemediationSqlServerTests` and `P103SqlServerMigrationTests.RollbackTenantRelationshipMigration_RestoresIdOnlyProviderAndPairingKeys`.

Targeted Release run of remediation, relational, architecture, pairing, migration-source, Phase 2 lifecycle and mobile-sync authorization tests: 85 passed, 0 failed, 0 skipped, 85 total.

Not run without authorization: isolated SQL Server migration apply/rollback, development database migrate, Core SQL, unfiltered `PersonPhotoSqlServerWorkflowTests`, SQL Server auth integration tests, and SQL Server execution-plan capture.

## Outstanding SQL Server verification

These items remain unverified and must not be marked complete from SQLite or in-memory evidence:

1. Isolated apply and rollback of `20261231045321_RenameProviderSessionsToOperatorSessions` and `20261231054500_HardenOperatorSessionTenantRelationships`.
2. SQL Server confirmation that tenant-aware provider and pairing foreign keys reject cross-tenant and mismatched-device inserts.
3. SQL Server translation of the monotonic activity `CASE` update, eligibility projection and issuance/revocation locks.
4. SQL Server execution plans for the credential-hash lookup and eligibility query.

Do not apply these migrations to the development backend database or any Core database without maintainer authorization.

## Remaining limitations

- Device sessions still reference pairings by pairing id only. That relationship was outside this remediation.
- `principal_customer_id` is a stored pairing principal required because `customer_id` is nullable and changes when a device is paired.
- The in-memory test store claims an unpaired registration by deleting and reinserting the same pairing id. Relational stores use one combined update.
- Request authorization remains distinct from later live Core authorization before clinical writes.
- P1-04 trusted outbox attribution, local database isolation, Core ingestion and permission evaluation were not started.
- Maintainer review of P1-03 and this remediation is required before P1-04 starts.
