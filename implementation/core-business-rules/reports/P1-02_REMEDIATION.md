# P1-02 authentication security remediation

| Field | Value |
| --- | --- |
| Date | 2026-12-31 |
| Branch | `feature/core-business-rules-integration` |
| Starting commit | `631498babae851cfa8ee728ada3ae93a67e03037` |
| Task | [P1-02](../phases/phase-01/P1-02.md) remediation (REV-201, REV-202, REV-203, REV-204) |
| Mapping | [CORE_TO_MOBILE_MAPPING.md](../CORE_TO_MOBILE_MAPPING.md) |
| Status | Implemented — Unverified |
| Next task | P1-03 is not started |

## Scope

Authentication security remediation only. Core ingestion, permission evaluation, clinical authorization retargeting and P1-03 were not started. The EF migration was generated and not applied. No Core SQL was executed. No development or Core database was migrated or reset.

The existing five-attempt, 15-minute lockout policy is unchanged. Dual-session transport, device pairing, refresh rotation and session security safeguards were preserved.

## Findings addressed

### REV-201 — Atomic authentication state

Relational failed-login handling now updates `failed_login_attempts` and `locked_until` in one `ExecuteUpdate`. The same statement:

- increments the counter, or resets it to 1 when `locked_until` has expired;
- sets `locked_until` when the resulting count reaches 5;
- clears an expired `locked_until` when the resulting count is still below 5.

SQL `SET` expressions evaluate against the pre-update row, so concurrent failures cannot interleave between the counter write and the lockout write. The 5-attempt / 15-minute policy is unchanged.

Successful login is a conditional update. It resets mobile authentication state only when the operator is still active, account-enabled, Core-unlocked, linked to a provider, not mobile-locked, and not expired. A concurrent lockout therefore cannot be cleared by a late success.

Authentication-state updates still write only `failed_login_attempts`, `locked_until` and `last_successful_login_at`. Core fields `is_locked`, `is_active`, `is_account_enabled`, `has_expiry` and `expires_at` are not modified.

Production correctness uses database-backed `ExecuteUpdate` predicates. The process-local `SemaphoreSlim` remains only for non-relational in-memory test stores.

### REV-202 — Username lookup efficiency

Username lookup now loads at most two tenant-scoped matches. Zero matches and more than one match still fail closed. Ambiguous usernames do not increment a failed-login counter.

`Username.ToLower()` is not sargable on `IX_operators_customer_id_username`. On SQL Server, lookup first tries `username` equality, which can use that index when the database collation is case-insensitive. Case-insensitive matching is then confirmed with the existing `LOWER(username)` query so approved login semantics stay case-insensitive when collation is case-sensitive.

SQLite and in-memory stores keep the `LOWER(username)` path because those providers are typically case-sensitive.

Remaining Core collation dependency: hosted SQL Server / Core `Loginname` collation is unverified. Equality is index-compatible on a case-insensitive collation. The `LOWER(username)` fallback preserves current matching and cannot seek the username index. See [CORE_TO_MOBILE_MAPPING.md](../CORE_TO_MOBILE_MAPPING.md).

### REV-203 — Operator audit attribution

Authentication audits now store nullable `operator_id` separately from `provider_id`.

- Login success records the authenticated operator and linked provider.
- Login failure records the resolved operator when lookup succeeded.
- Account lockout records the resolved operator.
- Missing or ambiguous usernames leave `operator_id` null.

`HttpContextAuthAuditDecorator` copies `OperatorId`. Audit persistence and logs still redact passwords, hashes and raw session credentials.

Remaining P1-03 audit work:

- logout operator attribution;
- `/api/auth/me` and current-user audits;
- refresh and session-validation audits;
- clinical-denial and sync audit attribution, which still uses the linked provider until clinical authorization is retargeted.

### REV-204 — Login success consistency

Login now revalidates operator eligibility after password verification, issues the clinical session, and only then records successful-login state.

A failed session issuance no longer writes `last_successful_login_at` or resets the failed-login counter.

If issuance succeeds and the conditional success update fails, or if a post-issuance re-read finds the operator locked or ineligible, the issued session is revoked and login is not treated as successful.

`ProviderSessionService.IssueAsync` still rechecks operator eligibility, lockout and expiry before insert. Session insert remains bound to an active device session. The remaining window after the final re-read is covered by existing session validation, which already refuses a locked or ineligible operator.

## Schema

Unapplied migration `20261231041717_AddAuthAuditOperatorId`:

- nullable `auth_audit_logs.operator_id`
- index `IX_auth_audit_logs_operator_id_occurred_at`

No foreign key was added, matching the existing audit identifier columns. P1-01 and P1-02 migrations remain unapplied.

## Changed files

Authentication and sessions:

- `backend-api/src/Clinic.Application/Security/Authentication/IAuthOperatorRepository.cs`
- `backend-api/src/Clinic.Application/Security/Sessions/AuthService.cs`
- `backend-api/src/Clinic.Infrastructure/Repositories/Auth/AuthOperatorRepository.cs`

Audit:

- `backend-api/src/Clinic.Application/Security/Audit/AuthAuditEvent.cs`
- `backend-api/src/Clinic.Infrastructure/Persistence/Models/AuthAuditLog.cs`
- `backend-api/src/Clinic.Infrastructure/Persistence/Configurations/AuthAuditLogTableConfiguration.cs`
- `backend-api/src/Clinic.Infrastructure/Security/Audit/EfAuthAuditService.cs`
- `backend-api/src/Clinic.Api/Security/HttpContextAuthAuditDecorator.cs`

Persistence:

- `backend-api/src/Clinic.Infrastructure/Persistence/Migrations/20261231041717_AddAuthAuditOperatorId.cs`
- matching Designer and `ClinicDbContextModelSnapshot.cs`

Tests:

- `backend-api/tests/Clinic.Tests/Auth/AuthOperatorLockoutConcurrencyTests.cs`
- `backend-api/tests/Clinic.Tests/Auth/AuthOperatorLookupTests.cs`
- `backend-api/tests/Clinic.Tests/Auth/AuthServiceTests.cs`
- `backend-api/tests/Clinic.Tests/Auth/EfAuthAuditServiceTests.cs`
- `backend-api/tests/Clinic.Tests/Contracts/AuthOperatorLoginContractTests.cs`

Documentation:

- P1-02 specification, mapping, progress, test matrix, risk register, phase README, master plan, workspace README, P1-02 results pointer, P1-03 current-state note, security module notes and this report

## Tests

| Finding | Evidence |
| --- | --- |
| REV-201 concurrent failures | `ConcurrentFailedLogins_IncrementTheOperatorCounterAtomically` |
| REV-201 mixed success and failure | `ConcurrentMixedSuccessAndFailure_DoesNotClearAConcurrentLockout` |
| REV-201 threshold and expired lockout | `FifthFailedLogin_LocksTheOperatorAtomically`, `ExpiredLockout_FailureResetsTheCounterAndClearsTheLock`, `ExpiredLockout_SuccessIsAllowedAndResetsMobileState`, `ActiveLockout_SuccessDoesNotClearMobileOrCoreLockState` |
| REV-202 lookup bounds, case and tenant isolation | `FindByCustomerAndUsername_IsCaseInsensitiveAndTenantScoped`, `FindByCustomerAndUsername_DuplicateUsernamesFailClosed`, `FindByCustomerAndUsername_SameUsernameInAnotherCustomer_DoesNotReturnForeignOperator`, `Login_CaseInsensitiveUsername_AuthenticatesTheSameOperator`, `Login_DuplicateUsernamesInSameCustomer_FailClosed` |
| REV-203 operator vs provider audit attribution | `LoginAsync_Success_AuditsOperatorAndProviderSeparately`, `LoginAsync_UnresolvedUsername_LeavesOperatorAuditAttributionNull`, `Login_UnresolvedUsername_LeavesOperatorAuditAttributionNull`, operator login contract success/failure/lockout audit assertions, `EfAuthAuditServiceTests.RecordAsync_PersistsAppendOnlyRowWithoutSecrets` |
| REV-204 failed issuance does not record success | `LoginAsync_FailedSessionIssuance_DoesNotRecordSuccessfulLogin` |

Existing P1-02 login, lockout, pairing and device-session tests remained in the filtered suite.

## Verification vs baselines

| Command | P1-02 | P1-02 remediation |
| --- | --- | --- |
| `dotnet build Clinic.slnx -c Debug` | Passed, 0 warnings, 0 errors | Passed, 0 warnings, 0 errors |
| `dotnet build Clinic.slnx -c Release` | Passed, 0 warnings, 0 errors | Passed, 0 warnings, 0 errors |
| `dotnet test tests/Clinic.Tests/Clinic.Tests.csproj -c Release --filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"` | 401 passed, 1 failed, 11 skipped, 413 total | 414 passed, 1 failed, 11 skipped, 426 total |

The remaining expected failure is the pre-existing `CorePushEngineTests.Payment_MissingRequiredCurrency_SkipsTheRow`.

Remediation added 13 tests. The filtered total increased from 413 to 426. Skipped tests remain the 7 SQL Server auth integration tests, 1 first-sync benchmark and 3 prepared P1-01 SQL Server migration tests.

Targeted Debug run of the remediation auth tests: 44 passed, 0 failed, 0 skipped, 44 total.

Not run without authorization: isolated SQL Server migration apply/rollback, development database migrate, Core SQL, unfiltered `PersonPhotoSqlServerWorkflowTests`, SQL Server auth integration tests, P1-03.

## Outstanding SQL Server verification

These items remain unverified and must not be marked complete from SQLite or in-memory evidence:

1. Isolated apply and rollback of `20261230093738_AddOperatorsRolesAndRolePermissions`, `20261230120158_AddOperatorAuthenticationState` and `20261231041717_AddAuthAuditOperatorId`.
2. SQL Server translation and atomicity of the combined failed-login `ExecuteUpdate`, including expired-lockout CASE expressions and concurrent success/failure.
3. SQL Server username equality plans against `IX_operators_customer_id_username`, and the actual database collation used for case-insensitive matching.
4. Concurrent login issuance versus lockout on SQL Server, including the conditional success update and session revocation path.

Do not apply these migrations to the development backend database or any Core database without maintainer authorization.

## Remaining dependencies

- Maintainer review of P1-02 and this remediation.
- Isolated SQL Server verification listed above.
- Maintainer decision whether to apply the unapplied P1-01, P1-02 and audit `operator_id` migrations to a development backend database.
- Core username collation and uniqueness remain unverified.
- P1-03 must retarget clinical authorization and remaining operator-session audits. P1-03 was not started.
