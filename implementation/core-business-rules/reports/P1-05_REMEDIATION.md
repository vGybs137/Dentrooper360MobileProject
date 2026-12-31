# P1-05 remediation — Operator database lifecycle and isolation

| Field | Value |
| --- | --- |
| Date | 2026-12-31 |
| Branch | `feature/core-business-rules-integration` |
| Starting commit | `1c392361` |
| Task | [P1-05](../phases/phase-01/P1-05.md) remediation (REV-501 through REV-508) |
| Mapping | [CORE_TO_MOBILE_MAPPING.md](../CORE_TO_MOBILE_MAPPING.md) |
| Status | Implemented — Unverified |
| Next task | P1-06 is not started |

## Scope

Operator database lifecycle and isolation remediation only. The approved customer/operator physical database architecture is unchanged: one WatermelonDB file per `(customer_id, operator_id)` named `clinic_<customer>_<operator>`. P1-06 per-operator encryption keys, 24-hour offline authorization expiry, Core ingestion, Core apply and unrelated functionality were not started. Clinical Core apply remains disabled (`CoreSync:ClinicalApplyEnabled` default `false`). No Core SQL was executed. No local database was reset. No WatermelonDB schema migration was applied. Protected `architecture-policy.json` hashes were not updated.

P1-01 through P1-04 source-code approval does not complete their outstanding SQL Server runtime verification.

## Findings addressed

### REV-501 — Active database access

`requireActive`, `tryGetActive`, `ensureActive`, `setActive` and `getOrOpen` now validate the live authenticated customer/operator scope before returning or publishing a handle.

Live scope requires a bound provider session, matching operator identity, and no device or provider logout. During logout, session invalidation and scope transitions the accessors fail closed and never return a handle captured for a previous operator or generation.

`readActiveOperatorScope` now includes `sessionEpoch`, provider `generation` and request `scopeKey`. Accessors compare the published handle to that live scope on every call.

### REV-502 — Database lifecycle concurrency

Asynchronous open and activation capture an immutable scope before the first await. In-flight opens are keyed by `storeKey|sessionEpoch|generation`, so a later session cannot reuse a previous open promise.

After every asynchronous boundary the captured scope is revalidated. A stale open closes the unused handle and does not attach it to the newly authenticated session. `releaseOpenDatabases` waits for in-flight opens, then closes only handles that do not belong to the current live session. A stale close cannot remove a handle opened by a newer generation.

Open publication lives in `openCapturedOperatorStore.ts`. The manager remains the lifecycle coordinator.

### REV-503 — Logout sealing

Provider logout now seals clinical access immediately after stopping sync:

1. Mark `auth.logoutPending.v1` and persist the operator-scoped revocation obligation.
2. Stop synchronization and token refresh.
3. Begin logout, withhold the provider credential and seal the active database handle.
4. Wait for in-flight sync to go idle.
5. Attempt best-effort revocation.
6. Delete the live operator session, close handles and clear runtime caches.

Logout no longer waits for a network final sync before sealing. Pending work stays in the original operator SQLite file. Offline logout is immediate. Deferred revocation remains durable through the logout marker and pending-revocation record. Pairing, device refresh and recovery credentials are preserved.

Interrupted logout recovery also seals clinical access before wiping the stored session.

### REV-504 — Synchronization generation binding

`synchronize` captures the live scope, including `sessionEpoch`, `generation` and `scopeKey`, before opening the database or contacting the network. The captured scope is revalidated before pull submission, after pull, before and after push, before checkpoint updates, before UI sync-status updates, and around photo backfill.

An in-flight run started by a previous generation is not reused after the same operator logs in again. The stale run is awaited, then the new session starts its own run. Retries reuse the original captured scope, so a re-login cannot make a pre-logout run valid.

### REV-505 — Mandatory operator binding

`isProviderSessionBound` now requires an explicit matching operator identity. A missing, null or malformed operator fails closed.

Call sites audited:

| Call site | Role |
| --- | --- |
| `restoreProviderSession` | Restoration. Already required `user.operatorId` and passes it into the binding check. |
| `hasActiveProviderSession` / `useHasActiveProviderSession` | Clinical authorization gate. |
| `readRequestCredentials` | Clinical request credentials. |

Session discovery still reads the vault by customer and operator. Clinical database access, clinical requests and synchronization require a bound session whose operator matches the saved user.

### REV-506 — Explicit registry identity

Pairing metadata and operator clinical metadata are separate:

- `getOrCreateClinicRegistryEntry(customerId)` creates pairing metadata only and no longer infers the active operator.
- Operator rows require an explicit operator id.
- `lookupClinicRegistryEntry(customerId, operatorId)` returns the pairing row when `operatorId` is null, otherwise only that operator row. It never falls back from one identity to the other.
- Checkpoint, warm and last-sync helpers resolve the saved operator for that customer and do not read another customer's pairing row.

Registry read-modify-write operations run under `withClinicRegistryLock` through `mutateClinicRegistry`, so concurrent updates cannot lose another customer or operator row.

### REV-507 — Safe demotion and deletion

Warm-budget demotion requires an explicit customer and operator, plus a live session for that same operator. A sealed foreign-operator database is not opened, drained, closed or deleted merely to enforce the budget. Drain runs only when the live session matches that same customer and operator. Unsynced work that cannot be drained keeps the store warm. With no active operator store, the budget loop records the warm count and does not demote anyone.

Clinic removal deletes only the current operator's inspectable store after an unsynced check. Other operators' sealed files stay on disk. Legacy `watermelon` and `clinic_<customer>` files remain inaccessible. Pending SQLite cleanup skips any filename still referenced by the registry, so another operator's live file is not unlinked.

Support `resetAll` remains the existing authorized wipe path and was not invoked.

### REV-508 — Architecture policy reassessment

`ClinicDatabaseManager.ts` remains the process-wide connection lifecycle coordinator. The class is still unexported; callers use the `clinicDatabaseManager` singleton. Naming exceptions `NAME-GENERIC-TOKEN` and `NAME-EXPORT-AGREEMENT` remain justified.

Justified extractions keep the manager under the NCLOC hard ceiling:

| File | Responsibility |
| --- | --- |
| `openCapturedOperatorStore.ts` | Open one captured operator store and discard a stale handle |
| `enforceOperatorWarmBudget.ts` | Warm-clinic LRU budget loop |
| `captureClinicalDatabaseScope.ts` | Capture live clinical scope or throw |
| `sameOperatorScope.ts` | Compare captured and live session scopes |
| `clinicDatabaseOpener.ts` | Bound opener used by production and hardening tests |
| `registry/mutateClinicRegistry.ts` | Serialized registry mutation |
| `registry/withClinicRegistryLock.ts` | Process-local registry write lock |

`ClinicDatabaseManager.ts` NCLOC is 358, below the previous recorded ceiling of 392 and the hard ceiling of 400.

Protected hashes were not regenerated. Maintainer approval is required before updating `architecture-policy.json`.

Evidence for that review:

| Field | Value |
| --- | --- |
| Locked path | `src/core/database/ClinicDatabaseManager.ts` |
| Expected hash | `dee869430eb59d66b2cc4591869a32126a0adda82122a7ca46fde9bfcf3bb14e` |
| Actual hash after this remediation | `0c8997ec305c8cb505dc2fdf52ebc00d165c99fc1875fa8771ffa9ec81787af0` |
| Locked rules | `RESP-SEMANTIC-REVIEW`, `NAME-GENERIC-TOKEN`, `NAME-EXPORT-AGREEMENT` |
| Responsibility after change | Single database-connection lifecycle coordinator; open, demote, delete and registry helpers remain extracted |
| NCLOC | 358 |

## Lifecycle guarantees

- Clinical handles are bound to customer, operator, `sessionEpoch`, provider `generation` and request `scopeKey`.
- Logout and scope transitions fail closed before a stale handle can be returned.
- A stale open, close or activation cannot publish into a newly authenticated session.
- Logout seals clinical access without waiting for network synchronization.
- Pending work remains in the original operator file.
- A synchronization run cannot become valid merely because the same operator logs in again.
- Pairing metadata cannot be treated as a clinical operator store.
- Warm-budget demotion does not open a sealed foreign-operator database.
- Another operator's unsynchronized work is not deleted.

## Changed files

Lifecycle and scope:

- `mobile-app/src/core/database/ClinicDatabaseManager.ts`
- `mobile-app/src/core/database/readActiveOperatorScope.ts`
- `mobile-app/src/core/database/readSavedOperatorIdentity.ts`
- `mobile-app/src/core/database/sameOperatorScope.ts`
- `mobile-app/src/core/database/captureClinicalDatabaseScope.ts`
- `mobile-app/src/core/database/clinicDatabaseOpener.ts`
- `mobile-app/src/core/database/openCapturedOperatorStore.ts`
- `mobile-app/src/core/database/openClinicHandle.types.ts`
- `mobile-app/src/core/database/enforceOperatorWarmBudget.ts`
- `mobile-app/src/core/database/demoteOperatorClinicDatabase.ts`
- `mobile-app/src/core/database/deleteClinicOperatorData.ts`
- `mobile-app/src/core/database/flushPendingClinicSqliteDeletes.ts`
- `mobile-app/src/core/database/index.ts`

Registry:

- `mobile-app/src/core/database/registry/lookupClinicRegistryEntry.ts`
- `mobile-app/src/core/database/registry/getOrCreateClinicRegistryEntry.ts`
- `mobile-app/src/core/database/registry/markClinicSynced.ts`
- `mobile-app/src/core/database/registry/markClinicOpened.ts`
- `mobile-app/src/core/database/registry/markClinicCold.ts`
- `mobile-app/src/core/database/registry/isClinicWarm.ts`
- `mobile-app/src/core/database/registry/getClinicLastSuccessfulSyncAt.ts`
- `mobile-app/src/core/database/registry/rememberClinicUserProfile.ts`
- `mobile-app/src/core/database/registry/clearClinicPendingRemoval.ts`
- `mobile-app/src/core/database/registry/markClinicPendingRemoval.ts`
- `mobile-app/src/core/database/registry/removeClinicRegistryEntry.ts`
- `mobile-app/src/core/database/registry/clearClinicRegistry.ts`
- `mobile-app/src/core/database/registry/mutateClinicRegistry.ts`
- `mobile-app/src/core/database/registry/withClinicRegistryLock.ts`

Session, sync and bootstrap:

- `mobile-app/src/core/security/session/isProviderSessionBound.ts`
- `mobile-app/src/core/security/session/runProviderLogout.ts`
- `mobile-app/src/core/session/completeProviderLogout.ts`
- `mobile-app/src/core/session/resumePendingProviderLogout.ts`
- `mobile-app/src/core/sync/assertCapturedOperatorScope.ts`
- `mobile-app/src/core/sync/synchronize.ts`
- `mobile-app/src/bootstrap/bindCoreServices.ts`
- `mobile-app/src/bootstrap/providers/ClinicSessionProvider.tsx`

Tests:

- `mobile-app/src/core/database/operatorDatabaseLifecycle.test.ts`
- `mobile-app/src/core/session/operatorSessionIsolation.test.ts`
- `mobile-app/src/core/security/session/providerLogout.test.ts`
- `mobile-app/scripts/run-hardening-tests.mts`

## Verification

Automated JavaScript / TypeScript checks:

| Command | Outcome |
| --- | --- |
| `npm run typecheck` | Passed |
| `npm run lint:ci` | Passed. `eslint: 0 errors, 0 warnings, 4 suppressed` |
| `npm run test:hardening` | Passed, 50 suites, including `operatorDatabaseLifecycle`, `operatorSessionIsolation`, `providerLogout`, `providerSessionRestore`, `phase5SessionIsolation`, `finalAcceptanceHardening` and `scopedRequestRetry` |
| `npm run i18n:check` | Passed |
| `npm run check:baseline-integrity` | Passed |
| `npm run test:validation` | Passed, 69 tests |
| `npm run check:architecture` | Failed at policy load: `ClinicDatabaseManager.ts` contentSha256 lock requires maintainer reassessment. Expected `dee869430eb59d66b2cc4591869a32126a0adda82122a7ca46fde9bfcf3bb14e`, actual `0c8997ec305c8cb505dc2fdf52ebc00d165c99fc1875fa8771ffa9ec81787af0` |
| `npm run check:naming` | Failed for the same hash lock |
| `npm run check:responsibilities` | Failed for the same hash lock |
| `npm run check` | Exit 1. `typecheck`, `lint:ci`, `check:baseline-integrity`, `test:validation` (69 tests, 69 pass), `test:hardening` (50 suites) and `i18n:check` passed. `check:architecture`, `check:naming` and `check:responsibilities` failed at policy load because of the `ClinicDatabaseManager.ts` contentSha256 lock |

Hardening coverage added or extended:

- Stale active database access after logout
- Operator A switching to Operator B during database opening
- Logout and re-login by the same operator during a captured synchronization scope
- Old-session callbacks attempting to update a new session
- Concurrent database opening and closing
- Immediate offline logout sealing
- Missing or mismatched operator identity
- Pairing-only registry access
- Registry updates involving different customers and operators
- Safe warm-budget demotion of a foreign-operator store without opening, draining, closing or deleting it
- Preservation of sealed pending work and independent checkpoints
- Existing device pairing, session restoration and refresh regressions

The JavaScript tests use a bound fake opener. They do not open native WatermelonDB or SQLCipher.

## Native verification limitations

An Android device (`SM_S918B`) was attached over wireless ADB (`192.168.1.5:37463`). User 0 lists `com.gabielchabab.Dentrooper360` version `1.0.0` (`versionCode` 1, last update `2026-12-31 11:10:30`). The development client previously launched `MainActivity`. That launch is not a SQLCipher isolation test of this remediation: the installed binary is not a rebuild of the uncommitted source, Metro was not serving this workspace, and no two-operator login, logout, switch or restart was performed. iOS tools (`xcrun`, `idevice_id`) are unavailable on this Windows host. JavaScript tests are not a substitute for native SQLCipher verification.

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
- `docs/maintenance/known-issues.md`
- `mobile-app/docs/data-access.md`
- `mobile-app/docs/security-boundaries.md`
- `mobile-app/docs/state-management.md`
- `mobile-app/docs/validation.md`
- `mobile-app/src/core/security/MODULE.md`

## Compatibility and risks

- Clinic removal no longer deletes another operator's sealed SQLite file. Those files remain on disk until a later authorized cleanup.
- Operators with only a legacy clinic-wide file still start with an empty operator store.
- `ClinicDatabaseManager.ts` hash-lock reassessment is outstanding.
- Clinical Core apply remains disabled.
