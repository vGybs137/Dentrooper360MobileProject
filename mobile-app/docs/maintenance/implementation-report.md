# Mobile Frontend Standardization Implementation Report

## 1. Document status

| Field | Value |
| --- | --- |
| Document | Mobile frontend standardization implementation report |
| Phase | FE-B09 |
| Date | 2026-12-17 |
| Scope | `mobile-app` only |
| Branch | `refactor/codebase-standrization` |
| HEAD at inspection | `4a0e7d3a8a49087fafd01791fc3cc04519b993b4` |
| Tracker | `mobile-app/docs/maintenance/implementation-plan.md` |
| Baseline | FE-B00, section 10 of the tracker |
| Commits | None. This phase did not commit, push, merge, or deploy. |
| Cleanup protocol | Active. `docs/maintenance/cleanup-plan.md` was not retired. Root `AGENTS.md` cleanup references were not edited. |

Expo SDK 57 documentation at `https://docs.expo.dev/versions/v57.0.0/` was read before judgment. SDK 57.0.0 targets React Native 0.86, React 19.2.3, and Node.js 22.13.x minimum. Installed versions were `expo` 57.0.15, `react-native` 0.86.2, `expo-router` 57.0.15, and TypeScript 6.0.3. Local Node was `v24.22.1` and npm was `11.19.1`. Nothing was upgraded.

This report does not claim full functional, visual, or native compatibility.

## 2. Completed batches and structural changes

Completed work is documentation, import-specifier alignment, one layout symbol rename, and proven-unused deletions. No file was moved into a new folder. Public barrels were kept.

### FE-DEC-003 — CI tooling remediation

Committed before FE-B00. `mobile-app/package.json` gained `engines.node` `24.22.1`, `engines.npm` `11.19.1`, `"typecheck": "tsc --noEmit"`, and `"lint:ci": "node scripts/check-lint-baseline.mjs"`. ISSUE-030 is Remediated. The lockfile was unchanged.

### FE-B01 — Documentation alignment

- `mobile-app/README.md` — replaced the Expo starter text with clinic-app setup and the FE-B00 verification commands. `LICENSE` and `package.json` were not changed. The dangling `reset-project` script was left in place and was not restored as a file.
- `mobile-app/src/security/MODULE.md` — aligned the layout table to current owners: device id in `helpers/auth/deviceId.ts`, refresh and restore in `helpers/auth/sessionRefresh.ts`, clinic switch and removal in `session/`, with the `security/` aliases retained.
- `mobile-app/AGENTS.md` and `mobile-app/CURSOR.md` were already aligned and were not edited. `CLAUDE.md` was not recreated.

### FE-B02 — Import specifiers

Specifier changes only. No files were renamed or moved.

- `src/helpers/auth/pairPayload.ts`, `sessionUser.ts`, and `sessionUser.test.ts` — type imports now use `@/types/auth/*`.
- `src/helpers/auth/refreshFailure.test.ts` — `ApiError` now imports from `@/types/api/apiError`.
- `src/constants/multiClinicFlags.test.ts` — `../constants/multiClinicFlags` became `./multiClinicFlags`.
- Sibling `./` imports inside `components/ui` replaced `@/components/ui/<File>` in `ScrollToTopButton.tsx`, `SearchToggle.tsx`, `SearchHighlightText.tsx`, `Snackbar.tsx`, `EmptyState.tsx`, `KpiCard.tsx`, `MetricColumn.tsx`, `DetailsSection.tsx`, `DetailsActionBar.tsx`, and `DetailsHero.tsx`.

### FE-B03 — Barrel cycles and type ownership

Import specifiers only. Public barrel export lists were not changed. No new types module was created.

- `src/components/ui/InlineSelect.tsx` — sibling imports of `Button`, `ColorSwatch`, `ThemedIcon`, `ThemedText`, and type-only `DropdownOption`. `components/ui/index.ts` is unchanged.
- `MonthAppointmentsCache` and `MonthEventsByDay` are type-only imports from `src/helpers/schedule/scheduleAppointmentPreview.ts` in `scheduleEvents.ts`, `MonthPager.tsx`, `MonthWeekPager.tsx`, `MonthGrid.tsx`, and `MonthWeekStrip.tsx`. `useMonthAppointmentsCache.ts` still re-exports those types.
- `AddAppointmentPatientStep.tsx` imports `PatientCard` from `@/components/patients/PatientCard`.
- `AddPatientAppointmentStep.tsx` imports `AddAppointmentDetailsStep` from `@/components/schedule/addAppointment/AddAppointmentDetailsStep`.

Android export module count dropped by three after this batch, from 3381 to 3378. FE-B03 accounted for that as the patients feature barrel, `patientDetails/index.ts`, and `PatientsListHeader.tsx` leaving the import graph. Those files remain in source. `PatientsListHeader.tsx` is still exported by the patients barrel.

### FE-B04.1 — Layout symbol rename

- `src/components/schedule/ScheduleScreen.tsx` — the wrapper function and props type are `ScheduleScreenLayout` and `ScheduleScreenLayoutProps`. The file path is unchanged. `ThemedView` props, insets, edges, and styles inside the wrapper are unchanged.
- `src/components/schedule/ScheduleCalendarViews.tsx` — imports and renders `ScheduleScreenLayout`.
- `src/helpers/schedule/monthViewLayout.ts` — the `monthViewScreenBottomPadding` comment names `ScheduleScreenLayout`. The function body is unchanged.
- The schedule route path and the default export in `src/app/(tabs)/schedule/index.tsx` remain `ScheduleScreen`.

### FE-B08 — Proven-safe unused-code removal

Deleted after a fresh search found no barrels, tests, scripts, config, dynamic `import()`, or `require()` callers:

- `src/components/patients/addPatient/FormFieldSection.tsx` — deprecated re-export of `PatientFormFieldSection` and `PatientFormDivider`.
- `src/components/patients/addPatient/FormSectionErrorTrigger.tsx` — deprecated re-export of `PatientFormSectionErrorTrigger`.
- `src/helpers/api/httpClient.ts` — deprecated re-export of `httpClientInterceptors`. `src/api/httpClient.ts` and `src/helpers/api/httpClientInterceptors.ts` remain.
- `src/hooks/schedule/useSelectedCalendarDay.ts` — unused hook over the calendar selection store.
- `DEMO_CUSTOMER_ID` and `PRODUCT_ID` from `src/constants/auth.ts` and the barrel in `src/constants/index.ts`.
- `PATIENT_FORM_VALIDATION_MESSAGES` from `src/constants/patientForm.ts` and the barrel in `src/constants/index.ts`. `PATIENT_FORM_VALIDATION_KEYS` remains.

Kept: `PatientsListHeader.tsx`, `PaymentsListHeader.tsx`, `security/clinicSwitch/switchClinic.ts`, calendar barrel helpers, `AppointmentInlineSelect`, `WeekPagerHandle`, the `reset-project` package script, native `src/index.ts`, `AppTabs.web.tsx`, schema, migrations, and routes.

## 3. Final module organization

Technical layers are unchanged. Routes stay in `src/app`. UI stays in `components/ui`, lists in `components/list`, and search in `components/search`. Domain screens stay in their feature folders. Hooks stay in `hooks/`. Helpers stay in `helpers/`. Auth HTTP stays in `api/functions/auth.ts`. Session orchestration stays in `session/`. Vault, gates, and biometrics stay in `security/`. Watermelon models, schema, and migrations stay in `database/`. Zustand stores stay in `stores/`.

What changed inside those layers:

- Import specifiers point at the existing owner module or at a sibling file.
- Schedule month-cache types are imported from `helpers/schedule/scheduleAppointmentPreview.ts`, which already defined them. The hook still re-exports them.
- The schedule layout wrapper symbol is `ScheduleScreenLayout`. The route component name `ScheduleScreen` is unchanged.
- Four unused re-export files and three unused constants were deleted.

Nothing in auth, session, sync, schema, SQLCipher, or storage keys was relocated. Dynamic `import()` cycle breakers and module singletons were left in place. `components/auth` was not created. No shared clinical tab wrapper was extracted.

## 4. Initial versus final verification

Commands ran from `mobile-app` on 2026-12-17, from 12:16:26 to 12:20:08 local time (UTC+2). npm printed `Unknown env config "devdir"` on several commands. That warning did not change the exit codes.

The six omitted tests used `npx --yes tsx --tsconfig tsconfig.json <file>`. They were not added to `scripts/run-hardening-tests.mts`.

| Check | FE-B00 exit | FE-B09 exit | Comparison |
| --- | --- | --- | --- |
| `npm run typecheck` | 0 | 0 | `tsc --noEmit` completed both times. |
| `npm run test:hardening` | 0 | 0 | Both printed `hardening: all mobile unit tests passed` after `[ClinicSync] Profile photo backfill stopped ApiError: timeout`. |
| `offlineHelpers.test.ts` | 0 | 0 | `networkError: all assertions passed`. |
| `overlap.test.ts` | 0 | 0 | `overlap.test.ts: all tests passed`. |
| `scheduleEvents.test.ts` | 0 | 0 | `scheduleEvents.test.ts: all tests passed`. |
| `layoutTimedDayColumn.test.ts` | 0 | 0 | `layoutTimedDayColumn.test.ts: all tests passed`. |
| `monthViewLayout.test.ts` | 0 | 0 | `monthViewLayout.test.ts: all tests passed`. |
| `assignColumns.test.ts` | 0 | 0 | `assignColumns.test.ts: all tests passed`. |
| `npm run i18n:check` | 0 | 0 | `i18n:check passed — fr/ar cover all 12 en namespaces`. |
| `npm run lint:ci` | 1 | 1 | Both: `eslint: 134 errors, 72 warnings, 6 suppressed`. Same two added groups. No removed groups. No count changes. Baseline not rewritten. |
| `npm audit --json` | 1 | 1 | Both: 0 info, 0 low, 21 moderate, 15 high, 2 critical, 38 total. `npm audit fix` was not run. |
| Android JS export | 0 | 0 | FE-B00: `entry-fe484f838dd94171bd2f0098abd43a45.hbc`, 8.1MB, 3381 modules. FE-B09: `entry-b35492b3455df7372c873d1a4f815cd1.hbc`, 8.1MB, 3378 modules. JavaScript export, not a native build. |
| iOS JS export | 0 | 0 | FE-B00: `entry-ab4466a24ad2ac67b084abd9c08a4e96.hbc`, 7.9MB, 3293 modules. FE-B09: `entry-83c4712377dfb48e13dba93708ff439d.hbc`, 7.9MB, 3290 modules. JavaScript export on Windows, not a native iOS build. |
| Web export | 1 | not re-run | See section 5. |
| Native Android compile | not run | not run | Emulator was not started. No Gradle build. |
| Native iOS compile | unavailable | unavailable | No `ios/` directory and no `xcodebuild` on this Windows host. |
| Device visual check | not run | not run | No device attached. |

Lint added groups, unchanged from FE-B00:

- `src/components/ui/ThemedText.tsx:137:18` error `react-hooks/rules-of-hooks` x1. `useNativeColors` is called conditionally.
- `src/providers/ClinicSessionProvider.tsx:228:5` warning `react-hooks/exhaustive-deps` x1. `useMemo` lists unnecessary `managerVersion`.

The Android and iOS bundles are each three modules below the FE-B00 counts. That matches the FE-B03 account: the patients feature barrel, `src/components/patients/patientDetails/index.ts`, and `src/components/patients/PatientsListHeader.tsx` left the export graph when `AddAppointmentPatientStep.tsx` stopped importing the patients barrel. Hermes filename hashes differ because import specifier strings, the layout symbol name, and the removed constants changed source text. Bundle sizes stay 8.1MB on Android and 7.9MB on iOS.

Exit codes that were 0 in FE-B00 are still 0. Exit codes that were 1 in FE-B00 are still 1, for the same lint groups and the same advisory counts. No new verification failure was introduced.

## 5. Protected boundaries and compatibility evidence

`git diff --name-status -- mobile-app` was inspected. The diff does not include `package.json`, `package-lock.json`, `app.json`, `eas.json`, route files, schema, migrations, SQLCipher modules, or storage-key modules. Source hunks are import specifiers, the `ScheduleScreenLayout` rename, a comment, and the FE-B08 deletions. Auth files `pairPayload.ts` and `sessionUser.ts` changed type-import paths only. No route path, param, scheme, permission, plugin, dependency, schema, migration, SQLCipher key, or storage key changed. No regression from these phases was found, so no source fix was made.

`MonthPager.tsx` and `MonthWeekPager.tsx` still import `PagerView` from `react-native-pager-view`. Only their cache-type import lines changed. Web export was not re-run because FE-B00 already failed on that native-only `codegenNativeCommands` import and this work did not change pager usage. ISSUE-038 stays deferred.

### What was verified

- TypeScript, the hardening suite, the six omitted colocated tests, and i18n checks passed.
- Android and iOS JavaScript exports completed. These are Metro bundles, not native binaries.
- The working-tree diff stays inside the documented import, rename, and deletion work.

### What was not verified

- Native Android compile and a Gradle build were not run.
- The emulator was not started. `adb devices`, using `%ANDROID_HOME%\platform-tools\adb.exe`, listed no attached device. AVD `Medium_Phone_API_37.0` exists. `ANDROID_HOME` is `C:\Users\User\AppData\Local\Android\Sdk`. In the verification shell, `adb` and `emulator` were not on `PATH`.
- Native iOS compile was not run. `mobile-app/ios` is absent. `xcodebuild` is not on this host. The iOS result is a JavaScript export only.
- No device or emulator visual check was run. Patients, payments, and recalls were not compared visually. FE-B04.2 stayed deferred for that reason.
- Auth and startup routes were not extracted. Splash timing, biometric unlock, pairing params, session restore, and navigation redirects were not exercised on a device.
- Security and session files were not moved. Dynamic `import()` cycle breakers and module singletons were not re-proven at runtime.
- Web export was not re-run.

Full compatibility is not claimed.

## 6. Deferred findings

These phases stay deferred. This report does not mark them completed.

| ID | Disposition |
| --- | --- |
| FE-B04.2 | Clinical tab wrapper deferred. Patients, payments, and recalls routes are unchanged. |
| FE-B05 | Auth and startup route extraction deferred. Routes stay in `src/app`. |
| FE-B06.2 | Security and session relocation deferred. FE-B06.1 mapping is recorded in the tracker. No files were moved. |
| FE-B07 | Large-module splits deferred. Parser, form hooks, persistence, and composing screens were not split. |

Pre-existing ISSUE-031 through ISSUE-046 remain Deferred in `docs/maintenance/known-issues.md`. ISSUE-030 remains Remediated. This phase did not edit the register.

Two register entries now describe code that an earlier authorized batch already changed, and their status was left Deferred:

- ISSUE-039 points at `PATIENT_FORM_VALIDATION_MESSAGES.countryCodeRequired` (`Zip is required`). FE-B08 deleted that unused constant. `PATIENT_FORM_VALIDATION_KEYS` remains. The wording was not rewritten onto another constant.
- ISSUE-045 says the README is still the Expo starter template. FE-B01 replaced that README. The `reset-project` script entry in `package.json` is still present and still points at a missing file.

`npm audit --json` still exits 1 with 38 advisories (2 critical, 15 high, 21 moderate). ISSUE-032 stays deferred. No audit remediation was performed.

No new pre-existing defect outside ISSUE-030 through ISSUE-046 was found, so `docs/maintenance/known-issues.md` was not edited.

## 7. Cleanup protocol

The root cleanup protocol was not retired. `docs/maintenance/cleanup-plan.md` remains Active. Root `AGENTS.md` and `mobile-app/AGENTS.md` still point at that protocol. Those files were not edited in FE-B09.
