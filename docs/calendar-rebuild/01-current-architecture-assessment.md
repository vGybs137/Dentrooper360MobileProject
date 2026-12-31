# Document 01 — Current Architecture Assessment

| Field | Value |
| --- | --- |
| Status | Investigation complete. CAL-T-001 architecture finalization recorded approved decisions. Implementation is not authorized. |
| Baseline | Source assessment `6df877c74003718097d11a46319521c45e18cf98`. Documentation HEAD at finalization start: `bee8d1e02c306d997c36e68f1a753ace129b1ee6`. |
| Scope | Calendar UI, scheduling, appointment lifecycle, mobile data, backend sync, Windows sync |
| Runtime verification | Not performed. CAL-T-003 prepared the measurement procedure. Physical-device profiling is still required before any performance claim. |

This evaluation is a subsystem investigation of calendar, scheduling, and appointment handling. It is not exhaustive of the entire monorepository. Files that were not line-reviewed are listed in the coverage manifest.

## 1. Repository baseline

| Check | Result |
| --- | --- |
| Worktree | `D:/Dentrooper360-calendar` |
| Branch | `feature/calendar-improvements` |
| Tracking | `origin/feature/calendar-improvements` after the documentation commit |
| HEAD at CAL-T-001 start | `bee8d1e02c306d997c36e68f1a753ace129b1ee6` |
| Working tree | Documentation updates only during CAL-T-001 |
| Other worktrees | `D:/Dentrooper360MobileProject` on `feature/core-business-rules-integration`; `D:/Dentrooper360MobileProject-data-layer` marked prunable |

The implementation branch already exists and originates from `main`. No source files were modified during this investigation.

## 2. Source-code inventory

### 2.1 Mobile appointment and calendar surface

Owning feature: `mobile-app/src/features/appointments/`. Architecture policy states this feature owns calendar, schedule views, quick-add parsing, availability, and scheduling workflows.

| Area | Path | Role |
| --- | --- | --- |
| Route adapter | `mobile-app/src/app/(tabs)/schedule/index.tsx` | Thin Expo Router adapter to `ScheduleCalendarViews` |
| Appointment routes | `mobile-app/src/app/appointments/[id].tsx`, `search.tsx` | Details and search |
| View host | `screens/ScheduleCalendarViews.tsx` | Keeps visited month/week/day trees mounted; hides inactive layers with opacity 0 |
| Month view | `components/month-view/*` | Month pager, week-strip pager, day sheet, quick-add |
| Week view | `components/week-view/*` | Week pager, timed grid, day sheet |
| Day view | `components/day-view/*` | Day pager, timed grid; Sundays coerced to Monday |
| Locations | `core/database/models/Location.ts`, `schema.ts` `locations` | Flat multilingual names; no parent, type, active, or visible fields |
| Timed grid | `components/timed-grid/*` | Slot selection, now indicator, overflow chips |
| Session / pager hooks | `hooks/useVisibleMonth.ts`, `useVisibleWeek.ts`, `useVisibleDay.ts`, `usePagerPageState.ts`, `useWeekViewAxisLock.ts`, `useMonthCalendarSession.ts` | Windowing, remount keys, JS axis lock |
| Caches | `hooks/useMonthAppointmentsCache.ts`, `useWeekAppointmentsCache.ts` | Bounded Watermelon observers + soft cache |
| Layout | `utils/calendar/timed-event-layout/*`, `components/timed-grid/layoutDayColumnEvents.ts` | Overlap clusters, columns, overflow |
| Date helpers | `utils/calendar/*` | Day keys, week start, coordinate conversion |
| Writes | `hooks/useAddAppointmentForm.ts`, `services/createAppointment.ts`, `deleteAppointment.ts`, `quick-add/createMonthQuickAddAppointment.ts` | Local-first create/update/delete |
| Search | `hooks/useAppointmentSearch.ts`, `screens/AppointmentSearchScreen.tsx` | Provider-scoped search |
| Preferences | `state/schedulePreferencesStore.ts`, `state/calendarSelectionStore.ts`, `state/scheduleViewModeStore.ts` | View, week start, hour format, selected day |
| Public API | `features/appointments/index.ts` | Screens, create, prefetch, calendar date helpers |

Related surfaces outside the feature directory:

- `mobile-app/src/core/database/models/Appointment.ts`
- `mobile-app/src/core/database/schema.ts` (`appointments`, `provider_working_hours`)
- `mobile-app/src/core/database/performanceIndexes.ts` (`appointments_provider_start`)
- `mobile-app/src/core/sync/*` (generic pull/push; appointments are a synced table)
- `mobile-app/src/features/patients/*` add-patient appointment binding
- `mobile-app/src/features/recalls/*` linked appointment display
- `mobile-app/src/bootstrap/startup/prepareScheduleEntry.ts`

`react-native-calendars` is used by `AppointmentInlineCalendar.tsx` and `AppointmentSearchCustomRangeCalendar.tsx`. The main schedule does not use it.

### 2.2 Backend

There is no REST appointment CRUD API. Appointment persistence on the cloud clinic database is reached only through synchronization endpoints.

| Area | Representative paths |
| --- | --- |
| EF model | `backend-api/src/Clinic.Infrastructure/Persistence/Models/Appointment.cs` |
| EF config | `backend-api/src/Clinic.Infrastructure/Persistence/Configurations/AppointmentTableConfiguration.cs` |
| Mobile push | `Clinic.Infrastructure/Repositories/Sync/Mobile/Push/MobilePushSyncAppointmentRepository.cs` |
| Mobile pull | `Clinic.Infrastructure/Repositories/Sync/Mobile/Pull/MobilePullSyncAppointmentRepository.cs` |
| Core push | `Clinic.Infrastructure/Repositories/Sync/Core/Push/CorePushSyncAppointmentRepository.cs` |
| Core pull | `Clinic.Sync/Core/Pull/Tables/Appointments/CorePullAppointmentTableHandler.cs` |
| Contracts | `Clinic.Contracts/Sync/Mobile/Push/MobilePushAppointmentRecord.cs` and pull/core counterparts |
| Conflict | `Clinic.Sync/Mobile/Push/Helpers/MobilePushConflictHelper.cs` |

### 2.3 Windows synchronization service

| Area | Representative paths |
| --- | --- |
| Core apply | `sync-service/.../SqlCorePullAppointmentApplicator.cs` calls `SP_ApplyAppointmentSync` |
| SQL package | `sync-service/src/Dentrooper360SyncService.Wizard/sql/04_SP_ApplyAppointmentSync.sql`, `11_SP_ClaimPushAppointments.sql`, `29_TR_TB_Appointments_SyncPushOutbox.sql`, `55_SP_FirstSyncAppointments.sql` |
| Tests | `sync-service/tests/Dentrooper360SyncService.Tests/CorePullAppointmentTests.cs` |

SQL scripts were read. They were not executed against any Core database.

Appointment HTTP remains sync-only: `AuthController` and `SyncController`. There is no appointment REST CRUD. Core pull tables are persons, patients, and appointments (`CorePullTableMap.cs` lines 6–11; worker `SyncTableNames.CorePull` lines 21–26). Types and working hours travel Core → cloud → mobile, and mobile may write them to cloud, but they are not applied back to Core.

### 2.4 Location models and contracts

Core stores appointments against `TB_Appointments.OwnerKey`, which the apply procedure treats as numeric `TB_Location.Location_ID` (`04_SP_ApplyAppointmentSync.sql` lines 26–28, 250–258, 309). The current integration surface projects locations as a flat name list.

| Layer | Path | Fields present today |
| --- | --- | --- |
| Core claim | `07_SP_ClaimPushLocations.sql` lines 71–91 | `core_id`, `name_en`, `name_ar`, `name_fr`, audit timestamps. Delete when `Operation = 2`. |
| Core first-sync | `44_SP_FirstSyncLocations.sql` lines 32–44 | Same names. Pages every `TB_Location` row. No `Active` / `Visible` filter. |
| Core trigger | `25_TR_TB_Location_SyncPushOutbox.sql` lines 38–40 | Treats `Active` 1→0 as a delete outbox operation. This is the only repository evidence that `TB_Location.Active` exists. |
| Cloud EF | `Location.cs` lines 5–28; `LocationTableConfiguration.cs` | `id`, `core_id`, `name_en`, `name_ar`, `name_fr`, audit. No parent or type. |
| Core push payload | `CorePushLocationPayload.cs` | Names and identity only. |
| Mobile pull/push | `MobilePullLocationRecord.cs`, `MobilePushLocationRecord.cs` | Names only. |
| Watermelon | `schema.ts` lines 15–22; `Location.ts` | Names only. Form options load every local location (`useAppointmentFormOptions.ts` lines 88–91). |

Maintainer-supplied Core location fields that are **not** on the current claim, first-sync, cloud, or mobile contracts: `Parent_Location`, `LocationType`, `Visible`, `RecordStatus`, `SyncDate`. Agents did not query Core. Those names are recorded as integration inputs, not as a verified Core schema dump (REQ-038, REQ-039).

The hierarchy example supplied with CAL-T-001 uses `LocationType` values `Branch` and `Clinic`. It does not establish a dental-chair type or a separate chair table. Appointment location reassignment already exists as an `OwnerKey` update when `@CoreLocationId` is supplied (`04_SP_ApplyAppointmentSync.sql` lines 337–366). Apply checks that the location row exists. It does not check `Active`, `Visible`, type, or parent.

Locations are claimed before appointments (`CorePushTableHandlers.cs` lines 9–19). Mobile pull also sends locations before appointments (`MobilePullTableRegistry.cs` lines 7–16).

## 3. Dependency and responsibility map

```
Schedule route
  -> ScheduleCalendarViews (presentation host; keeps visited views mounted)
      -> Month/Week/Day calendars (PagerView + timed grids)
          -> viewport hooks (selected index, window recenter, remount key)
          -> appointment window caches (Watermelon observe)
          -> layout algorithms (pure functions)
          -> slot selection / add-appointment store
      -> AddAppointmentSheet / QuickAdd / DayEventsSheet
          -> Watermelon write + requestSync
              -> core/sync pull/push
                  -> backend mobile sync
                      -> clinic SQL
                          -> Windows service <-> Core SQL (Core-authoritative)
```

Current ownership is mixed:

- Calendar presentation, viewport, gesture locking, and appointment window caching live in the same feature.
- Date helpers, layout, and Watermelon queries are reasonably separated as files, but pager remounting, cache pauses, and JS gesture locking are coupled to the same interaction loop.
- Scheduling validation is concentrated in the add-appointment form and quick-add. The calendar renderer does not own persistence, but the form hook performs both validation and writes.
- Backend appointment handling is sync-table handling, not a scheduling domain service. Working-hour and overlap rules are mobile-side only.

## 4. Existing data flows

### 4.1 Calendar navigation

1. User swipes a `react-native-pager-view` page.
2. `onPageSelected` updates the selected index.
3. If the index is within `PAGER_RECENTER_EDGE` (2) of either end of a 25-page window, the window recenters and `key={windowKey}` remounts the pager.
4. After remount, `PAGER_RECENTER_IGNORE_MS` (150) ignores non-center `onPageSelected` events.
5. Only pages within render radius 1 of `pageIndex` mount a real grid. Other pager children are empty `View`s.

Month view additionally maps `onPageScroll` through Reanimated `runOnJS` so header and mount index can follow scroll progress. Week and day views update `pageIndex` only on `onPageSelected`.

### 4.2 Appointment reads

1. Startup calls `prepareScheduleAppointments()` which prefetches month ±1 and week ±1 for the signed-in provider.
2. Visible month/week caches seed from that snapshot.
3. Each cache observes Watermelon queries filtered by `provider_id` and `start_time` range.
4. While the pager `isDragging` flag is true, new subscriptions are queued. After idle, a 200 ms timer flushes pending loads.
5. Soft cache retains ±6 months/weeks. Live observers retain ±1.

### 4.3 Appointment writes

Create: form or quick-add -> `database.write` -> status `New` -> `requestSync()`.

Update: form finds the record, rejects edits of another provider's appointment, writes changed fields -> `requestSync()`.

Delete: `markAsDeleted()` -> `requestSync()`. Backend maps this to status `Deleted` and a tombstone.

There is no dedicated status-transition UI. Status is stored and displayed as a string; create always writes `New`.

### 4.4 Synchronization

Mobile pull applies appointment rows into WatermelonDB. Mobile push sends created/updated/deleted rows. Backend rejects a mobile push if `LastModifiedAt > lastPulledSince` (`MobilePushConflictHelper`). Core remains authoritative through the Windows service apply/claim path. The calendar rebuild must preserve this policy.

## 5. Current behavioral contracts

These are observed implementation contracts, not approved product requirements.

| Contract | Current behavior |
| --- | --- |
| Views | Month, week, day |
| Selected day | Stored in `calendarSelectionStore`. Month week-strip follows it. Kept-alive week/day/month pagers can diverge (CAL-F-021). |
| Week start | Configurable; default 0 (Sunday) |
| Day view Sundays | Sunday selections coerce to the following Monday (`coerceDayViewDayKey`). CAL-D-008 now requires Sundays to remain available. |
| Hour grid | Provider working hours per weekday; week view uses an envelope of open days |
| Closed day | Day view shows a no-working-hours state; week columns shade closed days |
| Slot snap | Floor to 60 minutes (`TIMED_GRID_SLOT_SNAP_MINUTES = MINUTES_PER_HOUR`), clamped to working window minus default duration |
| Default duration | 15/30/45/60/90 minutes preference |
| Overlap display | Max 3 side-by-side events plus +N overflow |
| Month cell chips | Max 3 titles, then overflow |
| Working hours on save | Schedule form blocks outside hours. Add-patient appointment create does not (CAL-F-025). |
| Overlap on save | Warning in free-hours UI; submit is not blocked by overlap |
| Patient | Optional on mobile create |
| Location | Required on form submit |
| Ownership | Provider may edit own appointments only |
| Offline | Local Watermelon write, later sync |
| Tenant | Clinic database isolation + provider filter on schedule queries |
| Time | Device local `Date` / `dayjs`; no timezone engine |

## 6. Architectural weaknesses

### CAL-F-001 — Sliding PagerView window with keyed remount

- Severity: High
- Classification: Architectural weakness; confirmed source-level mechanism for blank pages and jumps. Runtime blank-frame confirmation still required.
- Evidence: `pagerWindow.constants.ts` lines 1–7; `useVisibleMonth.ts` lines 69–70, 196–203, 235–247; `useVisibleWeek.ts` lines 31–32, 78–86, 116–123; `useVisibleDay.ts` lines 26–27, 62–70, 101–108; `MonthCalendar.tsx` line 63; `WeekCalendar.tsx` line 181; `DayCalendar.tsx` line 75.
- Current implementation: A 25-page native pager recenters near the edges and remounts via React `key`. A 150 ms ignore window suppresses stale native events.
- Consequences: Recenter is a discrete remount, not continuous virtualization. Rapid swipes can land on empty children or a freshly remounted pager. The 150 ms timer is race suppression, not a deterministic viewport model.
- Calendar Kit comparison: Calendar Kit uses a bounded date range and a virtualized horizontal list. It does not remount the scroller to extend an unbounded window.
- Recommendation: Replace sliding-window remounting with a virtualized viewport whose items remain keyed by date identity.
- Verification: Rapid fling and edge-recenter tests on iOS and Android.
- Related task: CAL-T-010, CAL-T-011

### CAL-F-002 — Selected-index render radius leaves empty pager children

- Severity: High
- Classification: Architectural weakness; likely cause of blank pages during rapid horizontal navigation. Runtime confirmation required.
- Evidence: `schedule.constants.ts` lines 3–4, 83–87; `MonthPager.tsx` lines 66–103; `WeekCalendarPager.tsx` lines 137–158; `DayCalendarPager.tsx` lines 62–81; `MonthWeekPager.tsx` lines 94–121.
- Current implementation: PagerView always has 25 children. Only `abs(index - pageIndex) <= 1` mount content. Week/day `pageIndex` updates on settle, not during the gesture.
- Consequences: A multi-page fling can expose an empty child before `onPageSelected`. `offscreenPageLimit={1}` does not create content that React has not mounted.
- Calendar Kit comparison: Visible range is computed from scroll offset plus draw distance, and only those items are mounted as absolutely positioned children of a wide content view.
- Recommendation: Drive render window from viewport offset, with overscan, and keep date-keyed content mounted for every visible and overscan page.
- Verification: Fling across 2+ pages; capture whether destination content is present before settle.
- Related task: CAL-T-010

### CAL-F-003 — Week/day mount index lags the gesture

- Severity: High
- Classification: Architectural weakness.
- Evidence: `usePagerPageState.ts` lines 27–31; `WeekCalendarPager.tsx` lines 137–139; `DayCalendarPager.tsx` lines 62–64. Contrast `useVisibleMonth.ts` lines 148–180.
- Current implementation: Month view updates mount index from scroll progress. Week and day views wait for `onPageSelected`.
- Consequences: Neighbor pre-render depends on the previous settled index. Fast reversal or multi-page momentum can show an unrendered destination.
- Recommendation: One viewport model for all views, updated from scroll offset on the UI thread.
- Related task: CAL-T-010

### CAL-F-004 — JS-thread axis lock for nested scrolling

- Severity: High
- Classification: Architectural weakness; potential cause of chunky vertical scrolling. Runtime confirmation required.
- Evidence: `useWeekViewAxisLock.ts` lines 20–73; `WeekCalendarPager.tsx` lines 76–88, 181; `DayCalendarPager.tsx` lines 70–77, 101; `WeekTimeGrid.tsx` lines 253–274.
- Current implementation: Direction is decided in JS `onTouchMove` after 16 px slop. Vertical lock sets React state `pagerScrollEnabled`. Native nested scrolling flags are also set (`nestedScrollEnabled` on Android, `directionalLockEnabled` on iOS).
- Consequences: Gesture ownership crosses the JS bridge. State updates can interrupt an in-flight pan. Competing native pager and ScrollView recognizers remain.
- Calendar Kit comparison: One vertical ScrollView owns the timeline. Horizontal motion is a sibling list. Pinch/drag gestures are composed with Gesture Handler. There is no per-page vertical scroller.
- Recommendation: Native/UI-thread gesture arbitration; one vertical timeline scroller for week and day.
- Related task: CAL-T-012

### CAL-F-005 — Independent vertical scroll containers

- Severity: Medium
- Classification: Architectural weakness.
- Evidence: `WeekTimeGrid.tsx` lines 261–274; `DayTimeGrid.tsx` equivalent ScrollView; each rendered pager page mounts its own grid.
- Current implementation: Each week or day page owns a vertical ScrollView. Initial scroll-to-now runs on that page's `onContentSizeChange`.
- Consequences: Vertical offset is not a shared viewport. Remounting a page resets or re-runs initial scroll. Cross-page time alignment is incidental.
- Calendar Kit comparison: Shared `offsetY` on one vertical list.
- Recommendation: Preserve a single timeline offset across horizontal navigation.
- Related task: CAL-T-012, CAL-T-013

### CAL-F-006 — Deferred appointment subscriptions during drag

- Severity: High
- Classification: Architectural weakness; can present empty grids during navigation.
- Evidence: `useWeekAppointmentsCache.ts` lines 47–48, 182–195, 240–264, 283–295; `useMonthAppointmentsCache.ts` equivalent; `appointmentsWindowCache.constants.ts` line 2.
- Current implementation: While `isDragging` is true, new week/month observers are queued. After idle, loads wait 200 ms. Observe errors are swallowed.
- Consequences: Rapid navigation can show cached or empty maps until settle + delay. Empty maps are indistinguishable from a truly empty day unless prefetch/soft cache still holds the key.
- Recommendation: Prefetch by viewport identity without pausing correctness-critical reads on the gesture path. Keep subscriptions bounded, but do not hide data behind arbitrary delays.
- Related task: CAL-T-014

### CAL-F-007 — Range queries miss appointments that overlap a window without starting in it

- Severity: High
- Classification: Confirmed source-code defect for any appointment whose start is before the queried window and whose end intersects it.
- Evidence: `useWeekAppointmentsCache.ts` lines 149–158; `useMonthAppointmentsCache.ts` lines 152–168; `prefetchScheduleAppointments.ts` lines 99–124; `useDayFreeHours.ts` lines 76–82; `useAppointmentSearch.ts` lines 64–68.
- Current implementation: Queries use `start_time >= windowStart AND start_time < windowEnd`. Week and day maps can clip an event onto later days (`buildWeekDayMap.ts` lines 30–39; `clipEventToDay.ts`), but the record is never loaded if it started before the window.
- Month map (`buildMonthDayMap.ts` lines 19–21) buckets only by start day, so continuation days are not represented even if the record is loaded.
- Consequences: Overnight or multi-day appointments can disappear from later days, free-hour calculations, and search ranges.
- Whether such appointments exist in production is a business question (CAL-D-004). The query contract is still incomplete for interval overlap.
- Recommendation: Query interval overlap (`start_time < windowEnd AND end_time > windowStart`) and segment events across days.
- Related task: CAL-T-006, CAL-T-014

### CAL-F-008 — Fixed 24-hour millisecond arithmetic on local days

- Severity: Medium
- Classification: Confirmed source-code defect in DST-observing locales; latent elsewhere.
- Evidence: `useWeekAppointmentsCache.ts` lines 149–150; `prefetchScheduleAppointments.ts` lines 114–115; `clipEventToDay.ts` lines 16–17; `useDayFreeHours.ts` line 61.
- Current implementation: Day and week ends are computed as start plus `N * 24 * 60 * 60 * 1000`. `addDays` uses calendar `setDate`, which is DST-safe. The two approaches disagree on transition days.
- Consequences: Appointments near local midnight on a DST boundary can be assigned to the wrong query window or clip range.
- Calendar Kit comparison: Luxon `plus({ days: 1 })` and `startOf('day')`.
- Recommendation: Calendar-day arithmetic for all window bounds.
- Related task: CAL-T-005

### CAL-F-009 — No timezone or DST engine

- Severity: Medium
- Classification: Architectural weakness.
- Evidence: Repository search for `timezone` / `timeZone` / `DST` in `ts/tsx/cs` returned no matches. Mobile uses `new Date(year, month, day)` and `dayjs` local formatting.
- Current implementation: Device local time is the only calendar zone. Backend stores `DateTimeOffset`. Core apply converts to clinic wall clock via `SWITCHOFFSET(..., SYSDATETIMEOFFSET())` (`04_SP_ApplyAppointmentSync.sql` lines 20–23, 84–85).
- Consequences: Travel, mismatched device/clinic zones, and DST are implicit. A coordinate engine must define the authoritative zone.
- Recommendation: Define clinic-local civil time as the scheduling zone unless stakeholders require otherwise (CAL-D-003).
- Related task: CAL-T-005

### CAL-F-010 — Visited calendar views remain mounted

- Severity: Medium
- Classification: Potential performance and memory risk.
- Evidence: `ScheduleCalendarViews.tsx` lines 27–41, 83–98.
- Current implementation: Once a view is opened, it stays mounted and is hidden with opacity 0. Each view can own pagers, caches, and subscriptions.
- Consequences: Memory and observer growth after visiting month, week, and day. Hidden trees can still subscribe.
- Recommendation: Keep selection state, unmount inactive heavy view trees, or share one engine instance across views.
- Related task: CAL-T-013

### CAL-F-011 — Month view maintains two pagers

- Severity: Medium
- Classification: Architectural weakness.
- Evidence: `MonthCalendar.tsx` lines 62–101; `useMonthCalendarSession.ts` lines 87–92, 130–141.
- Current implementation: Full month pager and week-strip pager coexist. Opening the day sheet freezes the month cache snapshot.
- Consequences: Dual window state, dual remount keys, and cache freeze logic exist to hide races during sheet animation.
- Recommendation: One month engine with a derived week-strip presentation, not two independent pagers.
- Related task: CAL-T-011

### CAL-F-012 — Overlap clustering is O(n²)

- Severity: Low
- Classification: Potential performance risk for dense days.
- Evidence: `buildOverlapClusters.ts` lines 35–40.
- Current implementation: Pairwise overlap union-find. Column assignment is greedy leftmost. Overflow selection is deterministic.
- Calendar Kit comparison: Sorted packing; also not proven linear, but operates on a visible date window after filtering.
- Recommendation: Keep deterministic output; replace pairwise clustering with a sweep if profiling shows cost. Do not change visual contracts without approval.
- Related task: CAL-T-007

### CAL-F-013 — Layout clips events outside working hours

- Severity: Medium
- Classification: Confirmed source behavior. Product intent requires confirmation.
- Evidence: `layoutDayColumnEvents.ts` lines 56–65; `clipEventToWorkingWindow.ts`.
- Current implementation: Events that do not intersect the day's working window are omitted from the timed grid.
- Consequences: An appointment saved before hours changed, or created through a path that skipped hour validation, can be invisible on the grid while still existing in search/details.
- Recommendation: Render out-of-hours appointments in a defined overflow band, or block such records consistently. Requires CAL-D-005.
- Related task: CAL-T-007

### CAL-F-014 — Form overlap is informational

- Severity: Medium
- Classification: Existing business-rule gap; not a newly invented rule.
- Evidence: `useAddAppointmentForm.ts` lines 150–157, 284–286; `AppointmentDayFreeHoursInfo.tsx` lines 33–51.
- Current implementation: Outside hours blocks save. Overlap only warns.
- Consequences: Overbooking policy is implicit. A drag-reschedule feature would need an explicit policy (CAL-D-001).
- Related task: CAL-T-016

### CAL-F-015 — Mobile allows appointments without a patient; Core apply requires one

- Severity: High
- Classification: Confirmed contract inconsistency. Runtime Core apply failure is unverified in this investigation.
- Evidence: `useAddAppointmentForm.ts` lines 277–281, 323–333 (patient optional); `MobilePushAppointmentRecord.cs` line 14 (`PatientId` nullable); `CorePushAppointmentPayloadValidator.cs` line 17 (patient optional); `04_SP_ApplyAppointmentSync.sql` lines 109–117 (`@MobilePatientGuid` required); `SqlCorePullAppointmentApplicator.cs` line 54.
- Consequences: A locally valid appointment without a patient can fail Core apply. Calendar rebuild must not silently change this contract.
- Recommendation: Stakeholder decision CAL-D-006. Until then, preserve current mobile and backend behavior and document the Core limitation.
- Related task: CAL-T-018

### CAL-F-016 — Mobile push silently drops invalid optional foreign keys

- Severity: Medium
- Classification: Confirmed source behavior.
- Evidence: `MobilePushSyncAppointmentRepository.cs` lines 191–215.
- Current implementation: Missing patient/type/location IDs become null. Missing provider throws.
- Consequences: A corrupted local row can sync as a stripped appointment. Core push at least records a warning when clearing optional lookups.
- Recommendation: Preserve current backend policy unless a dedicated integrity task is approved.
- Related task: CAL-T-018

### CAL-F-017 — No backend scheduling validation

- Severity: Medium
- Classification: Architectural weakness.
- Evidence: Mobile push `ApplyValues` copies start/end/status without checking `end > start`, working hours, or overlap. Core validator requires start/end presence only.
- Consequences: Invalid intervals can persist if a client bypasses the form. Drag-reschedule must not rely on UI-only validation.
- Recommendation: Add server-side interval invariants only with approval, because this is a contract/behavior change (CAL-D-007).
- Related task: CAL-T-018

### CAL-F-018 — Calendar unit tests are incomplete and some are not in `test:hardening`

- Severity: Medium
- Classification: Test-coverage gap. Characterization coverage landed in CAL-T-002.
- Evidence at investigation: Tests existed for pager window, month layout, quick-add, overlap, assignColumns, layoutTimedDayColumn, scheduleEvents. `run-hardening-tests.mts` included pagerWindow, monthViewLayout, parseQuickAdd, and scopeDefaultLocation, but not the timed-event-layout tests or `scheduleEvents.test.ts`.
- Consequences at investigation: Layout regressions could pass `npm run check`.
- CAL-T-002 result: Existing omitted calendar tests and new characterization suites now run in `test:hardening`. Remaining gaps are listed in Document 06 section 11.
- Related task: CAL-T-002

### CAL-F-019 — No gesture, pager, or device performance tests

- Severity: High
- Classification: Test-coverage gap.
- Evidence: No component, E2E, or gesture tests for calendar navigation. Calendar Kit's own `__tests__/index.test.tsx` is `it.todo('write a test')`.
- Recommendation: Document 06 defines the missing matrix. Do not claim smoothness from source review.
- Related task: CAL-T-003, CAL-T-020

### CAL-F-020 — Accessibility covers labels, not calendar navigation alternatives

- Severity: Medium
- Classification: Partial implementation.
- Evidence: Day cells, event blocks, slot layer, and overflow chips have labels. There is no documented keyboard/screen-reader path for paging, drag-reschedule, or pinch zoom. Those gestures do not exist yet. The overflow chip has a label but no press handler (CAL-F-023).
- Recommendation: Requirements in Document 03.
- Related task: CAL-T-017

### CAL-F-021 — Kept-alive week and day views can ignore the shared selected day

- Severity: High
- Classification: Confirmed source-code defect against the shared-selection contract. Runtime reproduction still required.
- Evidence: `ScheduleCalendarViews.tsx` lines 27–41, 83–98 keep visited views mounted at opacity 0. `WeekCalendar.tsx` line 44 calls `useVisibleWeek(weekStartsOn)` with no selected-day argument. `useVisibleWeek.ts` lines 51–59 initialize from today. `useVisibleDay.ts` lines 73–83 return early when the incoming selected day is already inside the current window, without moving `pageIndex`. `useMonthCalendarSession.ts` lines 44, 168–171 sync the month week-strip to `selectedDayKey`, but there is no equivalent effect that moves the month pager when selection changes while month is hidden. `useVisibleMonth.ts` line 85 initializes from the month supplied by the session, which is `toYearMonth(new Date())` (`useMonthCalendarSession.ts` line 44).
- Current implementation: Month, week, and day trees stay mounted after first visit. Week view never recenters from `selectedDayKey`. Day view recenters only when the selected day is outside the 25-day window. Month week-strip follows selection; the month pager itself is not subscribed to later selection changes.
- Consequences: After switching month → week, or selecting a day in month and returning to a kept-alive week/day view, the visible pager date can disagree with the shared selected day and with day-sheet contents.
- Calendar Kit comparison: Calendar Kit keeps one visible date index and derives pages from that index. It does not keep three independent pager windows alive.
- Recommendation: One viewport identity per engine instance, restored from `calendarSelectionStore` on every view activation. Do not keep independent pager windows as competing sources of truth.
- Verification: Select a day in month view, switch to week and day without unmounting, assert the visible period matches the selected day. Repeat after keep-alive revisits.
- Related task: CAL-T-013

### CAL-F-022 — Day pager writes selection even when the viewport hook ignores a stale page event

- Severity: High
- Classification: Confirmed source-code defect. Runtime jump confirmation still required.
- Evidence: `DayCalendar.tsx` lines 60–68 call `onPageSelected(event)` and then unconditionally `selectCalendarDay(days[event.nativeEvent.position])`. `useVisibleDay.ts` lines 87–97 return without updating page state when `shouldIgnoreStalePagerSelection` is true during the 150 ms post-recenter window.
- Current implementation: The hook can ignore a native `onPageSelected` after remount, while the day shell still writes that ignored page's day key into the selection store.
- Consequences: A stale native event can change the shared selected day even though the day pager state did not accept the event. This is a concrete jump mechanism, additional to keyed remounting.
- Recommendation: Selection writes must use the accepted viewport identity, not the raw native event, after the hook has decided whether the event is current.
- Verification: Recenter the day window, emit or observe a non-center `onPageSelected` inside 150 ms, and assert selected day and visible day remain aligned.
- Related task: CAL-T-010, CAL-T-013

### CAL-F-023 — Timed-grid `+N` overflow chip is not actionable

- Severity: Medium
- Classification: Confirmed source-code defect / partial implementation of CAL-R-011.
- Evidence: `TimedGridOverflowChip.tsx` lines 58–69 render a `Button` with an accessibility label and no `onPress`. Week and day grids mount the chip at `WeekTimeGrid.tsx` line 389 and `DayTimeGrid.tsx` line 359.
- Current implementation: Overflow is visible and labeled. Pressing it does not open the hidden appointments.
- Consequences: Dense days hide events behind `+N` with no calendar-side path to inspect them except other surfaces such as the day sheet.
- Recommendation: Make overflow open a list of the hidden events, or classify the chip as a non-interactive indicator and document that limitation. Requires UX confirmation if the current non-interactive chip is accepted.
- Verification: Component test that press/activate reveals the overflow set.
- Related task: CAL-T-017

### CAL-F-024 — Slot snap is 60 minutes, not a 15-minute grid

- Severity: Medium
- Classification: Confirmed current contract. Earlier planning text that described 15-minute snap was incorrect.
- Evidence: `timedGridSlot.constants.ts` line 3 sets `TIMED_GRID_SLOT_SNAP_MINUTES = MINUTES_PER_HOUR`. `snapMinutesToGrid.ts` lines 10–17 floor to that interval and clamp to the working window minus default duration.
- Current implementation: Slot taps snap to hour boundaries. Default appointment durations still include 15/30/45/60/90 minutes, so a created appointment can be shorter than the snap interval, but the tapped start cannot land on `:15`, `:30`, or `:45`.
- Consequences: Configurable or finer snap is a product change, not a restoration of an existing 15-minute grid. Characterization tests must freeze 60-minute snap as current behavior.
- Recommendation: Preserve 60-minute snap unless CAL-D-013 approves a different interval.
- Verification: Unit test of `snapMinutesToGrid` at current constants.
- Related task: CAL-T-002

### CAL-F-025 — Add-patient appointment create skips the schedule form's working-hours block

- Severity: Medium
- Classification: Confirmed validation inconsistency. Whether add-patient must use the same hours rule requires CAL-D-022.
- Evidence: Schedule submit blocks outside hours (`useAddAppointmentForm.ts` lines 284–286). Add-patient gates require location, subject, and `end > start` only (`addPatientFormGates.ts` lines 29–34). `saveAddPatientForm.ts` lines 62–73 create the appointment without an hours check.
- Current implementation: The same appointment write can succeed from add-patient at a time the schedule form would reject.
- Consequences: Out-of-hours appointments can exist even though the calendar form treats hours as blocking. Combined with CAL-F-013, those rows can be invisible on the timed grid.
- Recommendation: Do not invent a new clinical rule. If CAL-D-022 requires parity, route add-patient through the same scheduling command as the calendar form.
- Verification: Attempt add-patient create outside working hours and compare with schedule-form rejection.
- Related task: CAL-T-015, CAL-T-016

### CAL-F-026 — Live mobile pull always applies full-clinic scope

- Severity: Medium
- Classification: Confirmed source behavior. Provider-panel filtering exists but is not selected by the live resolver.
- Evidence: `MobileSyncService.ResolveScope` lines 148–161 always return `MobileSyncScope.FullClinic`. `MobilePullSyncAppointmentRepository.cs` lines 36–46 and 75–77 contain panel filters that run only when scope is ProviderPanel. Calendar queries still filter `provider_id` locally (`useWeekAppointmentsCache.ts` lines 155–157; `useAppointmentDetails.ts` lines 86–89).
- Current implementation: The device receives other providers' appointments for the clinic. Schedule UI shows only the signed-in provider.
- Consequences: Local storage contains clinic-wide appointment rows. Multi-provider calendar views would already have local data, subject to CAL-D-009/CAL-D-015. Tenant isolation remains clinic-level.
- Recommendation: Preserve current FullClinic pull unless a later approved scope change is authorized. Document 06 must not assume live panel scoping.
- Verification: Inspect a pull response `appliedSyncScope` on a paired device; do not query Core.
- Related task: CAL-T-014, CAL-T-018

### CAL-F-027 — Delete command does not re-check provider ownership

- Severity: Low
- Classification: Defense-in-depth gap. Current details screen is still own-only at query time.
- Evidence: `useAppointmentDetails.ts` lines 86–89 query `id` and `provider_id`. `useAddAppointmentForm.ts` lines 307–308 reject edits of another provider. `deleteAppointment.ts` lines 8–15 mark deleted with no provider check. `useDeleteAppointment.ts` lines 38–50 delete `details.appointment`.
- Current implementation: A loaded details record is already provider-scoped, so the current screen path cannot delete another provider's appointment. The delete command itself trusts the caller.
- Consequences: Any future caller that obtains an appointment model without the details query could delete it.
- Recommendation: If command-layer writes are introduced (CAL-T-015), put the own-only check in the command, matching edit.
- Verification: Command unit test with a foreign `provider_id`.
- Related task: CAL-T-015

### CAL-F-028 — Mobile push stores appointment description without the 150-character EF limit

- Severity: Medium
- Classification: Confirmed source inconsistency.
- Evidence: `MobilePushSyncAppointmentRepository.cs` line 211 assigns `record.Description` unchanged. `AppointmentTableConfiguration.cs` lines 76–78 set max length 150. Core push truncates (`CorePushSyncAppointmentRepository.cs` line 336). Core apply rejects descriptions whose `DATALENGTH` exceeds 300 (`04_SP_ApplyAppointmentSync.sql` lines 150–155).
- Current implementation: A long local description can fail cloud persistence or later Core apply, depending on length and encoding.
- Consequences: Offline create/edit can appear successful locally and then fail on push.
- Recommendation: Align truncation or validation only with approval, because this is a contract/behavior change.
- Verification: Backend test with a 151-character description. Do not use production patient data.
- Related task: CAL-T-018

### CAL-F-029 — Core apply does not emit `CONFLICT`; the worker still branches on that code

- Severity: Medium
- Classification: Confirmed contract mismatch. Runtime Core apply remains unverified; agents must not execute Core SQL.
- Evidence: `CorePullAppointmentTableHandler.cs` lines 81–88 route `ErrorCode == "CONFLICT"` to the conflicts ack list. `04_SP_ApplyAppointmentSync.sql` lines 441–465 map failures to `RETRYABLE_LOCK`, `PATIENT_NOT_READY`, `VALIDATION_FAILED`, and similar codes. A search of the apply script found no `CONFLICT` token. Worker tests inject `CONFLICT` through a fake applicator (`CorePullAppointmentTests.cs`).
- Current implementation: Apply failures from the real procedure are acked as errors, not as Core conflicts. REQ-043/REQ-044 remain unimplemented as a Core decision on mobile push (`docs/audit/system-assessment.md` lines 379–380).
- Consequences: Calendar conflict UX cannot assume a Core `CONFLICT` code from this procedure.
- Recommendation: Preserve the current hop-local policy. Any Core-conflict UX is a separate approved sync task.
- Verification: Maintainer-run Core apply on a throwaway database; agents only read SQL and tests.
- Related task: CAL-T-018

### CAL-F-030 — Appointment types and working hours do not apply from cloud back to Core

- Severity: Medium
- Classification: Confirmed sync-surface limitation.
- Evidence: Core pull tables are persons, patients, appointments (`CorePullTableMap.cs` lines 6–11). Working hours and types have Core push/claim scripts and no apply SP. REQ-031 treats provider schedules as view-only on mobile.
- Current implementation: A replacement calendar can display synced hours and types. Editing them on device would not update Core.
- Consequences: Availability visualization can reuse pulled hours. An hours editor is out of scope unless a Core write path is approved.
- Recommendation: Keep hours and types view-only in the calendar rebuild.
- Related task: CAL-T-018

### CAL-F-031 — Core claim and first-sync withhold appointments whose provider is not a credentialed operateur

- Severity: Low
- Classification: Confirmed Core-side filter. Product impact unverified.
- Evidence: `11_SP_ClaimPushAppointments.sql` lines 52–73 claim deletes without the operateur filter, and claim create/update only when the provider is an operateur with login, role, and password. `55_SP_FirstSyncAppointments.sql` lines 41–59 apply the same operateur filter and do not exclude `Status = 'Deleted'`.
- Current implementation: Some Core appointments never reach cloud/mobile. First-sync can also emit rows whose Core status is Deleted if such rows still exist.
- Consequences: Mobile calendar completeness depends on Core provider credentialing. Deleted-status first-sync rows are a potential visibility defect if Core retains them.
- Recommendation: Do not change Core SQL in this rebuild. Record CAL-V-007 for maintainer verification.
- Verification: Maintainer reviews first-sync output; agents do not query Core.
- Related task: CAL-T-018

### CAL-F-033 — Location sync is a flat name list and cannot support hierarchical resource scheduling

- Severity: High
- Classification: Confirmed contract gap. Core column list beyond `Location_ID`, names, dates, and trigger-referenced `Active` is not verified from a Core schema dump.
- Evidence: Section 2.4. `schema.ts` lines 15–22; `07_SP_ClaimPushLocations.sql`; `44_SP_FirstSyncLocations.sql`; `Location.cs`.
- Current implementation: Mobile appointment forms list every synced location by localized name. There is no parent, type, branch filter, or resource column identity.
- Consequences: Treatment-room scheduling cannot be implemented on current contracts. Inventing a separate room or chair entity would duplicate Core's location table if that table is hierarchical.
- Recommendation: Extend the existing location contracts with verified Core fields. Do not add redundant room/branch entities. Chair representation remains CAL-D-025.
- Verification: Maintainer confirms Core `TB_Location` columns. Agents continue to read only the SQL package.
- Related task: CAL-T-023

### CAL-F-034 — Day view excludes Sundays

- Severity: Medium
- Classification: Confirmed current behavior. CAL-D-008 now requires Sundays to be included.
- Evidence: `coerceDayViewDayKey.ts` lines 8–13; `buildDayViewWindow.ts` lines 10–34.
- Recommendation: Remove Sunday coercion in the replacement day view. Characterization tests should freeze the current skip as legacy behavior.
- Related task: CAL-T-002, CAL-T-010

### CAL-F-035 — Core permission catalog is not available to the calendar

- Severity: High
- Classification: Confirmed authorization gap. REQ-060 is unmet. REQ-Q-017 remains open.
- Evidence: `MobileSyncAuthorizationService.IsPermissionAllowed` returns true for any authenticated principal (`ISSUE-013`). Seeded roles are Reception, Admit, Admin, and Provider (`RoleTableConfiguration.cs` lines 40–68). Desktop `ROL_ID` fallbacks map ADM/MAN/SEC/DTR/LAB/TRR (`CorePushSyncProviderRepository.cs` lines 247–254). Provider role seed uses `ProviderPanel`, but live pull still returns FullClinic (CAL-F-026).
- Consequences: Permission-based access to other providers' appointments cannot be implemented without a verified Core permission catalog. Role names in this repository are not a substitute for that catalog.
- Recommendation: Do not invent permission codes. CAL-T-025 is blocked on CAL-Q-010.
- Related task: CAL-T-025

### CAL-F-036 — Appointment status catalog and transitions are not defined in this repository

- Severity: High
- Classification: Confirmed gap for the approved status workflow.
- Evidence: Create writes `New` (`createAppointment.ts`). Mobile push defaults missing status to `New`. Apply rejects update of Core status `Deleted` and copies supplied status otherwise (`04_SP_ApplyAppointmentSync.sql` lines 167–172, 334–335, 368). No status lookup table or transition matrix was found.
- Consequences: CAL-D-018 cannot be implemented by inventing statuses. Core must supply the approved catalog.
- Recommendation: Record CAL-Q-009. Status UI stays blocked until that catalog is provided.
- Related task: CAL-T-024

### CAL-F-032 — REQ-043/REQ-044 Core-authoritative conflict handling is hop-local in current code

- Severity: High
- Classification: Confirmed architectural/policy gap already recorded by the suspended audit. This rebuild must preserve current implementation unless a separate sync task is authorized.
- Evidence: Mobile push rejects when `LastModifiedAt > lastPulledSince` (`MobilePushConflictHelper.cs` lines 8–16). Core later overwrites cloud via upsert and `RestoreAndStampUpdate` (`CorePushAudit.cs` lines 37–41). Ack conflict handling does not rewrite the live row. Audit verdict: REQ-043 and REQ-044 do not meet (`system-assessment.md` lines 379–380).
- Current implementation: The phone learns of a stale cloud row as HTTP 409. A later Core rejection is not reverted on the device by the apply path reviewed here.
- Consequences: Drag-reschedule cannot promise Core-accepted times until this policy is implemented elsewhere.
- Recommendation: Preserve current sync/conflict policy (CAL-R-021). Do not implement REQ-043/044 as a side effect of the calendar engine.
- Verification: Existing mobile 409 tests; appointment-specific 409 coverage is missing (CAL-F-018 related).
- Related task: CAL-T-018

## 7. Confirmed defects versus unverified runtime problems

| ID | Kind | Status |
| --- | --- | --- |
| CAL-F-007 | Query interval defect | Confirmed in source |
| CAL-F-008 | DST millisecond arithmetic | Confirmed in source |
| CAL-F-013 | Out-of-hours events omitted from grid | Confirmed in source |
| CAL-F-015 | Patient optional vs Core required | Confirmed contract mismatch |
| CAL-F-016 | Silent optional FK stripping | Confirmed in source |
| CAL-F-021 | Kept-alive views ignore shared selected day | Confirmed in source; runtime unverified |
| CAL-F-022 | Day shell writes selection after ignored stale events | Confirmed in source; runtime unverified |
| CAL-F-023 | Overflow `+N` not pressable | Confirmed in source |
| CAL-F-024 | Slot snap is 60 minutes | Confirmed in source |
| CAL-F-025 | Add-patient create skips hours block | Confirmed in source |
| CAL-F-026 | Live pull is FullClinic | Confirmed in source |
| CAL-F-001–006, 010–011 | Blank pages, jumps, chunky scroll | Source mechanisms confirmed; user-visible runtime behavior not re-measured in this task |
| Known user reports in the task brief | Chunky vertical scroll, blank pages, date jumps, momentum inconsistency | Investigation leads. Treat as runtime-unverified until device reproduction. |

## 8. Technical debt

- Four PagerView implementations (month, month-week strip, week, day) with similar but not identical window logic.
- Month uses animated pager scroll; week/day do not.
- Date utilities are numerous small files, which matches mobile file-responsibility policy, but there is no single coordinate engine for viewport math.
- `react-native-pager-view` already blocks web export (`ISSUE-038`). Web is not a production target.
- Dual caches (month and week) rebuild overlapping appointment sets independently.
- Day view skips Sundays by coercion, which is a product rule encoded in pager construction.
- `ISSUE-040` records swallowed background sync failures, but cites the pre-move path `src/helpers/sync/requestSync.ts`. The current file is `mobile-app/src/core/sync/requestSync.ts` lines 25–30 and 47–68. The swallow behavior remains.
- Local appointment queries use `appointments_provider_start` (`performanceIndexes.ts` lines 4–5). That index supports start-time windows; overlap queries will still need `end_time` filtering.

## 9. Existing test coverage

Investigation snapshot, then CAL-T-002:

| Layer | Present after CAL-T-002 | Still missing |
| --- | --- | --- |
| Mobile unit | Pager window, date math, leap years, DST clip/query bounds, Sunday skip, month grid, overlap layout, dense overflow, day clipping, 60-minute snap, working hours, month/week maps, query predicates, create-path validation, schema and sync-contract source checks | Live Watermelon observers, cache races, pager remount, component rendering |
| Mobile hardening gate | Calendar characterization suites, including previously omitted timed-layout and `scheduleEvents` tests, now run in `test:hardening` | Component, gesture, and device tests |
| Backend | Mobile/Core push-pull engine tests, provider-panel pull tests | Appointment interval validation, scheduling rules |
| Sync service | `CorePullAppointmentTests`, SQL package contract tests that read shipped scripts | Calendar-driven reschedule payloads (none exist); Core apply runtime |
| Device | Manual smoke checklist in `mobile-app/docs/validation.md` | Scripted gesture/performance protocol |

Results are in Document 06 section 11.

## 10. Review coverage manifest

### 10.1 Inspected in this investigation

Personally inspected source includes the pager/window/cache/layout/write paths cited above, day/week/month selection wiring, overflow chip, slot-snap constants, add-patient appointment gates, delete/details ownership checks, `requestSync`, appointment Watermelon model and schema, backend appointment EF model/config and model snapshot indexes, mobile and core appointment sync repositories, `MobileSyncService.ResolveScope`, conflict helper, Core apply/claim/first-sync appointment SQL, worker apply handler, Calendar Kit virtualization/gesture/layout sources including `CalendarList` JS `scrollOffset` state, package manifests, and architecture policies.

Subagent inventories were used as search aids. Findings in this document cite files that were opened and checked. After the backend/sync worker report, the additional backend and SQL claims recorded as CAL-F-026 and CAL-F-028 through CAL-F-032 were re-read in source before being accepted.

### 10.2 Not line-reviewed

The following remain unreviewed or only partially reviewed. The evaluation is therefore not exhaustive.

- The majority of the 293 files under `mobile-app/src/features/appointments/` (forms chrome, search UI, drawer, details chrome, localization JSON, many presentational components).
- Most `mobile-app/src/core/sync` implementation beyond `requestSync`, table names, pull mapping, and startup prefetch.
- Remaining EF migrations besides the appointment snapshot indexes, and remaining non-appointment sync tables.
- Remaining Windows service host/install paths, and Core SQL other than the appointment and location claim/apply/first-sync/outbox scripts cited here.
- Core `TB_Location` columns that are not projected by the current SQL package. Those columns were supplied by the maintainer and were not verified by querying Core.
- Core appointment-status and permission catalogs. They are not present in this repository.
- Full transitive dependency graphs.
- Runtime logs, device traces, and production data.
- Watermelon `Relation.id` runtime behavior for `toAppointmentPreview.ts` line 11; that lookup was not classified as a defect.

### 10.3 Exclusions

| Exclusion | Reason |
| --- | --- |
| Core database queries | Permanent prohibition |
| Device runtime profiling | Not available in this investigation environment |
| Calendar Kit installation into the app | Out of scope; custom engine only |
| Suspended audit phases A03–A13 | `AUD-DEC-011` |

## 11. Documentation discrepancies

- `ISSUE-038` cites legacy `src/components/schedule/...` paths. Current files live under `src/features/appointments/...`. The web/pager limitation remains relevant.
- Mobile architecture docs correctly place calendar ownership in `appointments`. Implementation matches that ownership, but viewport, cache, and gesture concerns are not separated as independent modules.
- Document 06 previously implied live provider-panel appointment pull. The live resolver returns FullClinic (`MobileSyncService.cs` lines 148–161). Panel filters remain in the repository for a scope that is not currently applied.
- Earlier rebuild notes described 15-minute slot snap. Source snap is 60 minutes (CAL-F-024).
- CAL-T-001 approved hierarchical location scheduling. Current location contracts remain a flat name list (CAL-F-033).
- Role seed data assigns Provider to `ProviderPanel`, while live mobile pull still applies FullClinic.
