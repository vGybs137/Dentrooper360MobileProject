# Mobile simplification report

| Field | Value |
| --- | --- |
| Document | Final simplification pass for `mobile-app` |
| Date | 2026-12-17 |
| Scope | `mobile-app` only. Root documentation, other projects, and audit registers were not edited. |
| Baseline | Accepted mobile structure at `3497d55bd159ac95921a51ee137f35d44e20ed5c`, with the closure review on `19c99eaa4e16c43e6b5ee2fbb89a9c909a02d155` as the comparison for typecheck, i18n, and lint. |
| Commit | None. This pass did not commit or push. |

Installed versions were left unchanged: `expo` 57.0.15, `expo-router` 57.0.15, `react-native` 0.86.2, TypeScript 6.0.3. This pass did not call new Expo APIs, change dependencies, or touch schema, migrations, routes, storage keys, or SQLCipher.

## Completed simplifications

Each removal was re-checked across `mobile-app` source, tests, scripts, and `package.json` before deletion. The only remaining mentions are historical text in the implementation plan, implementation report, and codebase assessment. Those records were left as the account of the earlier batches.

| Change | Why it is safe |
| --- | --- |
| Deleted `src/components/patients/PatientsListHeader.tsx` and its patients-barrel export. | The component wrapped `EntityListHeader` and had no importer. List screens use `EntityListScreen`, which renders `EntityListHeader` itself. |
| Deleted `src/components/payments/PaymentsListHeader.tsx` and its payments-barrel export. | Same shape. No importer outside the barrel export that was removed with the file. |
| Deleted `src/components/schedule/addAppointment/AppointmentInlineSelect.tsx` and the add-appointment barrel exports of `AppointmentInlineSelect`, `AppointmentInlineSelectOption`, `InlineSelectColorLeading`, and `InlineSelectSymbolLeading`. | The file only re-exported `InlineSelect`. Live steps import `InlineSelectColorLeading` and `InlineSelectSymbolLeading` from `@/components/ui`. The barrel's only runtime importer is `AddAppointmentSheet`. |
| Deleted `src/security/clinicSwitch/switchClinic.ts`. | It re-exported `session/switchClinic.ts` and had no importer. `@/security` already re-exports switch and removal from `session/`. `src/security/MODULE.md` no longer lists the alias file. |
| Removed the `WeekPagerHandle` alias from `types/schedule/pagerHandles.ts` and from the schedule and month-view barrels. | It was `MonthWeekPagerHandle`. Call sites already use `MonthWeekPagerHandle`. |
| Removed `ADD_APPOINTMENT_SLOT_DURATION_MINUTES` and its stores-barrel export. | Nothing read it. Slot length still comes from `getDefaultAppointmentDurationMinutes()`. |
| Removed `TIME_GUTTER_LABEL_LINE_HEIGHT` and `WEEK_TIME_GRID_GUTTER_WIDTH`. | Both were aliases of `WEEK_VIEW_GUTTER_LABEL_LINE_HEIGHT` and `WEEK_VIEW_GUTTER_WIDTH`. The components already use the constants module. |
| `AddAppointmentSheet` now passes `onInputFocus` and `onInputBlur`. The deprecated `onNotesFocus` and `onNotesBlur` props were removed from `AddAppointmentDetailsStep`. | The one caller passed only the deprecated names. The step already treated them as fallbacks for the current props. `AddPatientAppointmentStep` already passed `onInputFocus` and `onInputBlur`. The notes keyboard handlers are unchanged. |

No route, schema, dependency, storage key, or public HTTP contract changed. The `@/security` barrel still re-exports clinic switch and removal.

## Deferred candidates

These stay deferred. Their original safety conditions are not met on this host.

| Candidate | Why it stays deferred |
| --- | --- |
| FE-B04.2 shared clinical tab wrapper | Needs Android and iOS visual and lifecycle evidence. Patients, payments, and recalls routes were not edited. |
| FE-B05 auth and startup extraction | Needs splash, biometric, pairing, session-restore, and redirect evidence on both production platforms. Routes stay in `src/app`. |
| FE-B06.2 security and session relocation | Needs runtime and import-order proof for dynamic `import()` cycle breakers and module singletons. The unused `security/clinicSwitch` file was the only alias removed. Live vault, pairing, and token-recycle re-exports stay. |
| FE-B07 large-module splits | The quick-add parser and the add-patient and add-appointment form hooks still have no colocated regression test. `scripts/test-quick-add-parser.ts` remains outside the hardening runner (ISSUE-037). |
| Calendar barrel helpers | The calendar barrel is a live public surface. This pass did not prove individual helper functions unused. |
| `package.json` script `reset-project` | It still points at missing `scripts/reset-project.js`. The README still warns not to run it. Removing the script entry is a package-script change and was left for a later tooling decision. |
| Lint baseline, `ThemedText` conditional hook, and `ClinicSessionProvider` dependency warning | Pre-existing. Not repaired. The baseline was not rewritten. |
| npm audit and web export | Pre-existing ISSUE-032 and ISSUE-038. Not re-run and not fixed. |

## Verification

Commands ran from `mobile-app` on 2026-12-17. npm printed `Unknown env config "devdir"`. That warning did not change the exit codes.

| Check | Exit | Comparison with the accepted baseline |
| --- | --- | --- |
| `npm run typecheck` | 0 | Same as FE-B09 and the closure review. `tsc --noEmit` completed. |
| `npm run test:hardening` | 0 | Same success line as FE-B09: `hardening: all mobile unit tests passed`, after the expected `[ClinicSync] Profile photo backfill stopped ApiError: timeout`. |
| `npm run i18n:check` | 0 | `i18n:check passed — fr/ar cover all 12 en namespaces`. |
| `npm run lint:ci` | 1 | `eslint: 134 errors, 72 warnings, 6 suppressed`. Added groups only: `ThemedText.tsx` `react-hooks/rules-of-hooks` and `ClinicSessionProvider.tsx` `react-hooks/exhaustive-deps` for `managerVersion`. No removed groups. Baseline not rewritten. Matches the closure review. |

Not run: `npm audit`, Android and iOS JavaScript export, web export, native compile, emulator, and device visual checks. No SQL was executed. The deleted files had no live importers, so they were not on a route render path. A new Metro module count was not measured.

## Remaining limitations

- Lint remains red at 134 errors, 72 warnings, and 6 suppressed.
- Dependency audit and web export remain the known failures.
- Native Android compile, a device or emulator visual pass, and native iOS compile were not run.
- FE-B04.2, FE-B05, FE-B06.2, and FE-B07 stay open.
- The dangling `reset-project` script remains.
- The cleanup protocol was not retired. Root `AGENTS.md` was not edited. The maintainer retired the protocol on 2026-12-17.
