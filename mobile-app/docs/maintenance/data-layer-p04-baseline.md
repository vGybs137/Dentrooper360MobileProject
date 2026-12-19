# Data-layer P04 clinic execution context baseline

| Field | Value |
|---|---|
| Date | 2026-12-19 |
| Branch | `refactor/mobile-data-layer` |
| Worktree | `D:\Dentrooper360MobileProject-data-layer` |
| Prior commit | `a1f0ce1` P03 errors and HTTP |
| Other worktree | `D:\Dentrooper360MobileProject` was observed on `main` at `19c5228`. This work did not modify that worktree. `feature/calendar-reconstruction` remains a separate branch. |
| Scope | P04 clinic execution context capture and assert on current clinical writes. Command extraction, `database/access/` modules, and patient-delete balance inside the writer remain later phases. |

Expo SDK 57 documentation at `https://docs.expo.dev/versions/v57.0.0/` was read before this phase. Installed `expo` is `57.0.15`.

## Behavior

- `captureClinicExecutionContext` snapshots `{ customerId, userId, providerId, database, sessionEpoch }` from the live auth store and the active clinic database. Capture fails with `ClinicContextChangedError` when the clinic, user, logout flag, database, or manager customer id is not current.
- `assertClinicExecutionContext` fails the same way if logout is in progress, the session epoch changed, the clinic or user changed, or the active database instance changed. Clinic ids compare with `sameCustomerId`.
- Patient form submit, appointment form submit, month quick-add, `deletePatientAndRelated`, `findDuplicatePatient`, and appointment details delete use the captured database instead of a later live `requireActive()` or `useDatabase()` write. In-flight asserts run after async loads and around the writer.
- Empty-phone duplicate checks still return `null` before capture. Patient-delete balance remains outside the writer. Photo apply remains sync-specific. Passing captured `customerId` into `requestSync` remains P10.
- `ClinicContextChangedError` keeps the English P03 message because the error class cannot import i18n in hardening tests.

## Commands

| Command | Result |
|---|---|
| `npm run typecheck` | Passed. Exit code 0. |
| `npm run test:hardening` | Passed. Exit code 0. Printed `hardening: all mobile unit tests passed`. Includes `clinicExecutionContextMatch`. `clinicalPull.test.ts` logged the expected photo-timeout `ApiError`. |
| `npm run i18n:check` | Passed. Exit code 0. Printed `i18n:check passed — fr/ar cover all 12 en namespaces`. |
| `npm run lint:ci` | Failed. Exit code 1. After removing the obsolete `useAddAppointmentForm.ts` missing-`database` warning from the baseline, the remaining mismatch is the pre-existing ISSUE-031 pair: `ThemedText.tsx` `react-hooks/rules-of-hooks` and `ClinicSessionProvider.tsx` `react-hooks/exhaustive-deps`. Printed `eslint: 134 errors, 71 warnings, 6 suppressed`. The rest of the baseline was not rewritten. |

Android export, iOS/native runtime, and device checks were not run.

Hardening tests cannot import React Native, so switch/logout coverage is the pure matcher in `src/session/clinicExecutionContextMatch.test.ts`. The live capture/assert helpers are exercised by typecheck and by the write owners above.

## Documentation updated

- `docs/engineering/data-operations.md` — P04 capture on current clinical writes and the session context owner
- `eslint-baseline.json` — removed the obsolete appointment-form missing-`database` warning after that hook stopped closing over `useDatabase()`

## Not done in P04

`database/access/` modules, command extraction, patient-delete balance inside the writer, sync follow-up, and `observeWithColumns` remain later phases. P04 changes are uncommitted. No push.
