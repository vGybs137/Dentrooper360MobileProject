# Phase 7 migration results

> **Historical migration record (archived after Phase 8 completion).** Active architecture and validation policies live in [architecture.md](architecture.md) and [validation.md](validation.md); paths below reflect the repository state at the close of Phase 7.

Status: file responsibility, naming and implementation refactoring complete; uncommitted on top of `cd9a013`.

Starting commit: `cd9a013e876ecb151f3d5b0a9ed69ebac31a4f50` (Phase 6 documentation commit, the rollback point).

Phase 7 renamed misnamed files and symbols, split files with independent responsibilities, and decomposed the named candidates and every file over the 400-line hard limit. It also consolidated one duplicated modal block. The quick-add parser, availability search, appointment and patient creation, deletion, clinic switching and removal, validation, transactions, preference defaults, storage keys, database names, encryption, auth policy, sync protocol, routes, API contracts and translations were not changed. No dependency was added.

## Maintainer decisions applied

| Question | Decision |
|---|---|
| Validator alignment | Store files may export selector hooks and actions; UPPER_SNAKE_CASE constants are not components; a context or provider file may export the provider and one accessor hook. |
| Cohesive modules | Split only genuinely independent responsibilities. Cohesive modules stay baselined and are proposed as exceptions below. |
| Review scope | Fully decompose the named candidates, files over 400 lines, and high-risk hooks and providers. Elsewhere, extract only where meaningful. |
| Contract files | `name.constants.ts` holds only UPPER_SNAKE_CASE constants and `name.types.ts` holds only types; each counts as one primary export. |

The validator changes are in `analyze-naming.mts` and `analyze-responsibilities.mts`, with 8 new fixture tests in `validators.test.mts`. [validation.md](validation.md) describes them.

## Naming corrections

| Previous | Current | Reason |
|---|---|---|
| `core/database/ClinicRegistry.ts` | `clinicRegistry.ts` | Module of functions, not a class or component |
| `core/sync/offlineHelpers.test.ts` | `networkError.test.ts` | Named after the module it tests; now registered in hardening |
| `design-system/theme/themeHooks.ts` | `useNativeColors.ts` | Hook file named after its hook |
| `appointments/components/ScheduleScreen.tsx` | `ScheduleScreenLayout.tsx` | Not a route screen; matches its export |
| `timed-grid/timedGridSlotUtils.ts` | `timedGridSlotMinutes.ts` | Generic `Utils` suffix |
| `hooks/usePagerScrollHandler.ts` | `useAnimatedPagerScroll.ts` | Matches the exported hook |
| `types/dayPressHandler.ts` (`DayPressHandler`) | `dayPressCallback.ts` (`DayPressCallback`) | `handle*` is reserved for handlers; this is a callback prop type |
| `utils/calendar/types.ts`, `timed-event-layout/types.ts` | `calendar.types.ts`, `timedEventLayout.types.ts` | Banned generic `types.ts` |
| `shared/utils/safeAreaInsets.ts` | `utils/stableSafeAreaInsets.ts` and `hooks/useStableSafeAreaInsets.ts` | Value and hook split |
| `bootstrap/components/AppTabs` default export | Named `AppTabs` export | Named exports except framework requirements |

## Responsibility extractions

| File | Result |
|---|---|
| `quick-add/parseQuickAddAppointment.ts` | Characterization test first (`parseQuickAddAppointment.golden.json`, 65 parse cases and 6 free-slot cases). Then split into `normalizeQuickAddText`, `collapseWhitespace`, `overlapsMatchedSpan`, `isWholePhraseBoundary`, `findNormalizedPhrase`, `matchFirstPattern`, `extractAppointmentDate`, `extractAppointmentTime`, `matchAppointmentLocation`, `matchAppointmentPatient`, `matchAppointmentType`, `deriveQuickAddSubject` and `quickAdd.types`. Availability moved to `availability/findFirstFreeSlotMinutes.ts`. The golden test passes unchanged. |
| `patients/hooks/useAddPatientForm.ts` | Split into 7 utilities, 1 constants file, the `saveAddPatientForm` service (one `database.write`, Phase 5 `addPatientAppointmentBinding` port) and 8 hooks. The reset/load effect stays in a private hook with its original dependencies (ISSUE-055). |
| `settings/components/SettingsProfileCard.tsx` | 9 components, `useRemoveClinicConfirmation`, 5 utilities and `settingsProfile.constants`. The avatar block was duplicated, so it became one `InitialsAvatar`. Non-comment lines went 517 to under 250, complexity 39 to 25 and function length 444 to 172. The switch workflow and switchable-clinic derivation stay because they depend on legacy-only modules (ISSUE-056). |
| `appointments/screens/AppointmentDetailsScreen.tsx` | 4 components, `useDeleteAppointment`, the `deleteAppointment` service and 3 utilities. Function length went 258 to 149 and complexity 35 to 19. |
| `patients/screens/PatientDetailsScreen.tsx` | 3 components, `useDeletePatient` and 4 utilities. Function length went 297 to 150. |
| `month-view/MonthQuickAddField.tsx` | `useMonthQuickAddMotion`, `useMonthQuickAddFocus`, `subscribeQuickAddKeyboardLift`, 2 style utilities, `MonthQuickAddPill`, `MonthQuickAddSubmitButton` and `monthQuickAdd.constants`. Complexity went 28 to 16 and function length 340 to 169. `handleSelectPatient` now lists the stable `setFocused` setter as a dependency. |
| `design-system/components/BrandLogo.tsx` | `BrandedSplash`, `SplashAttribution`, `SplashFooter`, `useSplashFooterOffset` and `brandLogo.constants`. |
| Patient form primitives (`components/patients/addPatient/PatientForm*`) | Moved to the design system as `FormFieldSection`, `FormFocusProvider`, `FormSection`, `FormSectionErrorTrigger`, `FormInput`, `FormInlineSelect`, `FormFieldRow`, `FormFieldAnchor`, `FormDivider` and `useFormFieldFocus`. Authentication, add-patient and add-appointment consume them from `@/design-system`. |

Every file that was over 400 non-comment lines is now at 250 or fewer.

## Duplicate consolidation

`FeedbackOverlayModal` (design system) replaces the identical `Modal` and `FeedbackOverlay` block in `AppointmentDetailsScreen`, `PatientDetailsScreen`, `PatientCardActionMenu` and `MonthQuickAddField`. Each delete workflow stays in its own feature (ISSUE-059).

## Public API refinements

- `@/core/database`: `export type { Patient }` (type-only), so new patient files avoid deep model imports.
- `@/design-system`: `FeedbackOverlayModal`, the form primitives, the splash components, `useSplashFooterOffset` and the brand size constants.
- `@/shared`: `useStableSafeAreaInsets` and `stableSafeAreaInsets` from separate files.
- `DayPressHandler` was renamed to `DayPressCallback` in the appointments types entry; all consumers were updated.

New files use `@/core/security` `useAuthUser` and `@/core/sync` `requestSync`; the deep `requestSync` imports in both details screens were removed.

## Not decomposed, with reasons

| File | Reason |
|---|---|
| `bootstrap/providers/ClinicSessionProvider.tsx` | The open/release effect needs the auth store snapshot and `hydrateActiveClinicSyncStatus`, which only legacy `@/stores` provides. Extracting it would need callback injection. The effect is clinic-isolation critical and has no tests. |
| `bootstrap/providers/ClinicDatabaseBoundary.tsx` | A partial split changes the multi-export fingerprint, and moving `ClinicSheetDatabaseProvider` retargets the baselined layer imports of both add sheets (ISSUE-051). |
| `QrScannerScreen`, `LoginForm`, `useLoginForm`, `useAddAppointmentForm`, `AddAppointmentSheet` | Under the hard limit. They depend on legacy modules or security-sensitive auth flows; extraction would add new findings or touch auth behavior. |

## Size justifications

| File | Size | Justification |
|---|---|---|
| `bootstrap/startup/*` | Largest file 151 lines; no responsibility findings | Phase 4 already split startup into a resolver, runner, restore, recovery and navigation hooks. No further split is warranted. |
| `core/api/httpClient.ts` | 199 lines; no size finding | Owns one Axios instance and its configuration. Interceptors are separate (`httpClientInterceptors.ts`, a cohesive multi-export proposal). |
| `core/database/ClinicDatabaseManager.ts` | Warning band, ceiling 395; semantic-review finding | One class that owns the open, active, warm-budget, demote, delete and reset lifecycle of encrypted clinic databases. These methods share private handle and promise maps and must serialize; splitting them would expose that state across files and risks clinic isolation. The PascalCase filename matches the class; the exported singleton `clinicDatabaseManager` is its instance. Retain as a proposed exception. |

## Proposed exceptions (not approved; still baselined)

Each needs maintainer approval with path, rule, justification, risk, approver and removal condition before it moves from the baseline to `architecture-policy.json`.

| Path | Rule | Justification |
|---|---|---|
| `core/security/rbac/authRole.ts` | `RESP-MULTI-EXPORT` | Role selector hooks and `hasUiRole` over one role and scope state |
| `core/database/clinicRegistry.ts` | `RESP-MULTI-EXPORT` | Load, update and remove operations over one persisted clinic registry |
| `features/appointments/utils/calendar/dateKeys.ts`, `timeGrid.ts` | `RESP-MULTI-EXPORT` | Date-key and grid conversion families with shared invariants |
| `core/security/vault/{refreshTokenVault,clinicRefreshTokenVault,secureStorage}.ts`, `core/security/session/sessionVault.ts` | `RESP-MULTI-EXPORT` | Read, persist and clear over one secure storage key; splitting separates the key from its readers |
| `core/sync/services/{connectivitySync,periodicSync}.ts`, `core/session/refresh/tokenRefresh.ts` | `RESP-MULTI-EXPORT` | Start/stop pairs sharing a private subscription or timer handle |
| `core/session/api/auth.ts`, `core/sync/api/sync.ts`, `core/api/httpClientInterceptors.ts` | `RESP-MULTI-EXPORT` | One endpoint group or one interceptor chain per file |
| `core/database/ClinicDatabaseManager.ts` | `RESP-NCLOC-WARN`, `RESP-SEMANTIC-REVIEW` | See size justifications |

Constants modules that hold only UPPER_SNAKE_CASE values no longer need exceptions after the approved validator alignment.

## Baseline handling

- `architecture-baseline.json`: violations 1094 to 943; resolved history 898 to 1049; path mappings 481 to 487; metrics 215, with ceilings lowered for every reduced file. No ceiling was raised, no accepted violation added and no exclusion added. The baseline was not regenerated.
- `eslint-baseline.json`: resolved entries removed (parser array-type entries and the `setDuplicatePatient(null)` set-state-in-effect entry). Three `MonthQuickAddField` lines remain in place.
- `architecture-owner-map.json`: moved and deleted files removed from legacy owners.

## Tests added

- `src/features/appointments/quick-add/parseQuickAddAppointment.test.ts` with `parseQuickAddAppointment.golden.json`: written before the parser split and passed unchanged after it.
- `src/core/sync/networkError.test.ts` (renamed) is now in the hardening suite.
- 8 validator fixture tests for the alignment rules.

## Verification

Commands were run from `mobile-app/` on the uncommitted working tree.

| Command | Result |
|---|---|
| `npm run check` | Exit 1, failing only on `lint:ci` (same as the starting commit) |
| `npm run typecheck` | Passed |
| `npm run check:architecture` | Passed: 592 current / 592 accepted / 0 new (609 at start) |
| `npm run check:naming` | Passed: 5 / 5 / 0 (51 at start) |
| `npm run check:responsibilities` | Passed: 347 / 347 / 0 (434 at start) |
| `npm run check:baseline-integrity` | Passed |
| `npm run test:validation` | Passed: 38/38 (30 at start) |
| `npm run test:hardening` | Passed: 35 suites, including the parser golden test |
| `npm run i18n:check` | Passed |
| `npm run lint:ci` | Failed: `eslint: 132 errors, 60 warnings, 6 suppressed` (133/66 at start). The same 21 ISSUE-031 groups fail; Phase 7 adds none. |
| Native iOS/Android smoke | Not run. No device was attached. |

## Deferred

- Manual device verification (synthetic clinics only): quick add in month view (focus, keyboard lift, patient selection, submit); add patient with and without an appointment, duplicate detection and editing; appointment and patient details, edit and delete; patient card action menu delete; settings profile card switch, remove and add account; login, onboarding and QR splash layouts; theme switch overlay.
- ISSUE-037: the legacy `scripts/test-quick-add-parser.ts` still cannot load React Native; the new golden test replaces it.
- ISSUE-055 to ISSUE-059.
- `createMonthQuickAddAppointment` keeps its baselined `Array<T>` lint warning.
- `scripts/run-hardening-tests.mts` has one formatting slip (two entries on one line) that predates Phase 7.
- ISSUE-031, ISSUE-051, ISSUE-053, ISSUE-054.

## Residual register for Phase 8

| Area | Files | Note |
|---|---|---|
| Assets | `src/assets/{no-text-logo,text-logo,with-text-logo}.svg` | Design-system asset decision |
| Search and ui | `components/search/{EntitySearchScreen,index}`, `components/ui/{DetailsHero,EventRail,index,Snackbar}` | Design-system candidates |
| Constants | `constants/{index,multiClinicFlags(.test),navigation,queryKeys,storage}` | `queryKeys` and the clinic switch flags need owners (ISSUE-056) |
| Helpers | `helpers/auth/customerId(.test)`, `helpers/i18n/navBackChevron`, `helpers/patients/patientInitials`, `helpers/sync/formatLastSyncedAt`, `helpers/ui/{dayGroups,routeParams,searchBarLayout,timeFormat}` | Block further `SettingsProfileCard` and details-screen extraction (ISSUE-056) |
| Hooks and stores | `hooks/ui/useScrollToClosestDay`, `stores/{index,localePreferencesStore,privacyPreferencesStore,themePreferencesStore}` | Preference store owner (ISSUE-053); auth snapshot and sync hydration entry for `ClinicSessionProvider` |
| Deep model imports | About 40 `@/core/database/models/*` imports | Export model types from `@/core/database` |
| Phase 7 follow-ups | `ClinicSessionProvider` open/release workflow, switcher derivation to `features/clinics`, shared delete workflow (ISSUE-059), unused form exports (ISSUE-058), size-rule fingerprint (ISSUE-057), add-patient reset dependency (ISSUE-055) | Each needs separate authorization |

29 legacy files remain (35 at the end of Phase 6; the 6 patient form primitives moved). No compatibility bridge was created.
