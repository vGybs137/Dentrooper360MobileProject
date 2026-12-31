# P1-05 results — Operator-scoped local database and session isolation

| Field | Value |
| --- | --- |
| Date | 2026-12-31 |
| Branch | `feature/core-business-rules-integration` |
| Starting commit | `c7f98656` |
| Task | [P1-05](../phases/phase-01/P1-05.md) |
| Mapping | [CORE_TO_MOBILE_MAPPING.md](../CORE_TO_MOBILE_MAPPING.md) |
| Status | Implemented — Unverified |
| Next task | P1-06 is not started |

## Scope

Mobile operator-scoped local database and session isolation only. P1-06 per-operator encryption keys, 24-hour offline authorization expiry, Core ingestion, role-permission evaluation, branch switching, authoritative Core apply, rejected-draft handling, unrelated UI redesign and unrelated backend authentication refactoring were not started. Clinical Core apply remains disabled (`CoreSync:ClinicalApplyEnabled` default `false`). No Core SQL was executed. No local database was reset. No WatermelonDB schema migration was applied.

P1-01 through P1-04 source-code approval does not complete their outstanding SQL Server runtime verification.

## Local database architecture

One physical WatermelonDB file is opened per `(customer_id, operator_id)`.

Filename strategy:

```text
clinic_<normalizedCustomerId>_<normalizedOperatorId>
```

Normalization lowercases the identifier and strips every character that is not alphanumeric. Hyphens in UUIDs are removed, so two UUID pairs cannot collide after stripping.

`ClinicDatabaseManager` keys open handles, in-flight opens and the active connection by `customerId::operatorId`. A handle belongs to exactly one customer/operator scope. Opening requires a signed-in operator whose customer matches the requested clinic. After an asynchronous open, the manager discards the handle if the active operator changed.

The existing SQLCipher open path is unchanged. All operator files still use the device key `clinic.sqliteKey.v1`. Per-operator key management remains P1-06.

Pairing creates clinic metadata only. It does not open a clinical database.

## Identity and resource scoping

The backend field `operator_id` is consumed from login and `/me`. Missing or malformed operator identity fails closed.

| Identity | Mobile field | Role |
| --- | --- | --- |
| Linked clinical provider | `AuthUser.id` | Clinical ownership, schedule and UI |
| Internal operator UUID | `AuthUser.operatorId` | Authentication and local-storage identity |

Transport is unchanged: device JWT, `X-Provider-Session`, and `provider_session_*` response fields. No additional authentication credential was introduced.

Operator-dependent resources are scoped by customer and operator:

- Operator session credentials
- Pending logout revocation records
- Clinical database registry rows
- Synchronization checkpoints
- Pending mutations, because they live in the operator SQLite file
- Request `scopeKey`
- Clinical state caches cleared on logout
- Database subscriptions, which bind only to the active operator handle

Device pairing, per-clinic refresh tokens and registration recovery tokens remain customer/device scoped.

## Database lifecycle

1. Pairing stores device credentials and clinic registry metadata. No clinical file is opened.
2. Operator login maps `operator_id`, stores the clinical session under the operator vault key, and lets `ClinicSessionProvider` open only that operator's file.
3. Logout immediately withholds the clinical credential, cancels sync, releases open handles, clears in-memory clinical state, and leaves the operator SQLite files on disk.
4. The next operator opens only that operator's authorized file.
5. The original operator recovers the sealed file after a later authorized login. The next operator never submits the previous operator's pending rows.

Clinic switching still uses the existing handoff. After the handoff, the previous handle is released. The target operator store opens only after the stored clinical session is restored for that clinic.

Warm-budget demotion does not open another operator's sealed file. Closed foreign-operator stores stay on disk with their pending work.

## SecureStore naming conventions

| Key | Scope | Purpose |
| --- | --- | --- |
| `auth.providerSession.v1.<customerId>.<hexOperatorId>` | Customer + operator | Live clinical session |
| `auth.providerSession.active.v1.<customerId>` | Customer | Pointer to the clinic's last operator session key |
| `auth.providerRevocationPending.v1` | Device list of customer + operator records | Offline logout revocation |
| `auth.logoutPending.v1` | Device | Interrupted logout marker |
| `auth.refreshToken.v1` / `auth.refreshToken.clinic.v1.<customerId>` | Device / customer | Pairing credentials, unchanged |
| `auth.registrationRecovery.v1.<customerId>` | Customer | Registration recovery, unchanged |
| `clinic.registry.v1` | Device | Registry now stores operator-scoped rows keyed by `customerId::operatorId` |
| `clinic.sqliteKey.v1` | Device | SQLCipher key, unchanged until P1-06 |

Sessions stored under the previous provider-keyed vault, or sessions missing `operatorId`, are not restored.

Request scope key:

```text
<customerId>|<operatorId>|<provider generation>|<sessionEpoch>
```

## Logout and switching workflows

Online login and operator switching still require network authentication.

Logout reuses `completeProviderLogout`:

- Marks `auth.logoutPending.v1`
- Stops synchronization and token refresh
- Attempts a final sync while the departing operator is still bound
- Begins logout so new clinical opens and credential writes fail
- Waits for clinic sync idle
- Records pending revocation scoped by customer and operator
- Revokes the clinical session when online
- Deletes the live operator session, releases database handles and clears runtime caches
- Keeps device pairing, refresh and recovery credentials

Offline logout seals immediately and leaves the revocation obligation for the next online launch.

Application restart restores only the saved operator's session. A persisted user without a valid `operatorId` is dropped and must log in again.

## Synchronization isolation

`synchronize` captures the originating customer/operator scope and revalidates it before pull apply, push, checkpoint updates, photo backfill and UI sync-status updates. `assertClinicSyncBinding` requires matching customer, operator, provider session, JWT clinic claim and operator-scoped registry row. Legacy clinic-wide registry names are refused.

Debounced, periodic and connectivity sync still call `synchronize` for the active clinic. After logout or operator change, binding fails closed because the operator identity no longer matches. Background tasks cannot open a sealed handle or send pending work with another operator's credentials.

The existing WatermelonDB sync engine and idempotency retries are unchanged.

## Legacy database handling

Existing clinic-wide files are not claimed, renamed, exposed or migrated to the first operator who logs in:

- `watermelon`
- `clinic_<customerId>`

Pairing no longer claims the legacy `watermelon` name. Operator stores always receive a new `clinic_<customer>_<operator>` file. Legacy files remain on disk and inaccessible until a separately authorized migration or development reset. D-05.2 allows a clean development schema; D-05.3 forbids an unauthorized destructive reset. Neither reset was performed.

## Review identifiers

The P1-05 task instruction restores these original review identifiers:

| ID | Meaning | Status |
| --- | --- | --- |
| REV-306 | Unpaired registration claim concurrency | Outstanding |
| REV-307 | `principal_customer_id` consistency invariant | Outstanding |
| REV-308 | Device-session-to-pairing database isolation | Outstanding |
| REV-309 | Outstanding SQL Server verification | Outstanding |

P1-04 remediation had temporarily mapped REV-306 through REV-309 to outstanding P1-03 SQL Server items because the original review text was not found. This P1-05 record follows the task instruction. Those SQL Server items remain outstanding independently and are not closed.

Core dispatch activation blockers recorded and not implemented in P1-05:

| ID | Blocker |
| --- | --- |
| REV-408 | Implicit completion of unmentioned acknowledged operations |
| REV-409 | Reconstruction of missing frozen Processing payloads |
| REV-410 | Pending/Processing ordering and SQL Server claim concurrency |
| REV-411 | Worker compatibility enforcement before enabling clinical dispatch |

Clinical Core apply stays disabled until these activation safeguards are implemented and verified.

## Changed files

Mobile identity, vault and session:

- `mobile-app/src/shared/utils/canonicalOperatorId.ts`
- `mobile-app/src/shared/index.ts`
- `mobile-app/src/core/security/types/authUser.ts`
- `mobile-app/src/core/security/types/providerSession.ts`
- `mobile-app/src/core/session/authWire.types.ts`
- `mobile-app/src/core/session/mapAuthUser.ts`
- `mobile-app/src/core/session/mapProviderSession.ts`
- `mobile-app/src/core/session/api/login.ts`
- `mobile-app/src/core/session/api/pairDevice.ts`
- `mobile-app/src/core/security/vault/toProviderSessionKey.ts`
- `mobile-app/src/core/security/vault/persistProviderSession.ts`
- `mobile-app/src/core/security/vault/readProviderSession.ts`
- `mobile-app/src/core/security/vault/clearProviderSession.ts`
- `mobile-app/src/core/security/vault/credentialVault.constants.ts`
- `mobile-app/src/core/security/vault/pendingProviderRevocation.types.ts`
- `mobile-app/src/core/security/vault/readPendingProviderRevocations.ts`
- `mobile-app/src/core/security/session/persistPendingProviderRevocation.ts`
- `mobile-app/src/core/security/session/clearPendingProviderRevocation.ts`
- `mobile-app/src/core/security/session/establishProviderSession.ts`
- `mobile-app/src/core/security/session/restoreProviderSession.ts`
- `mobile-app/src/core/security/session/isProviderSessionBound.ts` (fails closed when the bound operator identity is missing or malformed)
- `mobile-app/src/core/security/session/readRequestCredentials.ts`
- `mobile-app/src/core/security/gates/hasActiveProviderSession.ts`
- `mobile-app/src/core/security/gates/useHasActiveProviderSession.ts`
- `mobile-app/src/core/security/state/authStore.ts`

Database registry and lifecycle:

- `mobile-app/src/core/database/clinicDbNames.ts`
- `mobile-app/src/core/database/operatorStoreKey.ts`
- `mobile-app/src/core/database/isLegacyClinicDbName.ts`
- `mobile-app/src/core/database/readActiveOperatorScope.ts`
- `mobile-app/src/core/database/ClinicDatabaseManager.ts`
- `mobile-app/src/core/database/demoteOperatorClinicDatabase.ts`
- `mobile-app/src/core/database/deleteClinicOperatorData.ts`
- `mobile-app/src/core/database/resetAllClinicOperatorData.ts`
- `mobile-app/src/core/database/clinicRegistryMerge.ts`
- `mobile-app/src/core/database/registry/*` operator-scoped lookup, create, checkpoint and removal helpers
- `mobile-app/src/core/database/flushPendingClinicSqliteDeletes.ts`
- `mobile-app/src/core/database/index.ts`

Session, sync and bootstrap:

- `mobile-app/src/bootstrap/providers/ClinicSessionProvider.tsx`
- `mobile-app/src/bootstrap/providers/clinicSessionDatabase.ts`
- `mobile-app/src/bootstrap/startup/useStartupSessionCheck.ts`
- `mobile-app/src/core/session/completeProviderLogout.ts`
- `mobile-app/src/core/session/finishClinicHandoff.ts`
- `mobile-app/src/core/session/switchClinic.ts`
- `mobile-app/src/core/session/ensureClinicDeviceSession.ts`
- `mobile-app/src/core/session/restoreClinicProviderSession.ts`
- `mobile-app/src/core/session/resumePendingProviderLogout.ts`
- `mobile-app/src/core/session/retryPendingProviderRevocations.ts`
- `mobile-app/src/core/sync/assertClinicSyncBinding.ts`
- `mobile-app/src/core/sync/assertCapturedOperatorScope.ts`
- `mobile-app/src/core/sync/synchronize.ts`

Tests:

- `mobile-app/src/core/session/operatorSessionIsolation.test.ts`
- `mobile-app/src/shared/utils/canonicalOperatorId.test.ts`
- `mobile-app/src/core/session/phase5SessionIsolation.test.ts`
- `mobile-app/src/core/security/session/providerLogout.test.ts`
- `mobile-app/src/bootstrap/providers/clinicSessionDatabase.test.ts`
- `mobile-app/src/core/session/refresh/scopedRequestRetry.test.ts`
- `mobile-app/src/core/security/gates/authGate.test.ts`
- `mobile-app/src/core/security/session/providerSessionRestore.test.ts`
- `mobile-app/src/core/session/finalAcceptanceHardening.test.ts`
- `mobile-app/src/core/session/sessionUser.test.ts`
- `mobile-app/scripts/run-hardening-tests.mts`

Documentation is listed in the documentation section.

## Verification

Automated JavaScript / TypeScript checks:

| Command | Outcome |
| --- | --- |
| `npm run typecheck` | Passed |
| `npm run lint:ci` | Passed. `eslint: 0 errors, 0 warnings, 4 suppressed` |
| `npm run test:hardening` | Passed, including `phase5SessionIsolation`, `providerLogout`, `clinicSessionDatabase`, `operatorSessionIsolation` and `canonicalOperatorId` |
| `npm run i18n:check` | Passed |
| `npm run check:baseline-integrity` | Passed |
| `npm run test:validation` | Passed, 69 tests |
| `npm run check:architecture` | Failed: `ClinicDatabaseManager.ts` contentSha256 lock requires maintainer reassessment. Expected `dee869430eb59d66b2cc4591869a32126a0adda82122a7ca46fde9bfcf3bb14e`, actual `38b4143e8cb7fea02ac78be4d4fba2cf6725591ee972d70781a69fa86da3855b` |
| `npm run check:naming` | Failed for the same hash lock |
| `npm run check:responsibilities` | Failed for the same hash lock |
| `npm run check` | Failed because architecture, naming and responsibility gates stop at the hash lock. The remaining gates in that run passed. |

`ClinicDatabaseManager.ts` was edited because operator isolation cannot be implemented without changing handle ownership. The file NCLOC is 350, below the previous ceiling of 392. Hash values in `architecture-policy.json` were not updated. Maintainer reassessment is required.

Hardening coverage added or extended:

- Two operators within one customer
- Identical operator identifiers across customers
- Two operators sharing one clinical provider
- Independent physical database names and registry rows
- Independent synchronization checkpoints
- Operator session storage isolation
- Missing operator identity
- Legacy clinic-wide database name refusal
- Stale session writes after operator change
- Stale captured sync scope after operator switch
- Recovery of the original operator session and checkpoint after a later sign-in
- Stale HTTP retry refusal after operator switch (`scopedRequestRetry`)
- Pairing registry rows that do not claim a clinical file (`phase5SessionIsolation`)
- Existing pairing, logout and refresh-token suites (`phase5SessionIsolation`, `providerLogout`, `providerSessionRestore`, `finalAcceptanceHardening`)

Pending mutation isolation is enforced by separate SQLite files. The JavaScript tests assert independent filenames, registry rows and checkpoints. They do not open native WatermelonDB.

## Native verification limitations

An Android device was attached over wireless ADB (`192.168.1.5:37463`). Default-user package listing succeeded. `pm path com.gabielchabab.Dentrooper360` returned no package. Expo Go (`host.exp.exponent`) is installed and is not a SQLCipher verification target. A later `pm list packages` still failed for user 150. iOS tools (`xcrun`, `idevice_id`) are unavailable on this Windows host. No native database open, logout, operator switch or restart smoke was performed.

Automated JavaScript tests are not a substitute for native SQLCipher verification.

## Remaining P1-06 dependencies

- Per-operator SQLCipher key generation, storage and rotation
- Key deletion when an operator store is removed
- Confirmation that operator files cannot be opened with another operator's key
- Native verification of encrypted operator-scoped files on Android and iOS

## Documentation updated

- `implementation/core-business-rules/phases/phase-01/P1-05.md`
- `implementation/core-business-rules/phases/phase-01/README.md`
- `implementation/core-business-rules/MASTER_PLAN.md`
- `implementation/core-business-rules/PROGRESS.md`
- `implementation/core-business-rules/README.md`
- `implementation/core-business-rules/TRACEABILITY_MATRIX.md`
- `implementation/core-business-rules/TEST_MATRIX.md`
- `implementation/core-business-rules/RISK_REGISTER.md`
- `implementation/core-business-rules/CORE_TO_MOBILE_MAPPING.md`
- `docs/maintenance/known-issues.md` (`ISSUE-064` remains Deferred pending native evidence)
- `mobile-app/docs/data-access.md`
- `mobile-app/docs/security-boundaries.md`
- `mobile-app/docs/state-management.md`
- `mobile-app/docs/validation.md`
- `mobile-app/src/core/security/MODULE.md`

## Compatibility and risks

- Operators with only a legacy clinic-wide file start with an empty operator store. Local pending work in the legacy file stays inaccessible.
- Previously stored provider-keyed clinical sessions require a new login.
- Warm-clinic demotion will not open another operator's sealed file, so unused operator files can remain on disk.
- `ClinicDatabaseManager.ts` hash-lock reassessment is outstanding.
- Clinical Core apply remains disabled.
