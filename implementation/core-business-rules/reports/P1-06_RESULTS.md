# P1-06 results — Operator-scoped database encryption and key management

| Field | Value |
| --- | --- |
| Date | 2026-12-31 |
| Branch | `feature/core-business-rules-integration` |
| Starting commit | `b38f3d70` |
| Task | [P1-06](../phases/phase-01/P1-06.md) |
| Mapping | [CORE_TO_MOBILE_MAPPING.md](../CORE_TO_MOBILE_MAPPING.md) |
| Status | Implemented — Unverified |
| Next action | Phase 1 completion review. Do not start Phase 2. |

## Scope

Mobile operator-scoped SQLCipher key generation, storage, authorization and lifecycle, plus REV-509 through REV-513 database lifecycle corrections and the final REV-508 architecture reassessment. Existing SQLCipher, `cipher_version` checks, backup exclusion, iOS file protection and SecureStore `WHEN_UNLOCKED_THIS_DEVICE_ONLY` protections are preserved. No new cryptographic library or storage technology was introduced.

Out of scope and not started: Core operator ingestion, role-permission evaluation, branch switching, 24-hour offline authorization expiry, rejected-draft workflows, authoritative Core apply, unrelated UI redesign and authentication refactoring. Clinical Core apply remains disabled (`CoreSync:ClinicalApplyEnabled` default `false`). No Core SQL was executed. No local database was reset. No WatermelonDB schema migration was applied. Protected `architecture-policy.json` hashes were not updated.

P1-01 through P1-05 source-code approval does not complete outstanding SQL Server or native mobile verification.

## Encryption architecture

Native iOS and Android continue to open WatermelonDB files through the existing `SqliteCipherDispatcher` and expo-sqlite SQLCipher path. The dispatcher still requires `PRAGMA cipher_version`, applies a raw 32-byte key, and never opens plaintext SQLite when encryption or key retrieval fails. Web SQLite remains plaintext and is not a production target.

Each live open now:

1. Captures the authenticated customer/operator/session-generation scope.
2. Verifies the registry filename against `clinic_<customer>_<operator>`.
3. Reads the file header.
4. Retrieves or creates key material only for that verified identity and live session.
5. Applies the key through the existing native SQLCipher dispatcher.

Pending clinical writes remain inside the encrypted operator file. Rejected drafts are still in-memory and remain P7-08.

## Key generation and storage

New operator databases receive an independently generated 256-bit key from the existing `expo-crypto` `getRandomBytesAsync(32)` CSPRNG. Keys are stored as lowercase 64-character hex in SecureStore with `WHEN_UNLOCKED_THIS_DEVICE_ONLY`.

Preferred SecureStore name:

`clinic.sqliteKey.v2.<canonicalCustomerId>.<canonicalOperatorId>`

Canonical customer identifiers are lowercased GUIDs. Canonical operator identifiers must be UUIDs. Names that contain `.` in an identifier are rejected so the dotted SecureStore layout stays collision-safe. Keys are never derived from usernames, passwords, customer IDs or operator IDs.

Because SecureStore cannot list keys, a device-only index `clinic.sqliteKey.v2.index` records v2 key names for full-wipe recovery. Concurrent first-time creation is serialized by `withClinicSqliteKeyLock`.

The legacy device-wide key remains `clinic.sqliteKey.v1`. New operator files do not create that key.

## Key access boundaries

`prepareClinicSqliteKey` authorizes retrieval only when:

- the captured scope still matches the live authenticated customer, operator, `sessionEpoch`, provider `generation` and request `scopeKey`;
- the requested filename equals the deterministic name derived from that canonical identity;
- logout is not in progress.

A stale generation cannot obtain another operator's key or a newly authenticated session's key. Key material is not written to logs, telemetry, application state, error messages or diagnostic tools. Error paths name the failure class only.

JavaScript cannot guarantee immediate wiping of the hex string after SQLCipher has consumed it. The dispatcher retains the key for the open connection lifetime, which is required by the existing native integration. Logout seals the Watermelon handle and withholds further key retrieval; it does not claim that the previous string is zeroed in the JS heap.

## Database and key lifecycle

| Event | Database files | Operator v2 key | Legacy v1 key |
| --- | --- | --- | --- |
| First open of a missing operator file | Created encrypted with the new v2 key | Created if absent | Unchanged |
| Logout or session expiry | Sealed and left on disk | Retained | Retained |
| Operator switch | Previous operator file sealed | Retained | Retained |
| Warm-budget demotion of a synced store | File may be removed after revalidated close | Retained | Retained |
| Clinic removal of the current operator store | Deleted only after pending-work evidence | Destroyed only after files are confirmed gone | Retained |
| Full support wipe | All known clinic files removed | All v2 keys destroyed | Destroyed |

Logout and operator switching preserve the original operator's encrypted pending work. Keys are not destroyed merely because an operator logs out or a session expires.

Clinic removal never treats a missing handle as proof of a clean store. Pending-work status is established by inspecting the open handle or by opening the live operator store. If that evidence cannot be obtained, removal fails closed. File deletion and v2 key destruction are coordinated: if unlink fails, the key stays and a pending key-delete record is queued. Cold-start flush retries file deletion and destroys the v2 key only after the encrypted header is gone and the registry no longer owns the filename.

The only usable key is never destroyed while protected pending data must be retained.

## Legacy compatibility strategy

Existing P1-05 operator files may still be encrypted with `clinic.sqliteKey.v1`.

- If a v2 key exists, that key is used.
- If no v2 key exists and the file is already encrypted, the stored v1 key is used.
- A missing v2 key on an existing encrypted file does **not** create a replacement v2 key.
- If neither key is available, open fails closed and the file is left in place.
- Existing encrypted files are not silently rekeyed, deleted, recreated or migrated.
- Existing plaintext operator files fail closed. The previous silent plaintext-to-SQLCipher upgrade is no longer applied on operator open.
- Legacy `watermelon` and `clinic_<customer>` files and the v1 key remain inaccessible and preserved until an explicitly authorized migration or cleanup exists.

A v1-encrypted file that later receives a v2 key would fail SQLCipher open with the wrong key. This task does not rekey those files.

## Rotation and recovery guarantees

The current native dispatcher has no `PRAGMA rekey` path. Safe rotation would require opening the existing encrypted file, applying a new key through SQLCipher, verifying the file, then replacing SecureStore material, with crash recovery if any step is interrupted. That cannot be done safely with the existing native integration in this task. Rotation is documented as follow-up work and was not implemented.

Recovery guarantees implemented now:

- Interrupted logout keeps the durable `auth.logoutPending.v1` marker and deferred revocation record.
- Interrupted clinic-file deletion keeps the operator key until files are gone.
- Missing, invalid or incorrect keys fail closed.
- Full wipe remains the authorized path that destroys every operator key and the v1 key.

## REV-509 through REV-513

### REV-509 — Conditional stale-session cleanup

`setActive` now calls `sealCapturedActiveAccess` with the captured scope. A stale activation, open or close can seal or drop only the handle that still belongs to that exact captured session. A newer session's published database is left intact. `closeOpenHandle` clears the active publication only when the closed handle still matches the live active scope.

### REV-510 — Safe database removal

Clinic removal requires trustworthy unsynced-change evidence. A missing handle causes an inspection open of the live operator store. If pending-work status cannot be established, removal fails closed. After a successful clean inspection, files are unlinked and the operator v2 key is destroyed only when the encrypted file is gone.

### REV-511 — Demotion concurrency

Demotion captures the full customer/operator/session-generation scope and revalidates it after every asynchronous boundary, including sync idle, registry lookup, unsynced inspection, drain, close and file removal. Close, file removal and any later key action are refused if the live session changed or the store became active again. Keys are retained after demotion.

### REV-512 — Logout barrier

`completeProviderLogout` now establishes an immediate in-memory clinical-access barrier before hydration, vault reads or network work: provider logout begins, the active database handle is sealed, and synchronization plus token refresh stop. The durable logout marker is written immediately after that barrier. Deferred revocation crash recovery is preserved. Network revocation still happens after clinical access is sealed.

### REV-513 — Filename integrity

Registry rows, opens, key retrieval, demotion and deletion verify the physical filename against `clinicDbNameForOperator(canonicalCustomer, canonicalOperator)`. Empty, legacy, malformed and mismatched names are rejected. Encryption keys and database files are bound to that same verified identity.

## REV-508 architecture reassessment

`ClinicDatabaseManager.ts` remains the process-wide connection lifecycle coordinator. The class is still unexported; callers use the `clinicDatabaseManager` singleton. Naming exceptions `NAME-GENERIC-TOKEN` and `NAME-EXPORT-AGREEMENT` remain justified.

P1-06 kept the manager as the coordinator and extracted independently meaningful operations:

| File | Responsibility |
| --- | --- |
| `assertOperatorClinicDbName.ts` | Bind a registry or open request to the deterministic operator filename |
| `inspectOperatorClinicUnsyncedChanges.ts` | Establish pending-work status without treating a missing handle as clean |
| `openOperatorClinicForInspection.ts` | Open the live operator store for pending-work inspection |
| `destroyClinicSqliteOperatorKeyAfterFilesGone.ts` | Destroy a v2 key only after encrypted files are gone |
| `sqlcipher/prepareClinicSqliteKey.ts` | Authorize and retrieve the verified operator key |
| `sqlcipher/clinicSqliteOperatorKeyName.ts` | Collision-safe v2 SecureStore name |

`ClinicDatabaseManager.ts` NCLOC is 391, at the recorded ceiling of 392 and below the hard ceiling of 400.

Protected hashes were not regenerated. Maintainer approval is required before updating `architecture-policy.json`.

Evidence for that review:

| Field | Value |
| --- | --- |
| Locked path | `src/core/database/ClinicDatabaseManager.ts` |
| Expected hash | `dee869430eb59d66b2cc4591869a32126a0adda82122a7ca46fde9bfcf3bb14e` |
| Actual hash after P1-06 | `bc6e1122df83d4bc8a8249db269595597a302f148b608dbfc9a7b0f1706cc38c` |
| Locked rules | `RESP-SEMANTIC-REVIEW`, `NAME-GENERIC-TOKEN`, `NAME-EXPORT-AGREEMENT` |
| Responsibility after change | Single database-connection lifecycle coordinator; key, filename, inspection and deletion helpers remain extracted |
| NCLOC | 391 |

`SqlcipherAdapter.ts` and `SqliteCipherDispatcher.ts` were not edited.

## Verification

Automated JavaScript / TypeScript checks:

| Command | Outcome |
| --- | --- |
| `npm run typecheck` | Passed |
| `npm run lint:ci` | Passed. `eslint: 0 errors, 0 warnings, 4 suppressed` |
| `npm run test:hardening` | Passed, 51 suites, including `sqliteKeyFormat`, `sqliteHeader`, `operatorSqliteKeyLifecycle`, `operatorDatabaseLifecycle`, `operatorSessionIsolation`, `providerLogout`, `providerSessionRestore`, `phase5SessionIsolation`, `finalAcceptanceHardening` and `scopedRequestRetry` |
| `npm run i18n:check` | Passed |
| `npm run check:baseline-integrity` | Passed |
| `npm run test:validation` | Passed, 69 tests |
| `npm run check:architecture` | Failed at policy load: `ClinicDatabaseManager.ts` contentSha256 lock requires maintainer reassessment. Expected `dee869430eb59d66b2cc4591869a32126a0adda82122a7ca46fde9bfcf3bb14e`, actual `bc6e1122df83d4bc8a8249db269595597a302f148b608dbfc9a7b0f1706cc38c` |
| `npm run check:naming` | Failed for the same hash lock |
| `npm run check:responsibilities` | Failed for the same hash lock |
| `npm run check` | Exit 1. `typecheck`, `lint:ci`, `check:baseline-integrity`, `test:validation` (69 tests, 69 pass), `test:hardening` (51 suites) and `i18n:check` passed. `check:architecture`, `check:naming` and `check:responsibilities` failed at policy load because of the `ClinicDatabaseManager.ts` contentSha256 lock |

Hardening coverage added or extended:

- Independent keys for two operators within one customer
- Independent keys for the same operator identifier across different customers
- Concurrent first-time key creation
- Stable key retrieval after logout and re-login
- Missing-key behavior for an existing encrypted database
- No plaintext fallback
- Filename and key-scope mismatch
- Stale session key retrieval
- Key preservation while pending work exists
- Safe database and key destruction
- Interrupted deletion and key lifecycle recovery
- Legacy device-wide key compatibility without creating a v2 replacement
- REV-509 through REV-513 regression scenarios
- Existing authentication, pairing, logout and synchronization isolation suites

The JavaScript tests use SecureStore stubs, a bound fake opener and a bound file-header probe. They do not open native WatermelonDB or SQLCipher. Wrong-key rejection on a real encrypted file remains a native SQLCipher check: the dispatcher applies the retrieved key and fails closed if SQLCipher cannot decrypt. Mocked JavaScript database tests are not evidence of native encryption.

## Native verification limitations

`adb devices` listed no attached device. A reconnect to the previously recorded wireless endpoint `192.168.1.5:37463` timed out. Native SQLCipher verification of operator-scoped keys, wrong-key rejection, logout sealing and restart recovery was therefore not performed on Android in this task. iOS tools (`xcrun`, `idevice_id`) are unavailable on this Windows host. JavaScript tests are not a substitute for native SQLCipher verification.

## Remaining risks and verification requirements

- Native Android and iOS confirmation that each operator file opens only with its authorized key, rejects a wrong key, and remains sealed after logout.
- Native confirmation that existing P1-05 v1-encrypted operator files still open with the retained v1 key and are not rekeyed.
- `ClinicDatabaseManager.ts` hash-lock reassessment is outstanding.
- Key rotation is not implemented.
- JavaScript cannot guarantee zeroization of key strings after use.
- Legacy clinic-wide databases remain inaccessible and preserved.
- Clinical Core apply remains disabled.
- Phase 1 requires a dedicated completion review before Phase 2.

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
- `mobile-app/docs/state-management.md`
- `mobile-app/docs/validation.md`
- `mobile-app/src/core/security/MODULE.md`

## Compatibility and risks

- New operator databases use `clinic.sqliteKey.v2.<customer>.<operator>`.
- Existing P1-05 operator files continue to open with `clinic.sqliteKey.v1` when no v2 key is stored.
- Missing keys no longer delete the encrypted file or create a replacement key.
- Clinic removal destroys only the current operator v2 key after files are gone. The v1 key stays until a full wipe so remaining P1-05 and legacy files keep their original key material.
- `ClinicDatabaseManager.ts` hash-lock reassessment is outstanding.
