# P1-02 results

| Field | Value |
| --- | --- |
| Date | 2026-12-30 |
| Branch | `feature/core-business-rules-integration` |
| Base commit | `d025327368185c167b7f0ea0b17e6b42eadb6743` |
| Task | [P1-02](../phases/phase-01/P1-02.md) |
| Mapping | [CORE_TO_MOBILE_MAPPING.md](../CORE_TO_MOBILE_MAPPING.md) |
| Status | Implemented — Unverified |
| Remediation | [P1-02_REMEDIATION.md](P1-02_REMEDIATION.md) |
| Next task | P1-03 is not started |

## Scope

Operator authentication only. Core ingestion and permission evaluation were not implemented. The EF migration was generated and not applied. No Core SQL was executed. No database reset was performed. P1-03 was not started.

The maintainer authorized P1-02 in the current implementation request. P1-01 SQL Server migration verification remains pending and is not marked verified.

## Implementation decisions

### Operator login

`POST /api/auth/login` now resolves the operator by authenticated `customer_id` and username. Lookup is case-insensitive, matching the previous provider login convention. Core collation remains unverified.

- Zero matches fail closed with `INVALID_CREDENTIALS`.
- More than one match in the same customer fails closed with `INVALID_CREDENTIALS`. No row is chosen arbitrarily, and no failed-login counter is incremented.
- Provider username/password are never used as a fallback.

Eligibility gates, in order: Active and ActiveOperatore; linked eligible provider; Core `is_locked` or mobile `locked_until`; expiry when `has_expiry` is on. Missing specialty is not checked. Unlinked or ineligible linked providers return `PROVIDER_DEACTIVATED`. Disabled or expired operators return `INVALID_CREDENTIALS`. Either Core lock or mobile lockout returns `ACCOUNT_LOCKED`.

Password verification reuses `ProviderPasswordProtector` against `operators.password`. Hashes are not returned.

### Authentication state

| Column | Owner | Use |
| --- | --- | --- |
| `failed_login_attempts` | Mobile | Consecutive failures for that operator |
| `locked_until` | Mobile | Temporary lockout after 5 failures, 15 minutes |
| `last_successful_login_at` | Mobile | Latest successful operator login |
| `is_locked` | Core | Independent login gate; never written by login attempts or success |

Relational stores increment `failed_login_attempts` with `ExecuteUpdate`. In-memory test stores serialize the same update. Success resets the counter and `locked_until` and sets `last_successful_login_at`. Core fields `is_locked`, `is_active`, `is_account_enabled`, `has_expiry` and `expires_at` are left unchanged.

### Session identity and P1-03 dependency

Issuing a provider-only clinical session after operator login would lose operator identity when two operators share one provider. P1-02 therefore stamps `provider_sessions.operator_id` on every newly issued session and refuses sessions that lack that identity.

The session still stores `ProviderId` because current clinical endpoints authorize as the linked provider. Response `id` remains the provider id. Additive `operator_id` is returned on login and `/api/auth/me`.

P1-03 remains responsible for retargeting clinical authorization, logout and session identity to the authenticated operator. P1-02 does not activate a provider-only login path as a transition.

### Schema

Unapplied migration `20261230120158_AddOperatorAuthenticationState`:

- `operators.failed_login_attempts`, `locked_until`, `last_successful_login_at`
- `AK_operators_customer_id_id`
- nullable `provider_sessions.operator_id` with tenant FK `FK_provider_sessions_operator_tenant`

Username uniqueness remains unenforced.

## Security guarantees

- Dual-session transport, device pairing, refresh rotation, token isolation, rate limiting, audit logging and credential redaction are preserved.
- Customer isolation is preserved. The same username in another customer cannot authenticate the foreign operator.
- Two operators sharing one provider keep independent credentials and lockout state.
- Ambiguous usernames fail closed.
- Login responses do not include passwords or hashes.
- Existing device authentication and pairing tests remained green in the filtered Release suite.

## Changed files

Authentication:

- `backend-api/src/Clinic.Application/Security/Authentication/AuthOperatorRecord.cs`
- `backend-api/src/Clinic.Application/Security/Authentication/AuthOperatorLookupResult.cs`
- `backend-api/src/Clinic.Application/Security/Authentication/IAuthOperatorRepository.cs`
- `backend-api/src/Clinic.Application/Security/Authentication/OperatorAuthentication.cs`
- `backend-api/src/Clinic.Application/Security/Sessions/AuthService.cs`
- `backend-api/src/Clinic.Application/Security/Sessions/AuthUserMapper.cs`
- `backend-api/src/Clinic.Infrastructure/Repositories/Auth/AuthOperatorRepository.cs`
- `backend-api/src/Clinic.Infrastructure/DependencyInjection.cs`
- `backend-api/src/Clinic.Contracts/Auth/AuthUserResponse.cs`

Sessions:

- `backend-api/src/Clinic.Application/Security/Sessions/IProviderSessionService.cs`
- `backend-api/src/Clinic.Application/Security/Sessions/IProviderSessionRepository.cs`
- `backend-api/src/Clinic.Application/Security/Sessions/ProviderSessionService.cs`
- `backend-api/src/Clinic.Application/Security/Sessions/ProviderSessionRecord.cs`
- `backend-api/src/Clinic.Application/Security/Sessions/ProviderAuthContext.cs`
- `backend-api/src/Clinic.Infrastructure/Repositories/Auth/ProviderSessionRepository.cs`

Persistence:

- `backend-api/src/Clinic.Infrastructure/Persistence/Models/Operator.cs`
- `backend-api/src/Clinic.Infrastructure/Persistence/Models/ProviderSession.cs`
- `backend-api/src/Clinic.Infrastructure/Persistence/Configurations/OperatorTableConfiguration.cs`
- `backend-api/src/Clinic.Infrastructure/Persistence/Configurations/ProviderSessionTableConfiguration.cs`
- `backend-api/src/Clinic.Infrastructure/Persistence/Migrations/20261230120158_AddOperatorAuthenticationState.cs`
- matching Designer and `ClinicDbContextModelSnapshot.cs`

Tests:

- `backend-api/tests/Clinic.Tests/Infrastructure/AuthTestSeed.cs`
- `backend-api/tests/Clinic.Tests/Infrastructure/CorePushHttp.cs`
- `backend-api/tests/Clinic.Tests/Auth/AuthServiceTests.cs`
- `backend-api/tests/Clinic.Tests/Auth/AuthOperatorLockoutConcurrencyTests.cs`
- `backend-api/tests/Clinic.Tests/Contracts/AuthApiContractTests.cs`
- `backend-api/tests/Clinic.Tests/Contracts/AuthCredentialIntegrityContractTests.cs`
- `backend-api/tests/Clinic.Tests/Contracts/AuthOperatorLoginContractTests.cs`

Documentation:

- P1-02 specification, mapping, progress, traceability, test matrix, risk register, phase README, master plan, workspace README, P1-03 current-state note, security module note and this report

## Tests

P1-02 coverage executed:

| Scenario | Evidence |
| --- | --- |
| Valid operator authentication | `Login_ValidOperator_IssuesSessionBoundToOperatorAndLinkedProvider` |
| Invalid credentials and no provider fallback | `Login_InvalidCredentials_Returns401WithoutProviderFallback` |
| Disabled / account-disabled | `Login_DisabledOperator_IsRejected`, `Login_AccountDisabledOperator_IsRejected` |
| Core lock independent of mobile lockout | `Login_CoreLockedOperator_IsRejectedIndependentlyOfMobileLockout` |
| Expired | `Login_ExpiredOperator_IsRejected` |
| Unlinked | `Login_UnlinkedOperator_IsRejected` |
| Missing specialty | `Login_MissingSpecialty_DoesNotBlockValidOperator` |
| Duplicate usernames | `Login_DuplicateUsernamesInSameCustomer_FailClosed` |
| Cross-tenant username isolation | `Login_SameUsernameInAnotherCustomer_DoesNotAuthenticateForeignOperator` |
| Two operators sharing one provider; independent mobile lockout | `Login_TwoOperatorsSharingOneProvider_RemainIndependent` |
| Successful-login counter reset | `Login_Success_ResetsFailedLoginCounterWithoutChangingCoreLock` |
| Failed attempts do not overwrite Core fields | `Login_FailedAttempts_DoNotOverwriteCoreSecurityFields` |
| Concurrent failed-login attempts | `ConcurrentFailedLogins_IncrementTheOperatorCounterAtomically` |
| Existing device authentication and pairing | Existing `AuthApiContractTests`, `AuthPhase2LifecycleContractTests`, `Phase1RelationalAuthIntegrationTests` and pairing contract tests in the filtered suite |

## Verification vs baselines

| Command | Phase 0 | P1-01 remediation | P1-02 |
| --- | --- | --- | --- |
| `dotnet build Clinic.slnx -c Debug` | Failed; output locked by running `Clinic.Api` | Passed, 0 warnings, 0 errors | Passed, 0 warnings, 0 errors |
| `dotnet build Clinic.slnx -c Release` | Passed, 0 warnings, 0 errors | Passed, 0 warnings, 0 errors | Passed, 0 warnings, 0 errors |
| `dotnet test tests/Clinic.Tests/Clinic.Tests.csproj -c Release` | 375 passed, 1 failed, 8 skipped, 384 total | 387 passed, 2 failed, 11 skipped, 400 total | not run unfiltered; photo workflow remains unauthorized |
| Same suite excluding `PersonPhotoSqlServerWorkflowTests` | not recorded | 387 passed, 1 failed, 11 skipped, 399 total | 401 passed, 1 failed, 11 skipped, 413 total |

The remaining expected failure is the pre-existing `CorePushEngineTests.Payment_MissingRequiredCurrency_SkipsTheRow`.

P1-02 added 14 tests. The filtered total increased from 399 to 413. Skipped tests remain the 7 SQL Server auth integration tests, 1 first-sync benchmark and 3 prepared P1-01 SQL Server migration tests.

Not run without authorization: isolated P1-01 SQL Server migration tests, development database migrate, Core SQL, unfiltered photo workflow, P1-03.

## Remaining dependencies

- Maintainer review of P1-02.
- P1-01 SQL Server migration verification remains pending.
- Maintainer decision whether to apply `20261230093738_AddOperatorsRolesAndRolePermissions` and `20261230120158_AddOperatorAuthenticationState` to a development backend database.
- P1-03 must retarget clinical authorization to the authenticated operator. Until then, clinical APIs still use the linked provider id while the session stores `operator_id`.
- Phase 2 must ingest real operator rows. Tests currently use synthetic operators.
- Unverified Core mappings remain: credential column, username uniqueness/collation, expiry comparison.
- Do not start P1-03 until P1-02 review is accepted.
