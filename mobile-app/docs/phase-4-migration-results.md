# Phase 4 migration results

> **Historical migration record (archived after Phase 8 completion).** Active architecture and validation policies live in [architecture.md](architecture.md) and [validation.md](validation.md); paths below reflect the repository state at the close of Phase 4.

Status: authentication, onboarding, clinics, and bootstrap relocated. Committed through `bf08d05`. Phase 5 results: `phase-5-migration-results.md`.

Starting commit: `d1877d3` (`docs(mobile): document phase 3 migration results`).

Phase 4 moved sign-in, pairing, and clinic membership UI into `src/features/authentication/`, `src/features/onboarding/`, and `src/features/clinics/`. App startup, root providers, lifecycle hooks, and app-shell components moved into `src/bootstrap/`. Route URLs, route groups, params, guards, the `qr-scanner` `transparentModal` presentation, store identities and keys, provider nesting, startup ordering, storage keys, credential formats, pairing protocol, API contracts, and translation keys were not changed. No dependency was added.

## Relocated roots

| Previous location | Current location | Public entry |
|---|---|---|
| `src/components/app/{AuthFlowSplashBridge,LoginForm,SplashIntroLayout}`, `src/hooks/auth/{useAuthLogoRestOffset,useAuthMotion,useLoginForm,useLoginMutation,useSplashIntro}`, `src/stores/authFlowStore.ts`, `src/types/auth/loginRequest.ts` | `src/features/authentication/` | `src/features/authentication/index.ts` |
| `src/helpers/auth/mergeClinicSwitcher*`, `src/hooks/auth/{useClinicsList,useRemoveClinicMutation,useSwitchClinicMutation}`, `src/types/auth/clinics.ts` | `src/features/clinics/` | `src/features/clinics/index.ts` |
| `src/components/app/{AddClinicAccountChooser,AuthBottomSheet,QrViewfinder}`, `src/helpers/auth/{pairPayload,parseValidatedQrPayload}*`, `src/hooks/auth/{usePairMutation,useQrScannerMotion}`, `src/types/auth/{pairRequest,pairResponse}.ts` | `src/features/onboarding/` | `src/features/onboarding/index.ts` |
| `src/components/app/{AppLockOverlay,AppTabs,AppTabs.web,AuthGate,ClinicSwitchOverlay,ConnectivitySnackbar,PrivacyShield,RouteErrorBoundary}`, `src/providers/`, `src/helpers/auth/nativeSplash.ts`, `src/helpers/sync/clearApplicationData.ts`, `src/hooks/auth/{useAppLockOnResume,useStartupSessionCheck}` | `src/bootstrap/` | `src/bootstrap/index.ts` |

`AddClinicAccountChooser` is now `ClinicSignInSelection` (`src/features/onboarding/components/ClinicSignInSelection.tsx`). The file-level register is the `pathMappings` block of `architecture-baseline.json` (45 moved files plus three route extractions).

## Thin routes

| Route | Now renders |
|---|---|
| `src/app/_layout.tsx` | `initializeApplication()` at module scope, `useAppLifecycle()`, `AppProviders` around the unchanged `Stack` |
| `src/app/index.tsx` | `StartupScreen` |
| `src/app/(auth)/login.tsx` | `LoginScreen onShown={hideNativeSplash}` |
| `src/app/(auth)/onboarding.tsx` | `OnboardingScreen onShown={hideNativeSplash}` |
| `src/app/(auth)/qr-scanner.tsx` | `QrScannerScreen` |

Routes no longer import core modules. `architecture-policy.json` `prohibitedRouteImportPatterns` now names `@/core/api`, `@/core/database`, `@/core/security`, and `@/core/session` (ISSUE-049).

## Startup extraction

The previous `src/app/index.tsx` is split under `src/bootstrap/startup/`:

| File | Responsibility |
|---|---|
| `resolveStartupStep.ts` | Pure decision: maps startup state to the next step. Covered by `resolveStartupStep.test.ts`. |
| `runStartupStep.ts` | Executes one step through injected actions, honoring cancellation. |
| `useStartupStoreState.ts` | Memoized store selectors. |
| `useStartupRecovery.ts` | Interrupted SQLite deletes, forced wipe, device logout, clinic removals, pairing reconcile. |
| `useSessionRestore.ts`, `restoreStartupSession.ts` | Session restore and offline fallback. |
| `useScheduleEntry.ts`, `prepareScheduleEntry.ts` | Schedule entry and appointment prefetch. |
| `useStartupNavigation.ts` | Runs the resolved step. |
| `useStartupController.ts` | Composes the hooks in the original effect order. |
| `StartupScreen.tsx`, `StartupRecoveryPrompt.tsx` | Splash and retry prompts. |

## Boundary corrections

| Removed edge | Replacement |
|---|---|
| `features/authentication` → bootstrap (forced wipe) and → appointments (schedule prefetch) | `loginWorkflowBinding` port, bound in `src/bootstrap/bindFeatureServices.ts` by `initializeApplication()`. Unbound use throws. |
| Bootstrap and features deep-importing core | Additive named exports in `src/core/{security,session,sync,database}/index.ts`. |
| Authentication flow state through `@/stores` | `authFlowStore` moved into the authentication feature; `src/stores/index.ts` no longer re-exports it. Store name and behavior unchanged. |

## Baseline handling

- `architecture-baseline.json`: 48 path mappings added. 108 stale entries (106 fingerprints) moved to resolved history. No violation added, no ceiling raised.
- `architecture-owner-map.json`: 45 moved files removed from legacy owners.
- `architecture-policy.json`: route import patterns updated (above). No allowlist changed.
- `eslint-baseline.json`: 10 entries relocated with path mappings; the two `_layout.tsx` `import/no-duplicates` entries and the `index.tsx` `void enterSchedule(true)` entry removed as resolved. The `index.tsx` `setPairingReconciled(false)` entry moved to `src/bootstrap/startup/useStartupRecovery.ts`. The maintainer approved this relocation; path mappings cannot express it because `src/app/index.tsx` maps to `prepareScheduleEntry.ts`.
- No baseline was regenerated. Module and file cycle fingerprints are identical to `d1877d3`.

## Verification

Commands were run from `mobile-app/` on the uncommitted working tree.

| Command | Result |
|---|---|
| `npm run typecheck` | Passed |
| `npm run check:architecture` | Passed: 856 current / 856 accepted / 0 new |
| `npm run check:naming` | Passed: 61 current / 61 accepted / 0 new |
| `npm run check:responsibilities` | Passed: 435 current / 0 new / 0 metric regressions |
| `npm run check:baseline-integrity` | Failed with 1 finding: `unauthorized-violation-addition` for the approved `useStartupRecovery.ts` ESLint relocation. The check has no authorization input. |
| `npm run test:validation` | Passed: 30/30 |
| `npm run test:hardening` | Passed, including `resolveStartupStep` |
| `npm run i18n:check` | Passed |
| `npm run lint:ci` | Failed: `eslint: 133 errors, 68 warnings, 6 suppressed`. The same 21 groups fail at `d1877d3` (ISSUE-031). Phase 4 adds none. |
| Native iOS/Android smoke | Not run. No device was attached. |

## Deferred

- Manual verification of cold start, pairing, login, biometric unlock, logout, clinic switch and removal, and offline entry on a device.
- `src/bootstrap/startup/prepareScheduleEntry.ts` still deep-imports the appointments prefetch; Phase 5 owns appointments.
- Baselined `core/session` edges into the moved feature files: `core/session/types/index.ts` → authentication `loginRequest`, clinics `clinics`, onboarding `pairRequest` and `pairResponse`; `core/session/auth.ts` → onboarding `pairPayload`. Removing them changes core contracts and is outside Phase 4.
- Remaining `@/stores` consumers outside Phase 4 scope.
- ISSUE-031 (pre-existing lint baseline mismatch) and ISSUE-050.
