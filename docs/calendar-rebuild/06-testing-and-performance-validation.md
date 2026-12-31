# Document 06 — Testing and Performance Validation

| Field | Value |
| --- | --- |
| Status | CAL-T-002 characterization complete. CAL-T-003 procedure prepared. No physical-device measurements were taken. |
| Frame-budget references | 16.67 ms at 60 Hz; 8.33 ms at 120 Hz |
| Rule | Do not claim runtime improvement from source review. |

## 1. Test strategy

| Layer | Purpose |
| --- | --- |
| Unit | Device-local civil time, coordinates, layout, overlap queries, scheduling commands, location-tree filters |
| Integration | Watermelon observers, clinic scope, command writes, sync request |
| Component | Viewport mounting, overflow, availability, accessibility, sheets |
| Gesture | Axis lock, fling, reverse, pinch, drag, resize, long-press, cancel |
| Permission/security | Fail-closed grants, disabled operator, tenant isolation |
| Lifecycle | Create/edit/reschedule/resize/status/location reassignment/delete/offline/sync |
| Sync | Existing backend and mobile sync suites; location ordering; no Core SQL by agents |
| Device performance | Release-like builds on physical iOS and Android |

Legacy characterization tests landed in CAL-T-002 before the engine swap. Results are in section 11.

## 2. Regression matrix

| Scenario | Month | Week | Day | Providers | Resources | Search/form |
| --- | --- | --- | --- | --- | --- | --- |
| Open schedule cold / warm | Yes | Yes | Yes | Yes | Yes | Yes |
| Swipe next/previous | Yes | Yes | Yes | Yes | Yes | n/a |
| Rapid fling 5+ periods | Yes | Yes | Yes | Yes | Yes | n/a |
| Reverse mid-gesture | Yes | Yes | Yes | Yes | Yes | n/a |
| Jump to today | Yes | Yes | Yes | Yes | Yes | n/a |
| Select day / open sheet | Yes | Yes | n/a | Yes | Yes | n/a |
| Sunday visible and selectable | Yes | Yes | Yes | Yes | Yes | Yes |
| Create / edit / delete | Yes | Yes | Yes | Yes | Yes | Yes |
| Quick-add and add-patient same validation | Yes | n/a | n/a | n/a | n/a | Yes |
| Invalid interval rejected | Yes | Yes | Yes | Yes | Yes | Yes |
| Provider overlap warning | Yes | Yes | Yes | Yes | Yes | Yes |
| Optional patient | Yes | Yes | Yes | Yes | Yes | Yes |
| Working-hours closed day with out-of-hours event | n/a | Yes | Yes | Yes | Yes | Yes |
| Interactive overlap +N | n/a | Yes | Yes | Yes | Yes | n/a |
| View switch preserves selected day | Yes | Yes | Yes | Yes | Yes | n/a |
| Configurable snap | n/a | Yes | Yes | Yes | Yes | Yes |
| Overnight / multi-day | Yes | Yes | Yes | Yes | Yes | Yes |
| DST boundary day | Yes | Yes | Yes | Yes | Yes | Yes |
| Week-start change | Yes | Yes | Yes | Yes | Yes | n/a |
| Locale ar/en/fr and platform RTL | Yes | Yes | Yes | Yes | Yes | Yes |
| Pinch zoom | n/a | Yes | Yes | Yes | Yes | n/a |
| Drag reschedule / resize / long-press create | n/a | Yes | Yes | Yes | Yes | n/a |
| Location reassignment | n/a | n/a | n/a | n/a | Yes | Yes |
| Permission-limited other-provider access | Yes | Yes | Yes | Yes | Yes | Yes |
| Disabled operator blocked | Yes | Yes | Yes | Yes | Yes | Yes |
| Clinic switch | Yes | Yes | Yes | Yes | Yes | Yes |
| Offline create then sync | Yes | Yes | Yes | Yes | Yes | Yes |

Resource and permission rows are executed only after the corresponding Core contracts are verified. Until then those features remain blocked, not silently skipped as passed.

## 3. Synthetic datasets

Use synthetic patients, providers, and locations only.

| Dataset | Contents |
| --- | --- |
| Sparse | 0–3 appointments/day, 14-day window |
| Typical clinic day | 12–20 appointments, mixed durations, 2 overlaps |
| Dense | 40+ appointments/day, identical starts, nested overlaps |
| Overnight | Cross-midnight and week/month boundary appointments |
| Multi-day | Appointments spanning more than two local days |
| Out-of-hours | Appointments before open, after close, and on closed weekdays |
| DST | Spring-forward and fall-back; 00:30 and 23:30 appointments |
| Multi-provider | Two or more providers with overlapping times |
| Hierarchical locations | Branch roots, child treatment rooms, inactive/invisible rows once fields exist |
| Permission sets | Own-only, granted other-provider, missing grants |
| Large history | 2 years of sparse data for bounded subscriptions |

## 4. Gesture stress scenarios

1. 30 consecutive week flings, then reverse.
2. Fling, catch mid-momentum, reverse.
3. Vertical scroll, then immediately horizontal swipe.
4. Diagonal pan from timed grid.
5. Open day sheet during a horizontal swipe.
6. Switch month -> week -> day after each view has already been visited.
7. Confirm a stale page event cannot change the selected day.
8. Pinch zoom, then fling, then pinch again.
9. Long-press create, cancel, then complete.
10. Drag-reschedule across midnight and onto another provider or resource column.
11. Arabic RTL fling direction matches the approved platform convention.
12. Phone portrait only for the first campaign. Tablet/landscape is deferred.

Record blank frames, settled date, destination events, crashes.

## 5. Device matrix

| Device class | OS | Refresh |
| --- | --- | --- |
| Mid-range Android | Current supported Android | 60 Hz and 90/120 Hz if available |
| Recent iPhone | Current supported iOS | 60 Hz and 120 Hz if available |
| Older supported phone | Lowest OS the app supports | 60 Hz |

Acceptance uses release-like builds.

## 6. Profiling procedure

1. Install release-like legacy and candidate builds.
2. Load the same synthetic fixture.
3. Warm the schedule screen.
4. Run each gesture scenario three times.
5. Capture JS/UI FPS, dropped frames, time to destination content, memory after 50 navigations, observer count.
6. Repeat on both platforms.
7. Store traces with device, OS, refresh rate, SHA, and dataset.

Do not execute SQL against Core.

## 7. Metrics

| Metric | How measured | Design reference |
| --- | --- | --- |
| Blank destination frames | Screen recording | Zero in supported scenarios |
| Unintended date jumps | Settled date vs expected | Zero |
| JS work during fling | Profiler | No observer setup on the gesture-critical path |
| Time to populated destination | First paint timestamp | Set after baseline |
| Vertical scroll hitch | Trace | Compare to legacy after baseline |
| Memory growth | After 50 navigations | Bounded |
| Observer count | Debug counter | Documented maximum |
| Layout time dense day | Unit + device | Set after baseline |

## 8. Memory and subscription limits

| Resource | Proposed bound |
| --- | --- |
| Live appointment observers | Visible window + 1 neighbor, multiplied by visible columns only if measurement requires it; never unbounded clinic history |
| Soft-cached periods | Existing ±6 radius or smaller |
| Mounted timed columns | Visible + overscan only |
| Inactive view trees | No live observers after CAL-T-013 |
| Location tree | Entire clinic location set is acceptable if small; still no unbounded appointment observers |

## 9. Security and synchronization tests

- Live pull is currently FullClinic; calendar filters remain fail-closed to granted providers.
- Clinic isolation on switch.
- Mobile push conflict when `LastModifiedAt > lastPulledSince`.
- Invalid interval rejected after CAL-T-018.
- Optional patient remains optional on mobile; Core apply behavior is a maintainer Core test after CAL-T-028.
- Location parent/child sync order after CAL-T-029.
- Disabled operator cannot create or mutate.
- Missing permission grants deny other-provider access.
- Offline write survives process death.
- No appointment payloads in logs.
- Existing engine tests remain green if backend/sync files change.
- Agents do not run Core SQL.

## 10. Release acceptance criteria

1. Document 03 preserve and approved requirements pass on iOS and Android for the release cut.
2. Zero blank grids and zero unintended date jumps in the recorded campaign.
3. Overnight, multi-day, DST, Sunday, and out-of-hours fixtures pass.
4. Shared validation rejects invalid intervals and warns on provider overlap.
5. Subscription and memory bounds hold, including multi-provider columns.
6. Offline lifecycle and current conflict policy hold.
7. `npm run check` passes. Backend/sync CI passes if those projects changed.
8. Accessibility, overflow, and RTL navigation work.
9. Features blocked on Core catalogs are either verified complete or explicitly excluded from the cut.
10. Maintainer signs CAL-T-020.
11. No performance claim without section 6 traces.

Legacy removal is a separate approval (CAL-T-021).

## 11. CAL-T-002 characterization results

Date: 2026-12-31. Branch: `feature/calendar-improvements`. Fixtures are synthetic. No production calendar behavior, schema, or sync contract was changed. No Core SQL was executed. No performance traces were captured.

### 11.1 Commands and outcomes

| Command | Working directory | Outcome |
| --- | --- | --- |
| `npm run test:hardening` | `mobile-app` | Exit 0. 67 suites. `hardening: all mobile unit tests passed` |
| `npm run check` | `mobile-app` | Exit 0. `typecheck`, `lint:ci` (0 errors, 0 warnings, 4 suppressed), `check:architecture`, `check:naming`, `check:responsibilities` (176 accepted ceilings, 0 new), `check:baseline-integrity`, `test:validation` (69 passed), `test:hardening`, and `i18n:check` all exited 0 |
| `dotnet test tests/Clinic.Tests/Clinic.Tests.csproj -c Debug --nologo --filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"` | `backend-api` | Exit 1. Failed 1, Passed 374, Skipped 8, Total 383. The failure is pre-existing ISSUE-001 / ISSUE-014: `Payment_MissingRequiredCurrency_SkipsTheRow`. SQL photo workflow tests were excluded. SQL opt-in variables were unset. The 8 skips are the SQL first-sync benchmark and Phase 2 SQL Server auth tests. |
| `dotnet test tests/Clinic.Tests/Clinic.Tests.csproj -c Debug --nologo --filter "FullyQualifiedName~Appointment"` | `backend-api` | Exit 0. Failed 0, Passed 21, Skipped 1, Total 22. Skip: `SqlServerFirstSyncBenchmark.Measure_WideAppointmentsAndPackedRequests` |
| `dotnet test tests/Dentrooper360SyncService.Tests/Dentrooper360SyncService.Tests.csproj -c Release --nologo --filter "FullyQualifiedName~CorePullAppointmentTests"` | `sync-service` | Exit 0. Passed 7, Failed 0, Skipped 0, Total 7 |
| `dotnet test tests/Dentrooper360SyncService.Wizard.Tests/Dentrooper360SyncService.Wizard.Tests.csproj -c Release --nologo --filter "FullyQualifiedName~PushSqlPackageContractTests\|FullyQualifiedName~FirstSyncSqlPackageContractTests"` | `sync-service` | Exit 0. Passed 62, Failed 0, Skipped 0, Total 62. These tests read shipped SQL scripts. They do not execute Core SQL. |

`npm run check:ci` / `npm run audit:ci` were not run. Full sync-service CI suites were not run, because `PersonPhotoSqlServerWorkflowTests` can open a SQL Server connection. Device, gesture, and component suites do not exist yet.

### 11.2 Hardening calendar suites

`run-hardening-tests.mts` now lists 67 suites. Calendar-related suites:

| Suite | Role |
| --- | --- |
| `pagerWindow.test.ts` | 25-page window, recenter, stale-selection ignore |
| `clipEventToDay.test.ts` | Same-day, overnight, multi-day, leap day, current `N * 24h` DST clip |
| `calendarDateMath.test.ts` | Leap years, month/week arithmetic, week start |
| `calendarDstBoundaries.test.ts` | America/New_York 23h/25h days and current week-end `N * 24h` |
| `buildDayViewWindow.test.ts` | Sunday coercion and exclusion; Sunday-inclusive day window; week window |
| `buildMonthGrid.test.ts` | Leap February, week-start, DST month day, week cells |
| `overlap.test.ts`, `assignColumns.test.ts`, `layoutTimedDayColumn.test.ts` | Previously omitted layout tests, now in hardening; dense 40-event overflow |
| `layoutDayColumnEvents.test.ts` | Deterministic positions, overlap widths, overflow, out-of-hours drop, clipping |
| `snapMinutesToGrid.test.ts` | Current 60-minute snap and window clamp |
| `monthViewLayout.test.ts`, `scheduleEvents.test.ts` | Existing month overflow and schedule mapping; `scheduleEvents` was omitted from hardening |
| `workingHoursAvailability.test.ts` | Working window, closed weekdays, free intervals, overlap warning predicate |
| `buildMonthDayMap.test.ts`, `buildWeekDayMap.test.ts` | Start-day month bucket vs week continuation |
| `appointmentQueryPredicates.test.ts` | Current `start_time`-only query sources |
| `appointmentCreateValidation.test.ts`, `addPatientFormGates.test.ts` | Form, quick-add, and add-patient differences |
| `appointmentSyncContracts.test.ts`, `appointmentSchemaContract.test.ts` | Appointment/location contract and schema v7 source checks |
| `legacyCalendarSourceDefects.test.ts` | CAL-F-021, CAL-F-022, CAL-F-023 source contracts |
| `scopeDefaultLocation.test.ts`, `parseQuickAddAppointment.test.ts`, patient binding tests | Existing appointment-adjacent suites |

DST suites set `TZ=America/New_York` in the hardening runner.

### 11.3 Preserved current behavior

These assertions freeze current contracts that later work must not break accidentally, unless an approved decision replaces them:

- Half-open overlap: touching ends do not overlap.
- Timed layout is deterministic for the same inputs. Overlapping events split width. Dense identical starts keep 3 visible columns.
- Same-day clip uses local civil minutes. Overnight continuation clips to day start. Multi-day events produce a full middle day.
- Leap years, month length, and week-start keys follow current date helpers.
- Pager window length is 25. Recenter and stale-selection ignore helpers keep their current thresholds.
- Week and month grids include Sundays. Day-view construction currently excludes them.
- Slot snap is 60 minutes. Minutes inside an hour snap down. Out-of-window minutes clamp.
- Working-window membership, closed-day hours, free-interval subtraction, and provider-overlap detection match current helpers.
- Appointment schema version is 7. `patient_id` and `location_id` are optional on mobile. Locations have name fields only.
- Mobile push/pull appointment records currently allow nullable `PatientId`. Location records remain a flat name list.

### 11.4 Current defects characterized, not adopted as target

These tests fail if the current defective behavior changes before the replacement lands. They are not the approved target:

| Finding | Current assertion | Approved later target |
| --- | --- | --- |
| CAL-F-007 | Window queries filter `start_time` only; overnight continuation is omitted | Overlap queries (CAL-T-006) |
| CAL-F-008 | Clip and week ends use `N * 24h`; spring-forward 23:30 is 1350 elapsed minutes | Device-local midnight (CAL-T-005) |
| CAL-F-013 | Events fully outside working hours are dropped from the timed grid | Visible with distinction (CAL-T-007) |
| CAL-F-015 | Core apply SQL currently requires a patient GUID | Optional-patient Core apply (CAL-T-028) |
| CAL-F-017 | Mobile push copies start/end without an end-after-start invariant | Backend interval rejection (CAL-T-018) |
| CAL-F-021 | Week view initializes without the shared selected day | Selected-day identity (CAL-T-013) |
| CAL-F-022 | Day shell writes selection from the raw page event | Stale page events cannot change selection (CAL-T-010, CAL-T-013) |
| CAL-F-023 | Overflow `+N` has no `onPress` | Interactive overflow (CAL-T-017) |
| CAL-F-024 | Snap interval is 60 minutes | Configurable snap (CAL-T-027) |
| CAL-F-025 | Add-patient allows 02:00–03:00; form and quick-add block out-of-hours | Identical validation (CAL-T-016) |
| CAL-F-033 | Location schema/contracts have no hierarchy fields | Schema, sync, and resource UI (CAL-T-023/029/030) |
| CAL-F-034 | Day view coerces Sunday to Monday and builds a Sunday-free window | Sunday-inclusive day view (CAL-T-010) |
| Month map | Overnight continuation is absent on the next day | Cross-day month chips (CAL-T-011) |
| Create record | `createAppointment` copies start/end without an interval check | Shared invalid-interval reject (CAL-T-016, CAL-T-018) |

`snapMinutesToGrid` already accepts a snap argument. The current default remains 60. That helper capability is not configurable product behavior.

### 11.5 Coverage gaps

- No React Native component, gesture, or E2E tests.
- CAL-F-021, CAL-F-022, and CAL-F-023 are characterized by source inspection, not by mounted views.
- Appointment query predicates are characterized by source inspection and a start-only replica. Live Watermelon observers and cache races are untested.
- Pager remount, blank pages, and keep-alive view switching are unverified on device (CAL-T-003, CAL-V-002, CAL-V-003, CAL-V-008).
- Core apply of patient-less appointments is SQL-text confirmed and runtime unverified (CAL-V-005).
- Backend interval validation and scheduling-rule tests do not exist yet.
- No calendar-driven reschedule payload tests exist in the sync service.
- No performance, memory, or subscription-bound measurements were taken.

### 11.6 Future regression tests required when behavior changes

When a later task replaces a characterized defect, add target tests and retire the current-defect assertions in the same change:

1. Overlap query returns an appointment that starts before the window and ends inside it.
2. Day and week ends equal the next device-local midnight on DST days.
3. Out-of-hours appointments remain in layout with distinction.
4. Sundays are reachable in day view.
5. Form, quick-add, add-patient, and later drag/resize share one validation set, including out-of-hours policy.
6. Invalid intervals are rejected on mobile create and backend push.
7. Optional patients persist without a fake patient after CAL-T-028.
8. Overflow `+N` is pressable and lists hidden appointments.
9. Snap uses the configured interval.
10. Kept-alive view switches preserve the selected day; stale page events do not write selection.
11. Month view shows continuation chips for overnight and multi-day appointments.
12. Hierarchical location fields appear only after verified Core columns exist.

Legacy characterization must stay green until those replacements are authorized and landed.

## 12. CAL-T-003 performance baseline procedure

Date prepared: 2026-12-31. Instrumentation corrected: 2026-12-31. PERF-001 and PERF-006 follow-up: 2026-12-31. Branch: `feature/calendar-improvements`. This section is a measurement procedure. It is not a completed device campaign. No JS/UI FPS, memory, blank-page, hitch, or latency numbers are recorded here.

### 12.1 Status of device findings

| ID | Lead | CAL-T-003 status |
| --- | --- | --- |
| CAL-F-001 | Sliding pager remount | Procedure ready. Device unverified. |
| CAL-F-002 | Empty pager children / blank destination | Procedure ready. Device unverified. |
| CAL-F-003 | Week/day mount index lag | Procedure ready. Device unverified. |
| CAL-F-004 | JS-thread axis lock | Procedure ready. Device unverified. |
| CAL-F-005 | Independent vertical scrollers | Procedure ready. Device unverified. |
| CAL-F-006 | Deferred subscriptions during drag | Procedure ready. Device unverified. |
| CAL-F-010 | Kept-alive inactive views | Procedure ready. Device unverified. |
| CAL-F-021 | Keep-alive selected-day desync | Procedure ready. Device unverified. |
| CAL-F-022 | Stale day-page selection write | Procedure ready. Device unverified. |
| CAL-V-001 | Chunky vertical scrolling | Unverified on device |
| CAL-V-002 | Blank pages during rapid navigation | Source confirmed; device unverified |
| CAL-V-003 | Date jumps / recenter / stale selection | Source confirmed; device unverified |
| CAL-V-004 | Momentum inconsistency | Unverified |
| CAL-V-008 | Kept-alive view switch desync | Source confirmed; device unverified |

Do not mark any of these passed without a completed results template and attached traces.

### 12.2 Available tools in the current stack

No new dependency was added. Use only tools already available to this Expo 57 / React Native 0.86 / Hermes app:

| Tool | Build type | What it can measure |
| --- | --- | --- |
| Expo / React Native development menu: Toggle performance monitor | Development build | RAM, JS heap, view counts, JS FPS, UI FPS |
| React Native DevTools Profiler, Memory, Components | Development build | JS profile, heap snapshot, mounted tree |
| Explicitly enabled CAL-T-003 overlay | Development build, or a release-like build compiled with `EXPO_PUBLIC_CALENDAR_PERFORMANCE_BASELINE=1` | Keep-alive views, calculated pager radius, actual page-content mounts, loaded cache keys, live appointment subscriptions, JS frame-gap probe, selected-day timestamps, fixture seed/clear |
| Screen recording | Development or release-like | Blank frames, date jumps, destination content latency, diagonal arbitration, view-switch desync |
| Android Studio Profiler / Perfetto, `adb shell dumpsys gfxinfo`, `adb shell dumpsys meminfo` | Release-like preferred | UI frames, dropped frames, native memory |
| Xcode Instruments: Time Profiler, Core Animation, Allocations | Release-like preferred | UI/JS CPU, frame pacing, memory |
| `npx expo start --no-dev --minify` | Local production-mode JS | Confirms release-like JS behavior after a native rebuild |

Document 06 requires release-like builds for acceptance measurements. Development tools are for counters and diagnosis. React Native profiling guidance also requires Development Mode off for frame measurements.

The locked cache hooks `useMonthAppointmentsCache.ts` and `useWeekAppointmentsCache.ts` were not edited. Loaded cache keys include the soft-cache window and are not the live observer count. Live appointment subscriptions are counted by wrapping `collection.query` on the active clinic database only. `Query.prototype` is not patched. The original observable object is preserved, including `pipe`. The probe installs only when measurement tooling is enabled and a measurement session is active, and it uninstalls with that session.

Frame gaps are aggregated outside React state and published to the overlay once per second.

### 12.3 Synthetic datasets

Use an isolated clinic that contains no untracked appointments. Confirm isolation in the overlay before seeding. Fixtures are local-only Watermelon rows inserted as `_status: synced`. Exclusion is verified with WatermelonDB `fetchLocalChanges`, `hasUnsyncedChanges`, and `synchronize()`, which is the same local change-set pipeline used by clinic sync. Identities are stored in a per-clinic registry and cleared only by those IDs, including tombstones left by a soft-delete. Subject text is display-only. While the measurement overlay is mounted, a write guard rewrites edited fixtures back to `_status: synced` and permanently removes soft-deleted fixtures so those writes cannot enter `created`, `updated`, or `deleted`. Keep the measurement device offline after seeding: a later pull can replace synced local-only rows that are absent from the server. The same generator and seed path are used for development and for release-like measurement builds.

| Dataset | Window | Per-day contents |
| --- | --- | --- |
| Sparse | 14 days from the selected day | 0–3 appointments; day offset `n` gets `n % 4` rows |
| Typical | 14 days from the selected day | 12–20 appointments, mixed 30/45/60 minute durations, two overlaps at 10:00 and 10:15 |
| Dense | 14 days from the selected day | 40 appointments, including 8 identical 09:00–10:00 starts and nested 09:15 overlaps |
| Overnight | 14 days | One 22:00–01:00 appointment |
| Multi-day | 14 days | One appointment spanning more than two local days |
| Out-of-hours | 14 days | 05:00 and 22:30 appointments |
| DST | 14 days | 00:30 and 23:30 appointments |
| Large history | 730 days | Sparse `n % 4` density |
| Campaign | 14 days | Typical density plus overnight, multi-day, out-of-hours, and DST rows |

Generator: `buildCalendarPerformanceFixture.ts`, with optional `dayCount`. Seed and clear: overlay buttons after `confirm isolated`. Multi-provider, hierarchical location, and permission datasets remain blocked by missing contracts.

The builder is deterministic, so development and release-like campaigns can load equivalent rows from the same dataset name and anchor day.

### 12.4 Build and installation

Work from `mobile-app/`. Use Node `24.22.1` and `npm ci`. Record git SHA before building.

This project uses `expo-dev-client`. Expo Go is not a valid measurement host.

Development build, local:

```bash
npx expo run:android --device
npx expo run:ios --device
```

Windows can compile Android. iOS device builds require macOS and Xcode. For a physical iPhone, `app.json` must contain a unique `ios.bundleIdentifier` before the device build.

Development build, EAS:

```bash
eas build --platform android --profile development
eas build --platform ios --profile development
```

Release-like internal build for FPS, memory, and hitch traces. To seed the same fixtures on that build, compile with `EXPO_PUBLIC_CALENDAR_PERFORMANCE_BASELINE=1`. Store production builds must omit that flag.

```bash
eas build --platform android --profile preview
eas build --platform ios --profile preview
npx expo run:android --device --variant release
npx expo run:ios --device --configuration Release
```

Install the APK with `adb install -r <apk>`. Install the iOS build from the EAS URL, Xcode, or Apple Configurator. Pair the device to the isolated clinic, sign in as a synthetic provider, and confirm at least one location exists before seeding.

Warm-up: open Schedule, visit month, week, and day once, return to the view under test, wait until destination content is populated, then start recording.

### 12.5 Profiling and scenario procedure

Run every scenario three times on each physical device in section 5. Repeat the sparse, typical, and dense datasets. Capture:

1. Horizontal rapid fling: 30 consecutive week flings, then reverse. Also fling 5+ pages in month, week, and day.
2. Blank destination pages: during a 2+ page fling, record whether the destination is empty before settle. Finding IDs: CAL-F-002, CAL-F-003, CAL-V-002.
3. Unexpected date jumps: compare settled date with the expected date after fling, recenter, reverse, and jump-to-today. Finding IDs: CAL-F-001, CAL-F-022, CAL-V-003.
4. Vertical scrolling hitches: fling the timed grid vertically in week and day. Finding IDs: CAL-F-004, CAL-F-005, CAL-V-001.
5. Diagonal gesture arbitration: start a diagonal pan on the timed grid and record whether horizontal or vertical wins. Finding ID: CAL-F-004.
6. Month/week/day switching: visit each view, switch among them, and record whether the selected day is preserved. Finding IDs: CAL-F-010, CAL-F-021, CAL-V-008.
7. JS and UI frames: development performance monitor plus release-like native traces. Record min JS FPS, min UI FPS, and dropped frames.
8. Memory: record RAM/JS heap from the performance monitor in development, and native memory from Instruments or `dumpsys meminfo` after 50 navigations on a release-like build.
9. Mounted calendar pages: from the overlay, record calculated radius pages (`calc`) and actual content mounts (`mount`). Empty children remain `pageCount - calculatedMountedPages`.
10. Active appointment subscriptions: record overlay `subs`. Record loaded cache keys separately. Do not treat cache-key count as observer count.
11. Destination content loading latency: from screen recording, measure milliseconds from first destination frame to first visible appointment content. Also note CAL-F-006 if the grid stays empty until drag idle + 200 ms.

Store each trace with device, OS, refresh rate, SHA, dataset, build type, and scenario number.

### 12.6 Manual testing checklist

- [ ] Isolated clinic with no untracked appointments, synthetic provider, at least one location
- [ ] Overlay isolation confirmed; device kept offline after seeding
- [ ] SHA, device, OS, refresh rate, and build type recorded
- [ ] Development build installed for overlay counters
- [ ] Release-like measurement build compiled with the baseline flag if fixture seeding is required
- [ ] Store production build omits `EXPO_PUBLIC_CALENDAR_PERFORMANCE_BASELINE` and does not mount the overlay
- [ ] Overlay enabled only for setup and readout, then hidden before gesture recording
- [ ] Required datasets seeded and later cleared by tracked identities
- [ ] Month, week, and day warmed
- [ ] Rapid fling, blank pages, and date jumps recorded
- [ ] Vertical hitch and diagonal pan recorded
- [ ] Month/week/day switch recorded
- [ ] JS/UI FPS, memory after 50 navigations, calculated pages, actual mounts, cache keys, live subscriptions, and destination latency recorded
- [ ] CAL-F-001–006, CAL-F-010, CAL-F-021, CAL-F-022 marked confirmed, not reproduced, or blocked
- [ ] No measurement invented for an unrun device

### 12.7 Results template

Copy one block per device / dataset / build type.

```
CAL-T-003 results
Date:
Tester:
SHA:
Device:
OS:
Refresh rate:
Build type: development | release-like
Dataset: sparse | typical | dense | overnight | multiDay | outOfHours | dst | largeHistory | campaign
Clinic: isolated synthetic
Network: offline after seed

Scenario | Finding IDs | Runs | Blank frames | Date jumps | Min JS FPS | Min UI FPS | Dropped frames | Destination latency ms | Calculated pages | Actual mounts | Loaded cache keys | Live subscriptions | Memory | Notes
Rapid fling | CAL-F-001 CAL-F-002 CAL-F-003 CAL-V-002 CAL-V-003 | 3 |  |  |  |  |  |  |  |  |  |  |  |  |
Vertical scroll | CAL-F-004 CAL-F-005 CAL-V-001 | 3 | n/a | n/a |  |  |  | n/a |  |  |  |  |  |  |
Diagonal pan | CAL-F-004 | 3 | n/a | n/a |  |  |  | n/a |  |  |  |  |  |  |
View switch | CAL-F-010 CAL-F-021 CAL-V-008 | 3 |  |  |  |  |  |  |  |  |  |  |  |  |
50 navigations memory | CAL-F-010 | 1 | n/a | n/a | n/a | n/a | n/a | n/a |  |  |  |  |  |  |

Finding verdicts
CAL-F-001: confirmed | not reproduced | blocked
CAL-F-002: confirmed | not reproduced | blocked
CAL-F-003: confirmed | not reproduced | blocked
CAL-F-004: confirmed | not reproduced | blocked
CAL-F-005: confirmed | not reproduced | blocked
CAL-F-006: confirmed | not reproduced | blocked
CAL-F-010: confirmed | not reproduced | blocked
CAL-F-021: confirmed | not reproduced | blocked
CAL-F-022: confirmed | not reproduced | blocked

Trace files:
Unrun items:
```

### 12.8 CAL-T-003 preparation results

| Check | Outcome |
| --- | --- |
| Physical Android device in this environment | Not available. |
| Physical iOS device in this environment | Not available. Host is Windows. |
| Device measurements | None taken. |
| PERF-001 | Seeded fixtures produced an empty appointments change set from `fetchLocalChanges`. `hasUnsyncedChanges` was false. `synchronize()` did not call `pushChanges`. An unguarded edit entered `updated`. With the overlay write guard, edit and `markAsDeleted` left the change set empty. Clear removed tracked live rows and tombstones. A second clinic with an untracked appointment was refused and left unchanged. |
| PERF-006 | `Query.prototype.observe` and `observeWithColumns` stayed unmodified. Appointment `observeWithColumns` kept `pipe` and `subscribe`. Counters rose on subscribe and returned to 0 on unsubscribe. Subscribe throw and observer `error` did not leak the count. Uninstall restored the original `collection.query`. With the baseline flag unset and `__DEV__` false, install was a no-op. |
| Production inactivity | Overlay, write guard, and subscription probe run only when `__DEV__` is true or `EXPO_PUBLIC_CALENDAR_PERFORMANCE_BASELINE` is enabled. |
| Locked cache hooks | Unchanged. |
| Remaining limitations | Keep the device offline after seeding. Pull can still replace local-only synced rows. Write-guard protection requires the measurement overlay to be mounted, and it restores fixtures in the write that follows the original mutation. Node LokiJS tests are not SQLCipher device runs. |
| `npm run check` in `mobile-app` | Exit 0 on Node `24.22.1`. `typecheck`, `lint:ci` (0 errors, 0 warnings, 4 suppressed), `check:architecture`, `check:naming`, `check:responsibilities` (176 accepted ceilings, 0 new, 0 metric regressions), `check:baseline-integrity`, `test:validation` (69 passed), `test:hardening` (`calendarPerformanceSyncIsolation.test.ts` and `calendarPerformanceSubscriptionProbe.test.ts` passed; `hardening: all mobile unit tests passed`), and `i18n:check` all exited 0. |
| `npm run check:ci` | Deterministic gates passed. `audit:ci` exited 1. See ISSUE-032. No dependency or lockfile change. |

### 12.9 Physical-device campaign

1. Use an isolated clinic, synthetic provider, and one location. Keep the device offline after seeding.
2. Install a development build, or a release-like build compiled with `EXPO_PUBLIC_CALENDAR_PERFORMANCE_BASELINE=1`. Store builds omit that flag.
3. Open Schedule, tap `CAL-T-003`, confirm isolation, seed one dataset, hide the overlay, then run section 12.5 three times.
4. Record overlay `calc`, `mount`, cache keys, and `subs` separately. Do not invent FPS, memory, or latency numbers.
5. Clear fixtures by tracked IDs before leaving the clinic. Copy section 12.7 for each device, dataset, and build type.

CAL-T-004 remains unauthorized until physical-device results are recorded and the maintainer approves.
