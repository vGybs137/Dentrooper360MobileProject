# Data-layer Phase 0 / P01 baseline

| Field | Value |
|---|---|
| Date | 2026-12-19 |
| Branch | `refactor/mobile-data-layer` |
| Worktree | `D:\Dentrooper360MobileProject-data-layer` |
| Base | local `main` at `19c522804d5554a3f18cd97ba2708975675dddb5` |
| Calendar branch | Left checked out at `D:\Dentrooper360MobileProject` on `feature/calendar-reconstruction`. Not modified by this work. |
| Scope | P01 baseline and documentation only. No application source changes. |

Expo SDK 57 documentation at `https://docs.expo.dev/versions/v57.0.0/` was read before documentation edits. Installed `expo` is `57.0.15`. Node `v24.22.1`, npm `11.19.1`.

`npm ci` in the new worktree stalled and was stopped. Dependencies were copied from the existing `main`/`calendar` install because `mobile-app/package.json` and `package-lock.json` match `main`. Native `.gradle` lock files were skipped. This did not change the lockfile.

## Commands

| Command | Result |
|---|---|
| `npm run typecheck` | Passed. Exit code 0. |
| `npm run test:hardening` | Passed. Exit code 0. Printed `hardening: all mobile unit tests passed`. `clinicalPull.test.ts` logged the expected photo-timeout `ApiError`. |
| `npm run i18n:check` | Passed. Exit code 0. Printed `i18n:check passed — fr/ar cover all 12 en namespaces`. |
| `npm run lint:ci` | Failed. Exit code 1. Pre-existing baseline mismatch (ISSUE-031). Printed `eslint: 134 errors, 72 warnings, 6 suppressed` and `Lint diagnostics do not match eslint-baseline.json.` Added identities: `src/components/ui/ThemedText.tsx` `react-hooks/rules-of-hooks`; `src/providers/ClinicSessionProvider.tsx` `react-hooks/exhaustive-deps`. Baseline was not rewritten. |

Android export, iOS/native runtime, and device checks were not run. P01 is documentation and command baseline only.

## Documentation written

- `docs/engineering/architecture.md` — data-layer ownership addendum
- `docs/engineering/project-structure.md` — `database/access/` placement, still no `features/`
- `docs/engineering/data-operations.md` — current owners on `main`

## Not done in P01

No source refactor, no commit, no push. Later phases start at P02 after this baseline.
