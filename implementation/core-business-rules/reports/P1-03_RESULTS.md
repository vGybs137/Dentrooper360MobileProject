# P1-03 operator session architecture

| Field | Value |
| --- | --- |
| Date | 2026-12-31 |
| Branch | `feature/core-business-rules-integration` |
| Starting commit | `9b423575` |
| Task | [P1-03](../phases/phase-01/P1-03.md) |
| Mapping | [CORE_TO_MOBILE_MAPPING.md](../CORE_TO_MOBILE_MAPPING.md) |
| Status | Implemented — Unverified |
| Next task | P1-04 is not started |
| Remediation | [P1-03_REMEDIATION.md](P1-03_REMEDIATION.md) |

## Scope

Operator session architecture only. P1-04 trusted outbox attribution, local database isolation, encryption, Core operator ingestion, role-permission evaluation and P3-07 branch switching were not started. The EF migration was generated and not applied by this task. No Core SQL was executed. No development or Core database was migrated or reset by this task.

Existing session lifetimes remain 7 days inactivity and 30 days absolute. Dual-session transport, device pairing, refresh rotation, reuse detection and logout that keeps pairing were preserved.

## Implementation decisions

The operator is the authenticated clinical principal. The linked provider remains a separate clinical relationship used for clinical ownership and the existing mobile profile `id`.

Customer, device and operator identity are resolved from the validated session context. Client-supplied operator, customer or provider identifiers are not authentication authority. Every usable clinical session requires a non-empty `operator_id`. Legacy sessions without that identity fail closed and are revoked with `operator_identity_missing`.

Selecting or listing another clinic does not change the authenticated operator. Clinical endpoints continue to require both the device JWT and `X-Provider-Session`. No third authentication credential was added.

Internal names now use `OperatorSession`, `OperatorSessionService`, `OperatorSessionRepository`, `OperatorAuthContext`, `OperatorSessionRecord`, `AuthPolicies.OperatorSession` and table `operator_sessions`. Compatibility aliases remain:

- `AuthPolicies.ProviderSession` aliases `OperatorSession`
- `AuthHeaders.ProviderSession` remains `X-Provider-Session`
- public JSON fields `provider_session_*`, error codes `PROVIDER_SESSION_*` and Jwt option names `ProviderSession*` are unchanged
- login/`me` field `id` remains the linked provider; additive `operator_id` is returned

## Session lifecycle and transaction boundaries

Issuance, validation, expiration, activity updates, operator-specific logout, device refresh, pairing removal and clinic switching keep the existing dual-session architecture.

Operator-specific revocation uses `(customer_id, operator_id)`. Provider-wide revocation still exists for provider deactivation. Registration-wide revocation still runs with device logout, unpair, reuse detection and re-pair. Two operators sharing a provider keep independently identifiable sessions. Operator logout revokes only that clinical session and leaves pairing in place.

Login issuance and successful-login recording share one database transaction:

1. Lock `device_pairings` first, matching the established registration lock order.
2. Recheck the authenticating device session, operator eligibility, stored password hash, linked provider, person and membership eligibility.
3. Insert the operator session.
4. Record login success only if the operator is still eligible and the password hash is unchanged.
5. Commit. Any failed check, cancellation or persistence failure rolls the transaction back so a failed login does not leave a usable session or record success.

Session validation requires operator identity, rechecks eligibility, lockout, expiry, device/customer binding and provider reassignment, then touches activity only on a non-revoked session with a required operator id. After the activity update it rechecks eligibility and re-reads the session so a concurrent revoke cannot authorize the request.

Request authorization uses that validated operator session. That check is not the clinical write commit. Mandatory live Core authorization before clinical writes are committed remains a later Core-apply concern. P1-03 does not treat a previously validated session as authority to persist clinical changes after Core eligibility has changed.

## Naming and compatibility

The unapplied migration `20261231045321_RenameProviderSessionsToOperatorSessions` preserves rows that already have operator identity, deletes clinical sessions with null or empty `operator_id`, makes `operator_id` required, and renames `provider_sessions` to `operator_sessions`. Applying it invalidates legacy clinical sessions that lack operator identity. Those operators must log in again. Do not apply the migration without maintainer authorization.

## REV-206 through REV-210

### REV-206

A failed-login write no longer shortens an active `locked_until`. If the operator is still locked, the existing expiration is kept. The 5-attempt / 15-minute policy is unchanged. Core fields `is_locked`, `is_active`, `is_account_enabled`, `has_expiry` and `expires_at` remain untouched.

### REV-207

Deterministic ordered tests now establish success-then-failure and lockout-then-success ordering, plus issuance after lockout and validation after a successful login followed by lockout. Concurrent lockout preservation is still covered, but it is no longer the only evidence.

### REV-208

Login success is recorded in the same transaction as session insert. Failed issuance, a wrong or changed password hash, cancellation and persistence failure leave no usable session and do not record success. Concurrent eligibility, lockout and credential changes fail the in-transaction success update and roll the insert back.

### REV-209

Validation fails closed for disabled, expired, locked and reassigned operators, missing operator identity, and concurrent revocation. Activity updates refuse revoked sessions and sessions without operator identity. After a completed validation, a later request sees the revoke. Request authorization remains distinct from later live Core authorization before clinical writes.

### REV-210

Login no longer records success after a separate issuance step, which removed the post-issue success/revoke window. Session validation no longer performs a separate provider lookup in the session service. Operator eligibility still loads the linked provider and memberships because those checks remain required. `ValidateAndTouchAsync` measured 10 SQLite commands. No cache or new technology was added. REV-209 rechecks add queries in exchange for not authorizing a stale or revoked session.

## Audit attribution

Logout, current-user success and failure, session-validation failure, clinical authorization failure, clinic switch and unpair now store `operator_id` separately from `provider_id` when operator identity is available. Device-only refresh and pairing events leave `operator_id` null unless an operator context is already present. Audit logs still omit credentials and clinical payloads.

Clinical write stamps remain on the linked provider until P1-04.

## Changed files

Application and API:

- operator session models, service, repository and auth context
- `AuthService`, `IAuthContextAccessor`, authentication middleware, `AuthPolicies`, `MobileSyncAuthorizeAttribute`
- `AuthOperatorRepository` lockout expiration preservation
- audit event types for current-user and session-validation failure

Persistence:

- `OperatorSession` model and `operator_sessions` configuration
- unapplied migration `20261231045321_RenameProviderSessionsToOperatorSessions`, Designer and snapshot

Removed provider-session types were replaced by the operator-session types listed above.

Tests:

- `OperatorSessionArchitectureContractTests`
- `OperatorSessionRelationalTests`
- lockout concurrency tests
- P1-03 migration source review
- skipped SQL Server auth and migration tests

Documentation:

- P1-03 specification, mapping, progress, traceability, test matrix, risk register, master plan, workspace README, phase README, security module notes and this report

## Verification

| Command | P1-02 remediation | P1-03 |
| --- | --- | --- |
| `dotnet build Clinic.slnx -c Debug` | Passed, 0 warnings, 0 errors | Passed, 0 warnings, 0 errors |
| `dotnet build Clinic.slnx -c Release` | Passed, 0 warnings, 0 errors | Passed, 0 warnings, 0 errors |
| `dotnet test tests/Clinic.Tests/Clinic.Tests.csproj -c Release --filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"` | 414 passed, 1 failed, 11 skipped, 426 total | 440 passed, 1 failed, 16 skipped, 457 total |

The remaining expected failure is the pre-existing `CorePushEngineTests.Payment_MissingRequiredCurrency_SkipsTheRow`.

P1-03 added 31 tests. The filtered total increased from 426 to 457. Skipped tests are the previous 11 plus 2 P1-03 SQL Server auth tests and 3 P1-03 SQL Server migration tests.

Targeted Release run of the P1-03 architecture, relational, lockout and migration-source tests: 32 passed, 0 failed, 5 skipped, 37 total.

The first Debug build attempt failed because Debug API binaries were locked by another process. A later Debug rebuild passed with 0 warnings and 0 errors.

Not run without authorization: isolated SQL Server migration apply/rollback, development database migrate, Core SQL, unfiltered `PersonPhotoSqlServerWorkflowTests`, and SQL Server auth integration tests.

## Outstanding SQL Server verification

These items remain unverified and must not be marked complete from SQLite or in-memory evidence:

1. Isolated apply and rollback of `20261230093738_AddOperatorsRolesAndRolePermissions`, `20261230120158_AddOperatorAuthenticationState`, `20261231041717_AddAuthAuditOperatorId` and `20261231045321_RenameProviderSessionsToOperatorSessions`.
2. SQL Server confirmation that applying the P1-03 migration deletes clinical sessions without operator identity, requires `operator_id`, and preserves sessions that already have operator identity.
3. SQL Server translation of operator-session issuance, login-success recording, activity updates, operator-specific revocation and the lockout `locked_until` preservation CASE.
4. Concurrent login issuance versus lockout, credential change and session revocation on SQL Server.

Do not apply these migrations to the development backend database or any Core database without maintainer authorization.

## Known limitations and dependencies

- P1-01 and P1-02 SQL Server verification remains pending.
- P1-04 still owns trusted outbox operator attribution. Mobile push still stamps the linked provider.
- Public mobile contract names remain provider-oriented until the corresponding mobile tasks.
- Role-permission evaluation is not implemented.
- Branch switching remains P3-07.
- Request authorization is not a substitute for later live Core authorization before clinical writes.
- Maintainer review of P1-03 is required before P1-04 starts.
