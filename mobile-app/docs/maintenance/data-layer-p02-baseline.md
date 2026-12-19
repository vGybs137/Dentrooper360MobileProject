# Data-layer P02 characterization baseline

| Field | Value |
|---|---|
| Date | 2026-12-19 |
| Branch | `refactor/mobile-data-layer` |
| Worktree | `D:\Dentrooper360MobileProject-data-layer` |
| Prior commit | `83f4f23` P01 documentation |
| Calendar branch | Left checked out at `D:\Dentrooper360MobileProject` on `feature/calendar-reconstruction`. Not modified by this work. |
| Scope | P02 characterization tests and hardening registration. Duplicate, appointment-create, delete-balance, and 401 retry rules were not changed. |

The hardening runner executes colocated `*.test.ts` files with `tsx`. Those scripts cannot import React Native. Pure matchers and predicates were extracted so the tests can run without changing the current rules.

## Commands

| Command | Result |
|---|---|
| `npm run typecheck` | Passed. Exit code 0. |
| `npm run test:hardening` | Passed. Exit code 0. Printed `hardening: all mobile unit tests passed`. Includes the new characterization tests and `offlineHelpers.test.ts`. `clinicalPull.test.ts` logged the expected photo-timeout `ApiError`. |
| `npm run i18n:check` | Passed. Exit code 0. Printed `i18n:check passed — fr/ar cover all 12 en namespaces`. |
| `npm run lint:ci` | Failed. Exit code 1. Same pre-existing ISSUE-031 mismatch as P01: `eslint: 134 errors, 72 warnings, 6 suppressed`. Added identities remain `ThemedText.tsx` `react-hooks/rules-of-hooks` and `ClinicSessionProvider.tsx` `react-hooks/exhaustive-deps`. Baseline was not rewritten. |
| `npx --yes tsx --tsconfig tsconfig.json src/helpers/api/httpClientUnauthorizedRetry.test.ts` | Failed as intended against current helpers. Login does not set `skipAuth`. Retry still rebinds to the live clinic token. This file is not in the hardening runner until P03 makes the specs pass. |

Android export, iOS/native runtime, and device checks were not run.

## Tests added

- `src/helpers/patients/patientDuplicate.test.ts` — current name/phone identity matching
- `src/helpers/schedule/createAppointment.test.ts` — create field application, status `New`, description trim
- `src/helpers/patients/deletePatient.test.ts` — outstanding balance is only `balance > 0`
- `src/helpers/api/httpClientInterceptors.test.ts` — current 401 retry gate and live-token rebind
- `src/helpers/sync/offlineHelpers.test.ts` — registered in `scripts/run-hardening-tests.mts`
- `src/helpers/api/httpClientUnauthorizedRetry.test.ts` — desired login 401 and stale-retry specs; expected to fail until P03

## Not done in P02

Login 401 recycle, stale retry rebinding, and the other confirmed correctness fixes remain for later phases. P02 changes are uncommitted. No push.
