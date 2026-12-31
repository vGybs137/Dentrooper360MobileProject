# Phase 1 completion and security audit

| Field | Value |
| --- | --- |
| Date | 2026-12-31 |
| Branch | `feature/core-business-rules-integration` |
| Commit at audit start | `77122df4e13f4662dbc294b466760627119c1237` |
| Working tree | Uncommitted REV-610, REV-611 and REV-612 source corrections |
| Status | Phase 1 remains **Implemented — Unverified** |
| Next action | Maintainer review of this audit. Do not start Phase 2. |

## Executive summary

P1-01 through P1-06 form one operator-identity architecture: tenant-scoped operator persistence, operator login, required clinical sessions, trusted outbox attribution, per-operator physical databases, and independent SQLCipher keys. Dual-session transport is preserved. Clinical Core apply remains disabled (`CoreSync:ClinicalApplyEnabled` is `false` in `appsettings.json`, `appsettings.Development.json` and `appsettings.Production.json`).

This audit resolved three remaining mobile findings in source:

- **REV-610**: definitive encryption provenance is persisted only after a successful open.
- **REV-611**: shared pending file-deletion and key-deletion queues serialize on `withPendingClinicSqliteDeletionLock`.
- **REV-612**: clinical writes through previously obtained WatermelonDB handles are sealed while a store is inspected or removed.

No Phase 1 task is marked fully verified. Isolated SQL Server migration apply, native Android and iOS SQLCipher journeys, and maintainer approval of the `ClinicDatabaseManager.ts` content-hash lock remain outstanding. `architecture-policy.json` was not changed. No Core SQL was executed. No database was created, migrated, reset or deleted. The attached Android device was inspected and left intact.

`npm run check` still exits 1 because architecture, naming and responsibility validators fail at policy load on the `ClinicDatabaseManager.ts` hash lock. Hash approval alone will not make that gate green.

## Integrated architecture assessment

### Identity

| Concern | Integrated behavior |
| --- | --- |
| Operator | Internal UUID used for login, clinical session, outbox author and local store identity |
| Provider | Linked clinical provider. Two operators may share one provider and keep independent credentials, sessions, stores and keys |
| Customer | Tenant boundary on operators, roles, sessions, pairings and outbox rows |
| Device session | Device JWT plus pairing. Pairing alone cannot pull or push clinical data |
| Clinical session | Opaque `X-Provider-Session` bound to required `operator_id` |

Login authenticates the operator. Clinical authorization uses `operator_sessions.operator_id`. Mobile `AuthUser.id` remains the linked provider; `AuthUser.operatorId` is the local-storage identity. Missing or mismatched operator identity fails closed.

### Persistence and tenancy

P1-01 added tenant-scoped `operators`, `roles` and permission rows, renamed generic roles to `legacy_roles`, and kept provider login fields. P1-02 stored operator lockout separately from Core `is_locked`. P1-03 retargeted clinical sessions to `operator_sessions` with tenant-aware provider and pairing foreign keys. P1-04 stamped trusted operator attribution on `mobile_sync_outbox` and froze claimed payloads.

SQLite tests prove the composite constraints. SQL Server enforcement remains unverified.

### Authentication and session lifecycle

Dual-session transport, refresh rotation, reuse detection, pairing and recovery are unchanged. Operator logout revokes only that clinical session and keeps pairing. Offline logout seals local clinical access and records a revocation-only obligation. Same-operator re-login cannot revive a pre-logout database generation.

### Trusted outbox and claimed payloads

Accepted mobile mutations record `operator_id`, `operator_core_id` and `operator_session_id` from the authenticated session. Forged body identifiers do not change attribution. Claim freezes `claimed_payload`. Concurrent open ownership is enforced by filtered unique indexes on SQLite. The backend dispatch gate refuses clinical Core pull while `ClinicalApplyEnabled` is false. Worker apply remains fail-closed pending P4/P5 `CodeOperateur` stamping.

### Local isolation and encryption

Each `(customer_id, operator_id)` has one physical file `clinic_<customer>_<operator>` and registry key `customerId::operatorId`. New stores receive an independent v2 key `clinic.sqliteKey.v2.<customer>.<operator>`. Known legacy v1 operator files may open with retained `clinic.sqliteKey.v1`. A v2 store never falls back to v1. Legacy `watermelon` and `clinic_<customer>` files stay inaccessible.

### Logout, switching and deferred revocation

Logout and operator switch retain keys and pending work. Clean clinic removal destroys the operator v2 key only after files and sidecars are confirmed gone. Interrupted deletion is bound to incarnation. This audit added a write gate and a pending-deletion lock so inspection, deletion and queue recovery cannot race.

### Cross-task consistency

The six tasks agree on operator identity, tenant isolation, dual-session transport and fail-closed missing-key behavior. Conflicting assumptions found at task boundaries:

1. REV-306 through REV-309 were reused with different meanings across P1-03, P1-04 and P1-05 records. Both records are preserved below. No original P1-03 review text was found.
2. P1-04 remediation treated leftover mobile queues as P1-05 work. P1-05 isolated those queues. Native leftover-queue evidence is still missing.
3. P1-06 initially persisted encryption provenance before successful decryption. REV-610 corrects that order without changing key names or fail-closed rules.
4. Pending deletion queues were incarnation-bound in P1-06 remediation and were not serialized across operators. REV-611 adds that serialization.
5. REV-510 treated a missing handle as not clean, but previously obtained handles could still write during inspection. REV-612 seals those writes.

No speculative refactoring was performed. `ClinicDatabaseManager.ts` was not edited in this audit. Its hash remains `2b9e551f364aebdd9942f170b769554f845762cdd1761063cf917b951f7042ad`.

## Task-by-task acceptance status

| Task | Source status | Acceptance |
| --- | --- | --- |
| P1-01 | Conditional source-code approval | Implemented — Unverified. SQL Server apply/rollback outstanding. Core column types remain unverified. |
| P1-02 | Conditional source-code approval | Implemented — Unverified. SQL Server lockout, collation and concurrency outstanding. |
| P1-03 | Conditional source-code approval | Implemented — Unverified. SQL Server session, tenant FK and query-plan evidence outstanding. |
| P1-04 | Conditional source-code approval | Implemented — Unverified. SQL Server attribution, claimed-payload and uniqueness evidence outstanding. REV-408–REV-411 remain dispatch blockers. |
| P1-05 | Conditional source-code approval | Implemented — Unverified. Native operator-database isolation outstanding. |
| P1-06 | Conditional source-code approval | Implemented — Unverified. Native SQLCipher, REV-610–REV-612 native confirmation, hash-lock approval and key-rotation design outstanding. |

Phase 1 completion gate from [MASTER_PLAN.md](../MASTER_PLAN.md) is not met as verified. Source exists for operator schema, operator login, operator clinical session, outbox attribution, per-operator stores and encryption-key lifecycle. Dual-session tests still pass in the filtered backend and mobile hardening suites. Clinical sync remains development-only because Core apply is disabled.

## REV-610 — Legacy provenance after decryption

**Finding:** Do not persist definitive legacy encryption provenance before successful decryption verification. Document a controlled legacy compatibility strategy.

**Source correction:** `resolveExistingV1Key` and `resolveExistingV2Key` no longer persist encryption bindings. Existing unbound files are classified, opened, and only then bound by `confirmClinicSqliteEncryptionBindingAfterOpen`. New databases still persist a v2 binding in `resolveNewDatabaseKey` because artifacts were confirmed absent. A failed open leaves the binding absent. Missing v2 material throws and leaves the file in place. Unknown provenance after a fake test open is left unclassified because production prepare already fails closed on unknown provenance.

**Controlled legacy compatibility strategy:**

1. Leave original v1 files and `clinic.sqliteKey.v1` in place.
2. Open an unbound existing file with v1 only when no v2 key and no v2 index membership exist and a valid v1 key remains.
3. Persist the v1 binding only after SQLCipher open succeeds.
4. Do not create a replacement v2 key, rekey, delete or recreate those files.
5. Authorize a later migration only after native verification and an explicit maintainer decision, using the recoverable rekey procedure in REV-605.

**Evidence:** `operatorSqlitePhase1Audit.test.ts` asserts that prepare of a known legacy v1 file leaves the binding absent, a successful open persists `v1`, and a failed open leaves the binding absent. JavaScript tests are not native decryption evidence.

**Classification:** Resolved in source, runtime verification pending.

## REV-611 — Serialized pending-deletion queues

**Finding:** Serialize mutations of shared pending file-deletion and key-deletion queues. Prevent lost obligations, restored cancelled obligations and concurrent reconciliation corruption.

**Source correction:** Queue, cancel, snapshot and reconcile of both shared queues run under `withPendingClinicSqliteDeletionLock`. Flush re-reads each obligation under that lock inside the per-store lifecycle lock. Lock order is lifecycle first, then the key lock if needed, then the pending-deletion lock. The lifecycle lock is never acquired while the pending-deletion lock is held.

**Evidence:** Concurrent queue of two operators retains both file-deletion and key-deletion obligations. Cancelling operator A leaves operator B queued. JavaScript tests do not prove native process-restart recovery.

**Classification:** Resolved in source, runtime verification pending.

## REV-612 — Write boundary during inspection and removal

**Finding:** Verify that clinical writes using previously obtained WatermelonDB handles cannot race with clean-state inspection and destructive database removal. Establish an enforceable lifecycle boundary and deterministic regression tests.

**Source correction:** `bindClinicDatabaseWriteBoundary` wraps `database.write` and `database.batch` at open. `deleteOneOperatorClinicStore` calls `beginClinicDatabaseRemoval`, waits for in-flight writes, then inspects. Inspect-open cannot unblock writes while the removal seal is held. Failed inspection or unsynced work unblocks. Successful or failed unlink ends the seal without unblocking until the next live open. Close blocks new writes and waits for in-flight work. Writes do not take the lifecycle lock, which avoids deadlock with open and delete.

**Evidence:** `operatorSqlitePhase1Audit.test.ts` covers an in-flight write versus delete with unsynced rows, a stale handle refused during deletion, and an inspect-open handle refused while removal is sealed.

**Residual boundary:** The gate covers Watermelon `write` and `batch`. Native confirmation that no clinical path writes through the dispatcher while a store is sealed remains outstanding.

**Classification:** Resolved in source, runtime verification pending.

## Consolidated unresolved findings

No Phase 1 finding is classified as resolved and verified. SQLite and JavaScript evidence is source evidence, not SQL Server or native verification.

### P1-01

| ID | Meaning | Classification |
| --- | --- | --- |
| REV-101 | Store `roles.name` and `roles.description` from `ROL_NAME` and `ROL_DESCRIPTION` | Resolved in source, runtime verification pending. Core types remain unverified. |
| REV-102 | Non-unique index on `operators (customer_id, username)` | Resolved in source, runtime verification pending. SQL Server collation outstanding. |
| REV-103 | P1-02 must add operator lockout fields separate from Core `is_locked` | Resolved in source by P1-02. SQL Server outstanding. |
| REV-105 | Review the SQL Server migration and prepare isolated verification tests | Outstanding Phase 1 verification. Tests prepared and skipped. |

### P1-02

| ID | Meaning | Classification |
| --- | --- | --- |
| REV-201 | Atomic operator lockout updates | Resolved in source, runtime verification pending |
| REV-202 | Bounded tenant-scoped username lookup | Resolved in source, runtime verification pending |
| REV-203 | Operator audit attribution | Resolved in source, runtime verification pending |
| REV-204 | Login success only after session issuance | Resolved in source, runtime verification pending |
| P1-02 SQL | Apply/rollback of `20261230120158_AddOperatorAuthenticationState` and `20261231041717_AddAuthAuditOperatorId`; SQL Server lockout CASE; username plans; concurrent issuance versus lockout | Outstanding Phase 1 verification. Dedicated P1-02 SQL Server apply tests were not prepared. |

### P1-03

| ID | Meaning | Classification |
| --- | --- | --- |
| REV-206 | Concurrent and ordered failures cannot shorten an active lockout | Resolved in source, runtime verification pending |
| REV-207 | Deterministic success/lockout ordering | Resolved in source, runtime verification pending |
| REV-208 | Failed login does not leave a usable session | Resolved in source, runtime verification pending |
| REV-209 | Validation cannot authorize a revoked session | Resolved in source, runtime verification pending |
| REV-210 | Bounded session-validation query count | Resolved in source, runtime verification pending |
| REV-301 | Database-level tenant isolation | Resolved in source, runtime verification pending |
| REV-302 | Monotonic session activity | Resolved in source, runtime verification pending |
| REV-303 | Session validation performance | Resolved in source, runtime verification pending |
| REV-304 | Issuance and revocation concurrency | Resolved in source, runtime verification pending |
| REV-305 | Final session validation | Resolved in source, runtime verification pending |
| P1-03 SQL | Apply/rollback, required operator identity, tenant FKs, query plans | Outstanding Phase 1 verification |

### REV-306 through REV-309 — preserved conflicting records

P1-04 remediation restored these identifiers as outstanding P1-03 SQL Server items because the original review text was not found. P1-05 later recorded a different instruction set. Both records remain. Neither is closed.

| ID | P1-04 remediation meaning | P1-05 instruction meaning | Classification |
| --- | --- | --- | --- |
| REV-306 | Isolated apply and rollback of the P1-03 operator-session migrations | Unpaired registration claim concurrency | Outstanding Phase 1 verification |
| REV-307 | SQL Server confirmation that P1-03 requires `operator_id` and preserves sessions that already have operator identity | `principal_customer_id` consistency invariant | Outstanding Phase 1 verification |
| REV-308 | SQL Server translation of operator-session issuance, login-success recording, activity updates, revocation and lockout preservation | Device-session-to-pairing database isolation | Outstanding Phase 1 verification |
| REV-309 | Concurrent login issuance versus lockout, credential change and session revocation on SQL Server | Outstanding SQL Server verification | Outstanding Phase 1 verification |

`P1-04_RESULTS.md` had also assigned REV-306 through REV-309 to outbox concerns. Those outbox meanings were reassigned to REV-401 through REV-407 and remain recorded there.

### P1-04

| ID | Meaning | Classification |
| --- | --- | --- |
| REV-401 | Immutable claimed payloads | Resolved in source, runtime verification pending |
| REV-402 | Complete merge context | Resolved in source. Original branch remains null until P3-02/P3-07. Deferred |
| REV-403 | Backend-enforced apply compatibility | Gate closed by default. Clinical dispatch activation blocker until P4/P5 |
| REV-404 | Stable operation identity | Resolved in source. Full P7-04 reconciliation deferred |
| REV-405 | Review traceability | Restored with missing-review uncertainty recorded |
| REV-406 | Concurrent operation ownership | SQLite unique indexes in source. SQL Server unverified |
| REV-407 | Temporary unavailability | Resolved in source. Authoritative Core apply outstanding |
| P1-04-D1 | Mobile leftover local queue isolation | Implemented in P1-05 source. Native outstanding |
| P1-04-D2 | Original branch capture and revalidation | Deferred to P3-02 and P3-07 |
| P1-04-D3 | Live Core eligibility and `CodeOperateur` stamping | Deferred to P4 and P5 |
| P1-04 SQL | Apply/rollback of attribution and claimed-payload migrations | Outstanding Phase 1 verification |

### Clinical dispatch activation blockers

These remain mandatory. Clinical Core apply stays disabled.

| ID | Meaning | Classification |
| --- | --- | --- |
| REV-408 | Implicit completion of unmentioned acknowledged operations | Clinical dispatch activation blocker |
| REV-409 | Reconstruction of missing frozen Processing payloads | Clinical dispatch activation blocker |
| REV-410 | Pending/Processing ordering and SQL Server claim concurrency | Clinical dispatch activation blocker |
| REV-411 | Worker compatibility enforcement before enabling clinical dispatch | Clinical dispatch activation blocker |

### P1-05

| ID | Meaning | Classification |
| --- | --- | --- |
| REV-501 | Active database access must validate live customer/operator scope | Resolved in source, runtime verification pending |
| REV-502 | Database lifecycle concurrency bound to captured session generation | Resolved in source, runtime verification pending |
| REV-503 | Logout immediately seals clinical access and preserves pending work | Resolved in source, runtime verification pending |
| REV-504 | Synchronization bound to originating session generation | Resolved in source, runtime verification pending |
| REV-505 | Mandatory matching operator identity for clinical authorization | Resolved in source, runtime verification pending |
| REV-506 | Explicit registry identity for pairing versus operator stores | Resolved in source, runtime verification pending |
| REV-507 | Safe demotion, deletion and pending file cleanup | Resolved in source, runtime verification pending |
| REV-508 | `ClinicDatabaseManager.ts` architecture-policy reassessment | Outstanding. Hash approval required from the maintainer |

### P1-06

| ID | Meaning | Classification |
| --- | --- | --- |
| REV-509 | Stale activation cannot seal a newer session's database | Resolved in source, runtime verification pending |
| REV-510 | A missing database handle is not treated as a clean store | Resolved in source, runtime verification pending |
| REV-511 | Demotion after a session change does not close or delete the store | Resolved in source, runtime verification pending |
| REV-512 | Logout seals clinical access before storage or network waits | Resolved in source, runtime verification pending |
| REV-513 | A mismatched registry filename is refused | Resolved in source, runtime verification pending |
| REV-601 | Encryption version binding | Resolved in source. REV-610 corrected persist-before-open. Native outstanding |
| REV-602 | Exclusive database lifecycle | Resolved in source, runtime verification pending |
| REV-603 | Confirmed file absence | Resolved in source, runtime verification pending |
| REV-604 | Deferred deletion safety | Resolved in source. REV-611 serialized queue mutations. Native outstanding |
| REV-605 | Key rotation | Deferred. Native dispatcher has no safe rekey path |
| REV-606 | Architecture validation | Outstanding. Hash lock still fails `npm run check` |
| REV-607 | Native verification | Outstanding Phase 1 verification and production release blocker |
| REV-608 | Key-index crash consistency | Resolved in source, runtime verification pending |
| REV-609 | Invalid key handling | Resolved in source, runtime verification pending |
| REV-610 | Do not persist definitive legacy provenance before decryption verification | Resolved in source, runtime verification pending |
| REV-611 | Serialize shared pending deletion queues | Resolved in source, runtime verification pending |
| REV-612 | Clinical writes versus inspection and removal | Resolved in source, runtime verification pending |

### Production release blockers recorded by this audit

- Isolated SQL Server verification of all Phase 1 migrations
- Native Android and iOS operator-isolation and SQLCipher matrix
- Maintainer approval or rejection of the proposed architecture-policy hash update, plus the additional validator failures that appear after that approval
- `npm run audit:ci` failure (ISSUE-032 family)
- NuGet High advisories (ISSUE-004, ISSUE-019)
- ISSUE-001 payment test failure remains a red CI baseline
- Clinical Core apply must remain disabled until REV-408–REV-411 and P4/P5 apply attribution are implemented and verified

Deferred requirements were not marked complete.

## Proposed architecture-policy updates

`architecture-policy.json` was not edited. A normalized SHA-256 comparison of all 42 locked records found one mismatch:

| Field | Value |
| --- | --- |
| Path | `src/core/database/ClinicDatabaseManager.ts` |
| Locked rules | `RESP-SEMANTIC-REVIEW`, `NAME-GENERIC-TOKEN`, `NAME-EXPORT-AGREEMENT` |
| Expected hash | `dee869430eb59d66b2cc4591869a32126a0adda82122a7ca46fde9bfcf3bb14e` |
| Actual hash | `2b9e551f364aebdd9942f170b769554f845762cdd1761063cf917b951f7042ad` |
| NCLOC | 355, below the recorded ceiling of 392 and the hard ceiling of 400 |
| Class export | Still unexported; callers use `clinicDatabaseManager` |

The manager remains the process-wide database-connection lifecycle coordinator. Key, filename, inspection, lock, demotion, deletion, write-gate and pending-deletion helpers stay extracted. The three naming and responsibility exceptions remain justified if the maintainer accepts that responsibility.

**Proposed change, only if the maintainer approves:** replace the three `ClinicDatabaseManager.ts` `contentSha256` values with `2b9e551f364aebdd9942f170b769554f845762cdd1761063cf917b951f7042ad`. Do not raise metric ceilings, add active violations, or approve new exceptions in that same change unless a later authorized review decides otherwise.

`SqlcipherAdapter.ts` and `SqliteCipherDispatcher.ts` were not edited.

### Failures expected after hash approval

This audit did not rewrite `architecture-policy.json` to re-run the validators. Policy load currently stops before those checks. After a hash-only approval, the following source conditions can fail `check:architecture` and `check:responsibilities`:

Architecture:

- Hardening tests dynamically import implementation files and relative paths into other core modules, including `../security/vault/persistProviderSession`, `./ClinicDatabaseManager`, `./clinicDatabaseOpener`, `./sqlcipher/clinicSqliteFileProbe` and, in `operatorDatabaseLifecycle.test.ts`, `../sync/assertCapturedOperatorScope`. Architecture analysis includes test files.
- `core/session` already imports `@/core/database`. Database tests that import session or sync internals can create or extend a module cycle.

Responsibilities:

- `clinicDatabaseWriteGate.ts` exports nine runtime functions. That is a new `RESP-MULTI-EXPORT` candidate. File NCLOC is 81.
- `deleteOneOperatorClinicStore` measures 68 NCLOC, above the 60-line review threshold.
- `ClinicSessionProvider` measures complexity 32 against baseline ceiling 29, and length 162 against ceiling 143.
- `mergeClinicRegistryEntry` measures complexity 18 against ceiling 16.
- `completeProviderLogout` measures length 64 and complexity 16 and has no current baseline metric.
- `runSynchronizeOnce` in `synchronize.ts` measures length 76 and has no current baseline metric.
- `selectClinicSessionDatabase` measures complexity 16 and has no current baseline metric.
- The `ClinicSessionProvider.tsx` anonymous function moved from line 130 to line 150. The baseline fingerprint is line-based, so a new finding and a stale baseline entry can both appear.

Naming is expected to pass after the hash lock if the existing `ClinicDatabaseManager` exceptions remain approved.

Do not treat hash approval as sufficient for a green `npm run check`. Do not raise ceilings or add exceptions without a separate maintainer decision.

## SQL Server verification plan

This plan is executable by the maintainer. This audit did not create, migrate, reset or delete any database.

### Authorization and environment

Required before any step:

1. Explicit maintainer authorization to create and drop isolated SQL Server catalogs.
2. A non-Core SQL Server instance. Default host used by the prepared tests is `localhost`, overridable with `CLINIC_AUTH_TEST_SQL_SERVER`.
3. Windows integrated security as used by `SqlServerAuthWebApplicationFactory`.
4. `CLINIC_SYNC_SQL_INTEGRATION=1` only after that authorization.
5. Confirmation that `DefaultConnection` and every Core catalog are unused.

Prepared tests create and drop only:

- `Dentrooper360_P101MigrationTest_<32hex>`
- `Dentrooper360_P103MigrationTest_<32hex>`
- `Dentrooper360_AuthPhase2Test_<32hex>`

P1-02 and P1-04 currently have source-review tests, not isolated apply catalogs. Those migrations still require a maintainer-run isolated catalog with the same prefix discipline, for example `Dentrooper360_P102MigrationTest_<32hex>` and `Dentrooper360_P104MigrationTest_<32hex>`. Drop only catalogs whose names match the authorized prefix and 32 hex characters.

Guarded cleanup: drop only the ephemeral catalog created by that run. Never drop the development backend database or any Core catalog.

Use synthetic customers, operators, roles, pairings, sessions and outbox rows only.

### Phase 1 migrations, in order

| Order | Migration | Previous baseline |
| --- | --- | --- |
| 1 | `20261230093738_AddOperatorsRolesAndRolePermissions` | `20261223202456_RefactorAuthenticationPhase1Sessions` |
| 2 | `20261230120158_AddOperatorAuthenticationState` | after migration 1 |
| 3 | `20261231041717_AddAuthAuditOperatorId` | after migration 2 |
| 4 | `20261231045321_RenameProviderSessionsToOperatorSessions` | after migration 3 |
| 5 | `20261231054500_HardenOperatorSessionTenantRelationships` | after migration 4 |
| 6 | `20261231061342_AttributeMobileSyncOutboxOperators` | after migration 5 |
| 7 | `20261231065116_FreezeClaimedOutboxPayloads` | after migration 6 |

Each migration has a `Down` method.

### Prepared automated tests, currently skipped

```text
dotnet test tests/Clinic.Tests/Clinic.Tests.csproj -c Release --filter "FullyQualifiedName~P101SqlServerMigrationTests|FullyQualifiedName~P103SqlServerMigrationTests|FullyQualifiedName~P103SqlServerAuthIntegrationTests|FullyQualifiedName~P103RemediationSqlServerTests|FullyQualifiedName~Phase2SqlServerAuthIntegrationTests|FullyQualifiedName~P104SqlServerMigrationTests|FullyQualifiedName~P104RemediationSqlServerMigrationTests"
```

Run that command only after authorization and with `CLINIC_SYNC_SQL_INTEGRATION=1`. The two P1-04 tests currently inspect migration source and still skip without the opt-in flag.

### Manual isolated-catalog procedure

On one authorized ephemeral catalog:

1. **Fresh creation.** `dotnet ef database update` through `20261231065116_FreezeClaimedOutboxPayloads`. Confirm operators, roles, permissions, lockout columns, `auth_audit_logs.operator_id`, `operator_sessions`, tenant FKs, outbox attribution columns, `claimed_payload`, and both filtered unique indexes.
2. **Upgrade from previous baseline.** Create a second catalog, migrate to `20261223202456_RefactorAuthenticationPhase1Sessions`, insert synthetic legacy roles, providers, pairings, provider sessions and unattributed outbox rows, then apply the seven Phase 1 migrations in order.
3. **Sequential application.** After each migration, record `__EFMigrationsHistory` and the objects added by that step.
4. **Rollback.** Roll back one migration at a time to the previous baseline. Confirm `legacy_roles` returns to `roles` after P1-01 `Down`, and `operator_sessions` returns to `provider_sessions` after the P1-03 `Down`.
5. **Existing data preservation.** Legacy role ids, provider FKs, existing outbox rows and already-attributed sessions remain. Applying `20261231045321_RenameProviderSessionsToOperatorSessions` deletes clinical sessions that lack operator identity. Record that invalidation. Do not treat it as silent success.

### Behavioral checks on the isolated catalog

- Tenant-aware foreign keys reject a cross-customer operator/provider/role/permission/session/outbox insert.
- Concurrent failed logins increment one operator counter atomically. Mixed success and failure cannot clear a concurrent lockout.
- Session issuance and revocation cannot leave an active session for a revoked operator.
- Outbox rows accept only complete attribution or a fully null legacy attribution. Cross-tenant operator references fail.
- A claimed payload remains identical after a later same-operator update. A successful completion clears `claimed_payload`.
- Two Pending rows or two Processing rows for the same `(customer_id, entity_type, entity_id)` fail. A Pending row and a Processing row may coexist after claim.
- Concurrent claims keep a single Processing owner.
- Capture SQL Server plans for case-insensitive username lookup against `IX_operators_customer_id_username`, credential-hash session lookup, and the eligibility projection.

Do not run these checks against Core. Agents must not execute them.

## Native mobile verification plan

JavaScript hardening tests are not native verification. This audit did not rebuild the installed client and did not reset the existing device database.

### Current environment observation

- Android device `SM_S918B`, serial `R5CW525RBPK`, attached.
- Package `com.gabielchabab.Dentrooper360` version `1.0.0`, `versionCode` 1, last update `2026-12-31 13:36:16`, `DEBUGGABLE`.
- Existing files include legacy `watermelon.db`, `watermelon.db-shm` and `watermelon.db-wal`.
- No `clinic_<customer>_<operator>` files were present.
- iOS tools `xcrun` and `idevice_id` are unavailable on this Windows host.

### Required setup

1. Maintainer authorization for a development rebuild. Do not uninstall or clear app data unless a separate reset is authorized.
2. Backend with Phase 1 migrations applied to an isolated development catalog, not Core.
3. Synthetic fixtures:
   - Customer A and Customer B
   - Customer A operators 1 and 2 sharing one provider
   - Customer B operator with the same operator display identity pattern as Customer A where useful
4. Development builds:
   - Android: `npm run android` from `mobile-app/`
   - iOS: `npm run ios` on a macOS host with Xcode
5. Metro serving this workspace after the rebuild.

### Matrix, both platforms, synthetic data only

| ID | Scenario | Pass condition |
| --- | --- | --- |
| N-01 | Two customers | Distinct operator files and keys; no cross-customer open |
| N-02 | Two operators sharing a provider | Independent files, vaults, checkpoints and keys |
| N-03 | Separate physical databases | Files named `clinic_<customer>_<operator>` |
| N-04 | Independent SQLCipher keys | Each operator file opens only with its v2 key |
| N-05 | Wrong-key rejection | Opening operator A's file with operator B's key fails closed and leaves the file |
| N-06 | Missing-key failure | Existing encrypted file with a deleted key fails closed and leaves the file |
| N-07 | Online logout | Clinical access seals; pairing remains; pending work stays in the original file |
| N-08 | Offline logout | Same seal; deferred revocation remains revocation-only |
| N-09 | Operator switch | Next operator cannot open or submit the previous operator's store |
| N-10 | Same-operator re-login | Original key reopens pending work; pre-logout generation cannot revive |
| N-11 | Termination and restart | Keys, files and pending work survive process death |
| N-12 | Pending-work preservation | Unsynced rows remain after logout and restart |
| N-13 | Interrupted deletion recovery | Key remains until files are confirmed gone; a newer incarnation is not destroyed |
| N-14 | Incarnation safety | Recreate after deletion uses a new binding incarnation |
| N-15 | Legacy v1 compatibility | Known v1 file opens only after successful v1 decryption; binding is absent before that open |
| N-16 | Write versus removal | An in-flight clinical write is not deleted as a clean store |

Record file names, pass/fail, and sanitized errors. Do not log keys or clinical payloads. Do not report mocked tests as native evidence.

## Baseline regression and dependency-security assessment

| Item | Predates Phase 1 | Blocks Phase 2 development | Blocks eventual release |
| --- | --- | --- | --- |
| ISSUE-001 `Payment_MissingRequiredCurrency_SkipsTheRow` | Yes. Phase 0 baseline 375 passed, 1 failed, 8 skipped, 384 total | No | Yes, while CI remains red, unless separately waived |
| `npm run audit:ci` / ISSUE-032 family | Yes. Phase 0 already failed on proposed exceptions, `domutils`, `node-forge`, `css-select` and obsolete `plist` | No | Yes, `check:ci` remains red |
| Backend NuGet High `Microsoft.Bcl.Cryptography` 10.0.2 GHSA-jhxf-6qff-p2jg (ISSUE-004) | Yes | No | Yes, until remediated or accepted |
| Sync NuGet High GHSA-846f-f764-76mx and Moderate GHSA-2fmv-rv2c-59x7 on `System.Security.Cryptography.Pkcs` 9.0.11 (ISSUE-019) | Yes | No | Yes, until remediated or accepted |
| Mobile architecture/naming/responsibility hash lock | No. Phase 0 `npm run check` passed. The lock failed after P1-05 and remains failed | Yes for a green local/CI gate | Yes |
| Native verification gap | No. Phase 1 isolation and encryption require it | No for starting later source work if the maintainer authorizes that; yes for Phase 1 verification | Yes |
| SQL Server verification gap | No as Phase 1 evidence; the opt-in skip predates Phase 1 | No for later source work if authorized; yes for Phase 1 verification | Yes |
| Clinical apply disabled | Intentional Phase 1 control | No | Production clinical sync remains disabled |

No unrelated dependency upgrade or payment-test correction was made.

Current `npm run audit:ci` failed with unexempted advisories on `@isaacs/nonrecursive-glob-match`, `domutils`, `glob`, `minimatch`, `node-forge`, `ua-parser-js` and the Expo chain; five proposed exceptions pending for `css-what` and `decode-uri-component`; `css-select` severity increase; and an obsolete `plist` exception.

## Automated verification

Environment: Windows, .NET SDK pin from the repository, Node 24.22.1. `CLINIC_SYNC_SQL_INTEGRATION` was unset. Photo SQL tests were excluded.

| Command | Result |
| --- | --- |
| `dotnet build Clinic.slnx -c Release` | Passed. 0 warnings, 0 errors |
| `dotnet test tests/Clinic.Tests/Clinic.Tests.csproj -c Release --filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"` | 496 passed, 1 failed, 22 skipped, 519 total. Failure: ISSUE-001. Skipped: 21 SQL Server opt-in tests and 1 first-sync benchmark |
| `dotnet build Dentrooper360SyncService.slnx -c Release` | Passed. 8 warnings: NU1902/NU1903 on `System.Security.Cryptography.Pkcs` 9.0.11. 0 errors |
| Worker tests excluding `PersonPhotoSqlServerWorkflowTests` | 239 passed, 0 failed, 0 skipped |
| Sync tests | 15 passed |
| Management tests | 24 passed |
| Wizard tests `Category!=Integration` | 159 passed |
| `npm run check` | Exit 1. typecheck 0; lint:ci 0 errors, 0 warnings, 4 suppressed; architecture/naming/responsibilities fail at `ClinicDatabaseManager.ts` hash lock; baseline-integrity 0 findings; validation 69/69; hardening 53 suites passed, including `operatorSqlitePhase1Audit`; i18n passed |
| `npm run audit:ci` | Failed. See assessment above |
| `dotnet list Clinic.slnx package --vulnerable --include-transitive` | High `Microsoft.Bcl.Cryptography` 10.0.2 |
| `dotnet list Dentrooper360SyncService.slnx package --vulnerable --include-transitive` | High and Moderate `System.Security.Cryptography.Pkcs` 9.0.11 |

Not run: SQL Server integration tests, Core SQL, development database migrate, photo SQL tests, installer lifecycle tests, native rebuild, iOS verification, architecture-policy hash update.

`dotnet ef migrations has-pending-model-changes` was not re-run in this audit.

## Phase 2 entry criteria

Phase 2 must not start from this audit.

Entry requires:

1. Maintainer acceptance of this completion audit.
2. Explicit maintainer authorization to start P2-01.
3. A recorded decision on outstanding Phase 1 verification: either complete SQL Server and native plans, or explicitly defer them without marking Phase 1 verified.
4. A recorded decision on the `ClinicDatabaseManager.ts` hash lock and the additional architecture-policy findings.
5. Clinical Core apply remaining disabled.
6. No Core SQL by agents.

P2-01 remains Not Implemented.

## Decisions and authorizations required

1. Accept or reject this audit. Phase 1 stays unverified either way until SQL Server and native evidence exist, unless the maintainer records a different verification standard.
2. Authorize isolated SQL Server catalog creation for the verification plan, or keep those tests skipped.
3. Authorize a development backend migrate, or leave Phase 1 migrations unapplied.
4. Approve or reject the proposed `ClinicDatabaseManager.ts` hash update. Do not treat approval as a green architecture gate.
5. Decide whether additional architecture, naming or responsibility exceptions may be added after a post-hash validator run.
6. Authorize a development rebuild and native matrix execution without resetting the current device database, or authorize a separate disposable device.
7. Confirm REV-306 through REV-309 meanings.
8. Keep REV-408 through REV-411 as clinical dispatch activation blockers.
9. Keep `CoreSync:ClinicalApplyEnabled` false.
10. Authorize Phase 2 only after the maintainer accepts the Phase 1 completion review.
11. Dependency upgrades and ISSUE-001 remain separately authorized work.

## Changed files in this audit

Mobile security corrections:

- `mobile-app/src/core/database/sqlcipher/confirmClinicSqliteEncryptionBindingAfterOpen.ts`
- `mobile-app/src/core/database/sqlcipher/resolveClinicSqliteEncryptionKey.ts`
- `mobile-app/src/core/database/sqlcipher/prepareClinicSqliteKey.ts`
- `mobile-app/src/core/database/sqlcipher/persistClinicSqliteEncryptionBinding.ts`
- `mobile-app/src/core/database/withPendingClinicSqliteDeletionLock.ts`
- `mobile-app/src/core/database/queuePendingClinicSqliteDeletes.ts`
- `mobile-app/src/core/database/queuePendingClinicSqliteKeyDelete.ts`
- `mobile-app/src/core/database/cancelPendingClinicSqliteDeletes.ts`
- `mobile-app/src/core/database/cancelPendingClinicSqliteKeyDeletes.ts`
- `mobile-app/src/core/database/reconcilePendingClinicSqliteFileDeletes.ts`
- `mobile-app/src/core/database/reconcilePendingClinicSqliteKeyDeletes.ts`
- `mobile-app/src/core/database/flushPendingClinicSqliteDeletes.ts`
- `mobile-app/src/core/database/flushPendingClinicSqliteKeyDeletes.ts`
- `mobile-app/src/core/database/clinicDatabaseWriteGate.ts`
- `mobile-app/src/core/database/bindClinicDatabaseWriteBoundary.ts`
- `mobile-app/src/core/database/openClinicDatabase.ts`
- `mobile-app/src/core/database/openCapturedOperatorStore.ts`
- `mobile-app/src/core/database/closeManagedOperatorClinicHandle.ts`
- `mobile-app/src/core/database/deleteOneOperatorClinicStore.ts`
- `mobile-app/src/core/database/operatorSqlitePhase1Audit.test.ts`
- `mobile-app/src/core/database/operatorSqliteLifecycleRemediation.test.ts`
- `mobile-app/scripts/run-hardening-tests.mts`

Documentation and trackers are listed in the Phase 1 progress record.

`architecture-policy.json` was not modified.
