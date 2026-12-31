# P1-06 remediation — Encryption key and database lifecycle

| Field | Value |
| --- | --- |
| Date | 2026-12-31 |
| Branch | `feature/core-business-rules-integration` |
| Starting commit | `117a131d` |
| Task | [P1-06](../phases/phase-01/P1-06.md) remediation (REV-601 through REV-609) |
| Mapping | [CORE_TO_MOBILE_MAPPING.md](../CORE_TO_MOBILE_MAPPING.md) |
| Status | Implemented — Unverified |
| Next action | Phase 1 completion review. Do not start Phase 2. |

## Scope

Operator encryption-key and database-lifecycle remediation only. The approved independent operator encryption architecture is unchanged: one SQLCipher file per `(customer_id, operator_id)` named `clinic_<customer>_<operator>`, with a per-operator v2 key. No new cryptographic library was introduced. Existing files were not silently rekeyed, migrated, deleted or recreated. Clinical Core apply remains disabled (`CoreSync:ClinicalApplyEnabled` default `false`). No Core SQL was executed. No local database was reset. No WatermelonDB schema migration was applied. Protected `architecture-policy.json` hashes were not updated.

P1-01 through P1-05 source-code approval does not complete outstanding SQL Server or native mobile verification.

## Findings addressed

### REV-601 — Encryption version binding

Each operator store now has explicit encryption-version metadata in SecureStore:

`clinic.sqliteEncryption.v1.<canonicalCustomerId>.<canonicalOperatorId>`

The record stores `{ version, dbName, incarnation }` where `version` is `v1` or `v2`.

Provenance used at open:

| Class | How it is established |
| --- | --- |
| Genuinely new database | Main file and all sidecars/migration leftovers are confirmed absent |
| Known v2 | Persisted binding `v2`, or unbound file with a valid stored v2 key |
| Known legacy v1 | Persisted binding `v1`, or unbound file with no v2 key, no v2 index membership, and a valid stored v1 key |
| Unknown | Existing artifacts whose key inventory cannot establish v1 or v2 |

The encrypted SQLite header is used only to refuse plaintext. It is never used as the sole evidence of encryption version.

A v2 binding, or a v2 index entry without a stored v2 key, never falls back to `clinic.sqliteKey.v1`. Missing or invalid v2 material fails closed and leaves the file in place.

Controlled strategy for existing v1-encrypted operator databases:

1. Leave the original files and the v1 key in place.
2. Open them only after metadata or the unbound key inventory classifies them as known legacy v1.
3. Persist the v1 binding so later opens do not reclassify from the header.
4. Do not create a replacement v2 key, rekey, delete or recreate those files.
5. Authorize a later controlled migration only after native verification and an explicit maintainer decision. That migration must use the recoverable rekey procedure in REV-605.

Residual risk: a pre-remediation v2 file that lost both its v2 key and its index entry, while a v1 key still exists, could be classified as legacy v1. SQLCipher open with the wrong key then fails closed and leaves the file in place.

### REV-602 — Exclusive database lifecycle

`withOperatorClinicLifecycleLock` serializes, per operator store key:

- open and close
- pending-work inspection
- demotion
- deletion and recreation
- key retrieval, creation and destruction
- deferred file and key deletion recovery

The lock is reentrant through an explicit lease so nested helpers can reuse the holder without `AsyncLocalStorage`. Lock order is lifecycle first, then `withClinicSqliteKeyLock`.

Session-generation safeguards remain: captured `sessionEpoch`, provider `generation` and `scopeKey` are revalidated after asynchronous boundaries. A stale session cannot publish, inspect or destroy another session's store.

`ClinicDatabaseManager` remains the process-wide coordinator. Independently meaningful operations were extracted so the manager stays below its architecture limits.

### REV-603 — Confirmed file absence

Artifact inspection distinguishes `absent`, `present`, `unreadable` and `inaccessible`. A missing or unreadable header is not treated as proof of absence.

Before an operator v2 key is destroyed, `confirmClinicSqliteArtifactsAbsent` requires confirmed absence of:

- the main database file
- `-wal`, `-shm` and `-journal` sidecars
- `.migrating` and `.plaintext` leftovers and their sidecars

If absence cannot be established, the key is retained and the operation fails closed. Failed deletion queues durable recovery records.

### REV-604 — Deferred deletion safety

Pending file deletions and pending key deletions are reviewed together.

- New recovery records carry customer, operator, deterministic filename and incarnation.
- Legacy string file-deletion records remain readable for recovery of older obligations.
- Malformed pending records fail closed and leave keys and files in place.
- Flush re-reads the current pending list and registry ownership inside the lifecycle lock.
- A cancelled obligation is not restored by a concurrent flush write.
- A newer incarnation cannot be destroyed by an older obligation.
- Opening or recreating a store cancels stale file and key deletion obligations for that identity.
- Recovery remains durable across application termination.

### REV-605 — Key rotation

The current native dispatcher still has no safe `PRAGMA rekey` path. Rotation was not implemented. No new cryptographic library was introduced.

Recoverable future rekey procedure, for a later authorized native change:

1. Acquire the operator lifecycle lock and revalidate the live session.
2. Confirm the target files exist and that encryption metadata names a known version.
3. Persist a durable rekey obligation containing the current incarnation, a staging key name and a new independently generated 256-bit key. Never log key material.
4. Open the existing file with the current authorized key.
5. Apply SQLCipher rekey through a native dispatcher path that can be interrupted and resumed.
6. Close, reopen with the staging key, and verify `cipher_version` plus a known synthetic read.
7. Persist the new key and a new binding incarnation, then destroy the previous key and the staging record.
8. If any step fails before verification, keep the original key and leave the file in place.

Interruption recovery:

- Obligation present, file still opens with the original key: discard the unused staging key and retry or abort.
- Obligation present, file opens only with the staging key: complete step 7.
- Obligation present, file opens with neither key: fail closed and retain both key records.

Verification after recovery must use synthetic records only and must not inspect or log raw keys.

Unresolved requirements:

- Native SQLCipher rekey support and the interruption matrix above
- Authorized migration of known legacy v1 operator files
- Native confirmation that a v1 file is not opened with a v2 key

### REV-606 — Architecture validation

`ClinicDatabaseManager.ts` remains the single database-connection lifecycle coordinator. The class is still unexported; callers use the `clinicDatabaseManager` singleton. Naming exceptions `NAME-GENERIC-TOKEN` and `NAME-EXPORT-AGREEMENT` remain justified after this change.

Extracted responsibilities include encryption binding, artifact inspection, lifecycle locking, demotion preparation, deletion helpers, pending-delete reconciliation and wipe key destruction.

`ClinicDatabaseManager.ts` NCLOC is 355, below the recorded ceiling of 392 and the hard ceiling of 400.

Protected hashes were not regenerated. Maintainer approval is required before updating `architecture-policy.json`.

Evidence for that review:

| Field | Value |
| --- | --- |
| Locked path | `src/core/database/ClinicDatabaseManager.ts` |
| Expected hash | `dee869430eb59d66b2cc4591869a32126a0adda82122a7ca46fde9bfcf3bb14e` |
| Actual hash after P1-06 remediation | `2b9e551f364aebdd9942f170b769554f845762cdd1761063cf917b951f7042ad` |
| Locked rules | `RESP-SEMANTIC-REVIEW`, `NAME-GENERIC-TOKEN`, `NAME-EXPORT-AGREEMENT` |
| Responsibility after change | Single database-connection lifecycle coordinator; key, filename, inspection, lock, demotion and deletion helpers remain extracted |
| NCLOC | 355 |

`SqlcipherAdapter.ts` and `SqliteCipherDispatcher.ts` were not edited.

### REV-607 — Native verification

Authorized native SQLCipher verification was attempted on the attached Android environment. JavaScript hardening tests are not native encryption evidence. See Native verification below.

### REV-608 — Key-index crash consistency

v2 key creation now registers the index name before writing key material. A crash after the index write cannot hide a later key. A valid stored key repairs a missing index entry. Full wipe unions the index with registry-derived key names and deletes encryption bindings.

Index and key mutations remain serialized by `withClinicSqliteKeyLock`. Concurrent first-time creation stores one key.

### REV-609 — Invalid key handling

| Stored state | Behavior |
| --- | --- |
| Missing key | Returns null. A new key is created only when artifacts are confirmed absent |
| Malformed key | Throws. Stored material is left unchanged |
| SecureStore access failure | Throws. Not treated as a missing key |
| Valid key | Returned; missing index entries are repaired |

New key material is generated only when the database and key lifecycle establish that creation is safe.

## Lifecycle synchronization boundaries

One operator store key owns one lifecycle lock. Callers that already hold the lease pass it through open, close, inspection, deletion and key retrieval. Recovery flush acquires the same lock before unlinking files or destroying a key.

Pending-work inspection for clinic removal happens inside that lock. A missing handle is not treated as a clean store. After inspection, the store cannot be reopened or modified until destructive file and key operations finish or fail closed.

Logout still seals clinical access immediately and retains keys. Same-operator re-login during an in-flight open or delete is discarded or serialized by the lock plus session-generation checks.

## Crash-recovery guarantees

- Interrupted key creation cannot leave an undiscoverable v2 key.
- Interrupted index updates are repaired on the next valid key read.
- Interrupted file deletion retains the operator key until artifacts are confirmed gone.
- Deferred recovery cannot destroy a newer database incarnation.
- Full wipe destroys operator keys and the v1 key only after applicable artifacts are confirmed absent. If absence cannot be confirmed, keys are retained and wipe fails closed.
- Malformed encryption metadata, key material or pending-delete records fail closed.

## Verification

Automated JavaScript / TypeScript checks:

| Command | Outcome |
| --- | --- |
| `npm run typecheck` | Passed |
| `npm run lint:ci` | Passed. `eslint: 0 errors, 0 warnings, 4 suppressed` |
| `npm run test:hardening` | Passed, 52 suites, including `sqliteKeyFormat`, `sqliteHeader`, `operatorSqliteKeyLifecycle`, `operatorSqliteLifecycleRemediation`, `operatorDatabaseLifecycle`, `operatorSessionIsolation`, `providerLogout`, `providerSessionRestore`, `phase5SessionIsolation`, `finalAcceptanceHardening` and `scopedRequestRetry` |
| `npm run i18n:check` | Passed |
| `npm run check:baseline-integrity` | Passed |
| `npm run test:validation` | Passed, 69 tests |
| `npm run check:architecture` | Failed at policy load: `ClinicDatabaseManager.ts` contentSha256 lock requires maintainer reassessment. Expected `dee869430eb59d66b2cc4591869a32126a0adda82122a7ca46fde9bfcf3bb14e`, actual `2b9e551f364aebdd9942f170b769554f845762cdd1761063cf917b951f7042ad` |
| `npm run check:naming` | Failed for the same hash lock |
| `npm run check:responsibilities` | Failed for the same hash lock |
| `npm run check` | Exit 1. `typecheck`, `lint:ci`, `check:baseline-integrity`, `test:validation` (69 tests, 69 pass), `test:hardening` (52 suites) and `i18n:check` passed. `check:architecture`, `check:naming` and `check:responsibilities` failed at policy load because of the `ClinicDatabaseManager.ts` contentSha256 lock |

Hardening coverage added or extended for this remediation:

- Explicit v2 binding on new databases
- v2 file with a missing key does not fall back to v1
- Unknown encryption provenance fails closed
- Known legacy v1 classification without creating a v2 key
- Malformed stored keys are not replaced
- SecureStore read failure is not treated as a missing key
- Unreadable headers fail closed
- Leftover sidecars are not treated as confirmed absence
- Concurrent key creation
- Missing index registration repair
- Failed sidecar/file removal retains the key
- Recreate versus deferred deletion, including overlap
- Malformed pending key-deletion records fail closed
- Logout during key retrieval
- Open versus delete
- Same-operator re-login during lifecycle operations
- Lifecycle lock blocks key retrieval until the holder releases

The JavaScript tests use SecureStore stubs, a bound fake opener and a bound artifact probe. They do not open native WatermelonDB or SQLCipher.

## Native verification

Android:

- Device: `SM-S918B`, wireless ADB serial `adb-R5CW525RBPK-Y9kQOw._adb-tls-connect._tcp`
- Installed package: `com.gabielchabab.Dentrooper360` version `1.0.0` (`versionCode` 1, last update `2026-12-31 13:36:16`, `DEBUGGABLE`)
- Reconnect to the previously recorded endpoint `192.168.1.5:37463` was refused
- App sandbox listing showed `watermelon.db`, `watermelon.db-wal` and `watermelon.db-shm`. No `clinic_<customer>_<operator>` files were present
- The 16-byte header of `watermelon.db` is not the plaintext SQLite magic. That observation is limited to the legacy file currently on the device
- Raw encryption keys were not inspected or logged
- The installed development client was not rebuilt with this uncommitted remediation
- Metro was not serving this workspace onto the device
- The live device database was not reset
- No two-operator login, wrong-key open, missing-key open, logout seal, operator switch, pending-work restart or authorized file/key deletion journey was executed

iOS:

- `xcrun` and `idevice_id` are unavailable on this Windows host
- No iOS SQLCipher journey was executed

Prepared native checks that remain outstanding, using synthetic records only:

1. Independent operator keys for two operators
2. Encrypted operator files whose headers are not plaintext SQLite
3. Incorrect-key rejection
4. Missing-key failure that leaves the file in place
5. Logout and operator-switch isolation
6. Pending-work recovery after restart
7. Safe file and key deletion after confirmed artifact absence
8. Legacy v1 compatibility without silent rekey

## Remaining risks and verification requirements

- Native Android and iOS confirmation of the REV-607 journeys
- `ClinicDatabaseManager.ts` hash-lock reassessment is outstanding
- Key rotation is unimplemented pending native rekey support
- Authorized legacy v1 migration remains unresolved
- Pre-remediation v2 files that lost both key and index may be classified as v1 if a v1 key remains; open then fails closed
- JavaScript cannot guarantee zeroization of key strings after use
- Legacy clinic-wide databases remain inaccessible and preserved
- Clinical Core apply remains disabled
- Phase 1 requires a dedicated completion review before Phase 2

## Documentation updated

- `implementation/core-business-rules/phases/phase-01/P1-06.md`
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
- `mobile-app/docs/validation.md`
- `mobile-app/src/core/security/MODULE.md`

## Compatibility and risks

- New operator databases receive a v2 key and a persisted v2 encryption binding.
- Known legacy v1 operator files continue to open with `clinic.sqliteKey.v1`.
- A v2 store with a missing or invalid key does not fall back to the device-wide v1 key.
- Clinic removal and full wipe retain keys until database artifacts are confirmed gone.
- `ClinicDatabaseManager.ts` hash-lock reassessment is outstanding.
