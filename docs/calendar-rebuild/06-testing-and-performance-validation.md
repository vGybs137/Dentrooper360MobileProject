# Document 06 — Testing and Performance Validation

| Field | Value |
| --- | --- |
| Status | CAL-T-002 characterization complete. No performance measurements were taken. |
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
