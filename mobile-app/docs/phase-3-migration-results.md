# Phase 3 migration results

> **Historical migration record (archived after Phase 8 completion).** Active architecture and validation policies live in [architecture.md](architecture.md) and [validation.md](validation.md); paths below reflect the repository state at the close of Phase 3.

Status: core infrastructure relocated. Phase 4 results are in [phase-4-migration-results.md](phase-4-migration-results.md).

Starting commit: `4019644` (`docs(mobile): record phase 2 migration results`).

Phase 3 moved API, database, security, session, and synchronization infrastructure into `src/core/`. Schema, migrations, database filenames, storage keys, credential formats, encryption, sync protocol, API contracts, persisted formats, and routes were not changed. No dependency was added.

## Approved core graph (decision D2)

| Module | May import |
|---|---|
| `core/api` | shared |
| `core/security` | `core/api`, shared |
| `core/database` | `core/security`, shared |
| `core/sync` | `core/api`, `core/database`, `core/security`, shared |
| `core/session` | `core/api`, `core/database`, `core/security`, `core/sync`, shared |

`architecture-policy.json` `coreAllowlist` records this graph. The analyzer treats an all-empty allowlist as an unapproved graph; once any entry exists, every core-to-core edge outside the allowlist is a finding.

## Relocated roots

| Previous location | Current location | Public entry |
|---|---|---|
| `src/api/httpClient.ts`, `src/api/index.ts`, `src/helpers/api/`, `src/constants/api.ts`, `src/constants/apiBaseUrl.ts`, `src/types/api/` | `src/core/api/` | `src/core/api/index.ts` |
| `src/database/` (except `synchronize.ts`, `assertClinicSyncBinding.ts`), `src/hooks/data/` | `src/core/database/`, `src/core/database/query/` | `src/core/database/index.ts` |
| `src/security/` (except `biometricLogin.ts`, `tokenRecycle.ts`), `src/session/deviceLogoutCore.ts`, `src/helpers/auth/sessionLock.ts`, `src/helpers/auth/deviceId.ts`, `src/stores/authStore.ts`, `src/stores/appLockStore.ts`, `src/constants/auth.ts`, `src/types/auth/authSession.ts`, `authUser.ts` | `src/core/security/` | `src/core/security/index.ts` |
| `src/api/functions/auth.ts`, `src/session/` (except `deviceLogoutCore.ts`), `src/helpers/auth/` (remaining), `src/services/tokenRefresh*.ts`, `src/security/biometric/biometricLogin.ts`, `src/security/session/tokenRecycle.ts`, `src/hooks/auth/useTokenRefresh.ts`, `src/stores/clinicSwitchStore.ts`, remaining `src/types/auth/` | `src/core/session/` | `src/core/session/index.ts` |
| `src/api/functions/sync.ts`, `src/database/synchronize.ts`, `src/database/assertClinicSyncBinding.ts`, `src/helpers/sync/`, `src/hooks/sync/`, `src/hooks/auth/useStartupSync.ts`, `src/services/connectivitySync.ts`, `periodicSync.ts`, `src/stores/syncStatusStore.ts`, `src/constants/sync.ts`, `src/types/sync/` | `src/core/sync/` | `src/core/sync/index.ts` |
| `src/security/MODULE.md` | `src/core/security/MODULE.md` | — |

The file-level register is the `pathMappings` block of `architecture-baseline.json` (139 source files; `MODULE.md` is the 140th move). `src/session/clearUserRuntimeState.ts` maps to `src/bootstrap/sessionUiTeardown.ts`, which now holds its UI-store teardown.

## Boundary corrections

Reverse edges were removed by injection from `src/bootstrap/bindCoreServices.ts`, called once at module scope in `src/app/_layout.tsx`:

| Removed edge | Replacement |
|---|---|
| `core/api` → auth store and token recycle | `apiAuthBinding` supplies the access token and refresh. Unbound use throws. |
| `core/database` → `core/sync` (outbox drain before demotion) | `clinicDatabaseManager.drainBeforeDemote`. When unbound, a clinic with unsynced rows stays warm. |
| `core/session` → feature stores, calendar store, query prefetch | `sessionUiBinding` bound to `src/bootstrap/sessionUiTeardown.ts`. Teardown order is unchanged. |
| `core/session` token refresh service ↔ session refresh cycle | `startTokenRefreshService(refresh)` receives the refresh function. |
| `core/session/api/auth.ts` `login()` ↔ token recycle cycle | The pre-login session restore moved to `useLoginMutation`. |

Dev-only HTTP log summarization now uses a `summarizeLogBody` request flag set on the pull and push calls instead of matching sync URLs inside `core/api`. The same two requests are summarized; all other bodies remain redacted.

`src/stores/calendarSelectionStore.ts` gained `resetToToday()` so the teardown no longer imports calendar helpers.

## Baseline handling

- `architecture-baseline.json`: 139 path mappings added. 83 stale findings moved to resolved history. Two findings were added with maintainer authorization:
  - `ARCH-LAYER|src/app/index.tsx|src/core/session/index.ts` (the route already imported session infrastructure before the move).
  - `ARCH-SELF-BARREL|src/bootstrap/sessionUiTeardown.ts|src/stores/index.ts`.
- `architecture-owner-map.json`: moved files removed from legacy owners.
- `eslint-baseline.json`: 23 file paths remapped. No entries added.
- No baseline was regenerated.

## Verification

Commands were run from `mobile-app/` on the uncommitted working tree.

| Command | Result |
|---|---|
| `npm run typecheck` | Passed |
| `npm run check:architecture` | Passed: 955 current / 955 accepted / 0 new / 0 stale |
| `npm run check:naming` | Passed: 63/63 accepted |
| `npm run check:responsibilities` | Passed: 442/442 accepted |
| `npm run check:baseline-integrity` | Failed with 2 findings, both `unauthorized-violation-addition` for the two authorized entries above. The check compares against HEAD and has no authorization input; it passes once those entries are committed. |
| `npm run test:validation` | Passed: 30/30 |
| `npm run test:hardening` | Passed |
| `npm run i18n:check` | Passed |
| `npm run lint:ci` | Failed: `eslint: 134 errors, 70 warnings, 6 suppressed`, identical to Phase 2. No relocated core path reports a new diagnostic. |
| Native iOS/Android smoke | Not run. No device was attached. |
| GitHub Actions | Not verified in this workspace. |

## Deferred

- ISSUE-049: route-infrastructure patterns still name pre-Phase 3 aliases.
- ISSUE-050: four core files call localization `t()` directly.
- The pre-existing `lint:ci` failure.
- Older known-issue entries cite pre-Phase 3 paths; the path mappings above resolve them.
