# Data-layer P03 errors and HTTP baseline

| Field | Value |
|---|---|
| Date | 2026-12-19 |
| Branch | `refactor/mobile-data-layer` |
| Worktree | `D:\Dentrooper360MobileProject-data-layer` |
| Prior commit | `60484b5` P02 characterization tests |
| Calendar branch | Left checked out at `D:\Dentrooper360MobileProject` on `feature/calendar-reconstruction`. Not modified by this work. |
| Scope | P03 errors, HTTP interceptors, login 401 skip, session-bound 401 retry, refresh mutex, DEV redaction, auth transport split, mutation retry default. |

Expo SDK 57 documentation at `https://docs.expo.dev/versions/v57.0.0/` was read before this phase. Installed `expo` is `57.0.15`.

## Behavior

- Login and pair HTTP POSTs use `skipAuth: true`, so a credential 401 does not recycle tokens.
- A 401 retry captures session epoch, customer id, and access token. After refresh, the retry continues only on the same session and clinic, using the live token of that session. A clinic or session change refuses the retry and does not attach the other clinic token.
- Active-session refresh, startup validation, and restore go through `recycleTokens`. Stored-clinic refresh and inactive-clinic token mint share `withSessionRefreshLock` and do not persist the active session.
- Auth HTTP stays in `src/api/functions/auth.ts`. Login, pair, and logout orchestration live in `src/session/`.
- React Query mutations default to `retry: false`.
- Development HTTP logs redact the expanded key set in `src/api/httpLogRedaction.ts`. ISSUE-042 remains deferred for unlisted fields and production logging.

## Commands

| Command | Result |
|---|---|
| `npm run typecheck` | Passed. Exit code 0. |
| `npm run test:hardening` | Passed. Exit code 0. Printed `hardening: all mobile unit tests passed`. Includes `unauthorizedRetry`, `httpClientUnauthorizedRetry`, `httpLogRedaction`, and `clinicContextChanged`. `clinicalPull.test.ts` logged the expected photo-timeout `ApiError`. |
| `npm run i18n:check` | Passed. Exit code 0. Printed `i18n:check passed — fr/ar cover all 12 en namespaces`. |
| `npm run lint:ci` | Failed. Exit code 1. After remapping the two interceptor `import/no-named-as-default-member` identities from `src/helpers/api/httpClientInterceptors.ts` to `src/api/interceptors.ts`, the remaining mismatch is the pre-existing ISSUE-031 pair: `ThemedText.tsx` `react-hooks/rules-of-hooks` and `ClinicSessionProvider.tsx` `react-hooks/exhaustive-deps`. Printed `eslint: 134 errors, 72 warnings, 6 suppressed`. The rest of the baseline was not rewritten. |

Android export, iOS/native runtime, and device checks were not run.

## Documentation updated

- `docs/engineering/data-operations.md` — HTTP and session owners after P03
- `docs/maintenance/known-issues.md` — ISSUE-042 location and remaining DEV redaction gap

## Not done in P03

Clinic execution context for clinical writes, `database/access/` modules, patient-delete balance inside the writer, sync follow-up, and `observeWithColumns` remain later phases.
