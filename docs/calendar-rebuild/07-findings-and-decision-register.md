# Document 07 — Findings and Decision Register

| Field | Value |
| --- | --- |
| Baseline | `6df877c74003718097d11a46319521c45e18cf98` |
| Calendar Kit | `f1b97f9771daf23ecc93cef3de0faee09f3a2b21` |
| Status | Open. Implementation not authorized. |

Identifiers are stable. New items append; existing IDs are not reused.

## 1. Confirmed source-code defects

| ID | Severity | Summary | Evidence | Task |
| --- | --- | --- | --- | --- |
| CAL-F-007 | High | Window queries filter by `start_time` only, so overlapping appointments that started earlier are omitted. Month maps also bucket only by start day. | `useWeekAppointmentsCache.ts` 149–158; `useMonthAppointmentsCache.ts` 152–168; `prefetchScheduleAppointments.ts` 99–124; `useDayFreeHours.ts` 76–82; `useAppointmentSearch.ts` 64–68; `buildMonthDayMap.ts` 19–21 | CAL-T-006 |
| CAL-F-008 | Medium | Day/week ends use `N * 24h` milliseconds, which is DST-unsafe. | `clipEventToDay.ts` 16–17; week cache/prefetch week-end arithmetic; `useDayFreeHours.ts` 61 | CAL-T-005 |
| CAL-F-013 | Medium | Timed layout drops events that do not intersect working hours. | `layoutDayColumnEvents.ts` 56–65 | CAL-T-007 |
| CAL-F-015 | High | Mobile and clinic backend allow null `patient_id`; Core apply SQL requires a patient GUID. | `useAddAppointmentForm.ts` 277–333; `04_SP_ApplyAppointmentSync.sql` 109–117 | CAL-T-018 |
| CAL-F-016 | Medium | Mobile push nulls invalid optional patient/type/location IDs. | `MobilePushSyncAppointmentRepository.cs` 191–207 | CAL-T-018 |
| CAL-F-021 | High | Kept-alive week/day/month pagers can ignore the shared selected day. | `WeekCalendar.tsx` 44; `useVisibleWeek.ts` 51–59; `useVisibleDay.ts` 73–83; `useMonthCalendarSession.ts` 44, 168–171 | CAL-T-013 |
| CAL-F-022 | High | Day shell writes selection from a native page event even when the day hook ignores that event as stale. | `DayCalendar.tsx` 60–68; `useVisibleDay.ts` 87–97 | CAL-T-010, CAL-T-013 |
| CAL-F-023 | Medium | Timed-grid `+N` overflow chip is labeled and not pressable. | `TimedGridOverflowChip.tsx` 58–69 | CAL-T-017 |
| CAL-F-024 | Medium | Slot snap is 60 minutes. Earlier planning text that said 15 minutes was incorrect. | `timedGridSlot.constants.ts` 3; `snapMinutesToGrid.ts` 10–17 | CAL-T-002 |
| CAL-F-025 | Medium | Add-patient appointment create skips the schedule form working-hours block. | `addPatientFormGates.ts` 29–34; `saveAddPatientForm.ts` 62–73; `useAddAppointmentForm.ts` 284–286 | CAL-T-015, CAL-T-016 |
| CAL-F-028 | Medium | Mobile push stores description without the 150-character EF limit. | `MobilePushSyncAppointmentRepository.cs` 211; `AppointmentTableConfiguration.cs` 76–78 | CAL-T-018 |
| CAL-F-029 | Medium | Core apply SQL never returns `CONFLICT`; the worker still special-cases that code. | `CorePullAppointmentTableHandler.cs` 81–88; `04_SP_ApplyAppointmentSync.sql` 441–465 | CAL-T-018 |

## 2. Architectural weaknesses

| ID | Severity | Summary | Task |
| --- | --- | --- | --- |
| CAL-F-001 | High | 25-page sliding window remounts PagerView at edges and ignores stale events for 150 ms. | CAL-T-010 |
| CAL-F-002 | High | Render radius 1 leaves empty pager children; rapid fling can expose them. | CAL-T-010 |
| CAL-F-003 | High | Week/day mount index updates only on page settle. | CAL-T-010 |
| CAL-F-004 | High | Axis lock uses JS touch handlers and React state to disable the pager. | CAL-T-012 |
| CAL-F-005 | Medium | Each timed page owns an independent vertical ScrollView and initial-scroll effect. | CAL-T-012 |
| CAL-F-006 | High | Appointment observers pause while dragging and flush after 200 ms. | CAL-T-014 |
| CAL-F-009 | Medium | No explicit timezone/DST engine. | CAL-T-005 |
| CAL-F-010 | Medium | Visited month/week/day trees stay mounted at opacity 0. | CAL-T-013 |
| CAL-F-011 | Medium | Month view runs two independent pagers. | CAL-T-011 |
| CAL-F-014 | Medium | Overlap warns but does not block save. | CAL-T-016 |
| CAL-F-017 | Medium | Backend sync copies start/end without interval invariants. | CAL-T-018 |
| CAL-F-026 | Medium | Live mobile pull always uses FullClinic; panel filters exist but are inactive. | CAL-T-014 |
| CAL-F-027 | Low | Delete command does not re-check provider ownership; details query is own-only. | CAL-T-015 |
| CAL-F-030 | Medium | Types and working hours are not applied from cloud back to Core. | CAL-T-018 |
| CAL-F-032 | High | REQ-043/REQ-044 remain hop-local. Preserve current policy unless a separate sync task is authorized. | CAL-T-018 |

## 3. Potential performance risks

| ID | Severity | Summary | Verification |
| --- | --- | --- | --- |
| CAL-F-012 | Low | Pairwise overlap clustering is O(n²). | Dense-day benchmark |
| CAL-F-010 | Medium | Hidden mounted views retain work. | Memory campaign |
| CAL-F-004 | High | JS axis lock may hitch vertical scroll. | Device traces |
| Calendar Kit note | — | Even the reference library hops to JS to store scroll offset, and layout mount waits 200 ms. | Do not copy those hops or delays blindly |

## 4. Runtime verification requirements

| ID | Lead | Status |
| --- | --- | --- |
| CAL-V-001 | Chunky vertical scrolling during rapid gestures | Unverified on device in this task |
| CAL-V-002 | Blank pages during rapid horizontal navigation | Source mechanism confirmed; device unverified |
| CAL-V-003 | Unexpected date jumps / recenter | Source mechanism confirmed, including CAL-F-022; device unverified |
| CAL-V-004 | Momentum / interruption inconsistency | Unverified |
| CAL-V-005 | Core apply of patient-less appointments | SQL contract confirmed; runtime apply unverified; agents must not run Core SQL |
| CAL-V-006 | Production existence of overnight appointments | Unknown; query defect remains regardless |
| CAL-V-007 | First-sync of Core `Status = Deleted` appointments | SQL has no Deleted exclusion; Core row survival unverified |
| CAL-V-008 | Kept-alive view switch shows a different period from the selected day | Source mechanism confirmed; device unverified |

## 5. Proposed improvements

| ID | Summary | Depends on |
| --- | --- | --- |
| CAL-I-001 | Virtualized date-indexed horizontal scroller | CAL-D-010, CAL-T-004 |
| CAL-I-002 | Shared vertical timeline | CAL-T-012 |
| CAL-I-003 | Overlap queries and cross-day segments | CAL-T-006, CAL-D-004 |
| CAL-I-004 | Civil-time engine | CAL-T-005, CAL-D-003 |
| CAL-I-005 | Remove drag-time subscription pause | CAL-T-014 |
| CAL-I-006 | Parallel flagged replacement | CAL-ADR-006 |
| CAL-I-007 | Pinch / drag / resize / long-press create | CAL-D-011, CAL-D-012 |
| CAL-I-008 | Add omitted layout tests to hardening gate | CAL-T-002 |
| CAL-I-009 | Restore selected-day identity across kept-alive views | CAL-T-013 |
| CAL-I-010 | Make overflow `+N` inspectable, if UX approves | CAL-D-023 |

## 6. Missing features

| ID | Feature | Classification |
| --- | --- | --- |
| CAL-M-001 | Continuous virtualized navigation | Missing |
| CAL-M-002 | Pinch-to-zoom | Missing |
| CAL-M-003 | Drag-reschedule / resize | Missing |
| CAL-M-004 | Long-press create | Missing; tap-slot create exists |
| CAL-M-005 | Multi-provider view | Missing |
| CAL-M-006 | Resource view | Missing; no schema |
| CAL-M-007 | Recurrence | Missing; no schema |
| CAL-M-008 | Status transition UI | Missing |
| CAL-M-009 | Configurable slot interval | Missing; 60-minute snap is hard-coded |
| CAL-M-010 | Screen-reader period navigation | Partial |
| CAL-M-011 | Gesture/performance automation | Missing |
| CAL-M-012 | Actionable timed-grid overflow | Partial; chip is not pressable |

## 7. Dependency proposals

| ID | Dependency | Recommendation |
| --- | --- | --- |
| CAL-P-001 | `@howljs/calendar-kit` | Do not add |
| CAL-P-002 | `luxon` | Defer; prefer internal civil-time module |
| CAL-P-003 | `rrule` | Do not add unless recurrence is approved |
| CAL-P-004 | Haptics library | Only if drag gestures are approved and haptics are required |
| CAL-P-005 | Horizontal list library | Not preferred; prototype first |

## 8. Business decisions

| ID | Question | Why it blocks |
| --- | --- | --- |
| CAL-D-001 | Is overlapping / overbooking allowed, warned, or blocked? | Form currently warns only |
| CAL-D-002 | Which appointment statuses exist, and who may change them? | No transition UI today |
| CAL-D-003 | Is scheduling always device-local, or clinic-local if they differ? | Time engine |
| CAL-D-004 | Are overnight / multi-day appointments supported product behavior? | Query and layout |
| CAL-D-005 | Should out-of-hours appointments remain visible on the grid? | Layout currently hides them |
| CAL-D-006 | Is a patient mandatory? | Mobile/Core contract mismatch |
| CAL-D-007 | Should the backend reject `end <= start` and other interval invariants? | Contract change |
| CAL-D-008 | Should day view continue to skip Sundays? | Current product rule |
| CAL-D-009 | May a provider see other providers' appointments? | Current queries are own-provider only; live pull is FullClinic |
| CAL-D-015 | Is multi-provider scheduling in scope for this rebuild? | New UI and data scope |
| CAL-D-016 | Are rooms/chairs in scope? | No resource model |
| CAL-D-017 | Are recurring appointments in scope? | Schema/sync change |
| CAL-D-018 | Is a status workflow in scope? | Business process |
| CAL-D-022 | Must add-patient appointment create use the same working-hours block as the schedule form? | Current paths disagree |

## 9. UX and architecture decisions

| ID | Question | Proposed default |
| --- | --- | --- |
| CAL-D-010 | Approve virtualized scroller over PagerView? | Yes, after prototype |
| CAL-D-011 | Include pinch-to-zoom in the first replacement? | Optional; not required to fix blank pages |
| CAL-D-012 | Include drag-reschedule, resize, long-press create in the first replacement? | Defer until navigation is stable |
| CAL-D-013 | Make slot snap configurable? | Keep current 60 minutes unless settings request otherwise |
| CAL-D-014 | Show availability more explicitly on the grid? | Preserve current closed-hour shading first |
| CAL-D-019 | In Arabic RTL, does a left swipe go to the next or previous period? | Must match platform/calendar conventions; needs UX sign-off |
| CAL-D-020 | Approve Luxon if internal civil-time tests fail? | Only then |
| CAL-D-021 | Approve any new navigation dependency if the prototype needs one? | Avoid |
| CAL-D-023 | Should timed-grid `+N` open the hidden appointments? | Yes, unless UX accepts a non-interactive indicator |

## 10. Unresolved questions

| ID | Question |
| --- | --- |
| CAL-Q-001 | Do production clinics create appointments that cross midnight? |
| CAL-Q-002 | Do production devices run in a different zone from the clinic Core server? |
| CAL-Q-003 | What disabled-operator rule, if any, must the calendar enforce beyond current session auth? No appointment-specific rule was found. |
| CAL-Q-004 | Are tablets or landscape layouts in the first replacement scope? |
| CAL-Q-005 | Should month continuation chips appear on the second day of an overnight appointment? |
| CAL-Q-006 | What is the lowest-end physical device that must pass the campaign? |
| CAL-Q-007 | Do Core first-sync pages include appointments whose status is already Deleted? |

## 11. Potential defects and unverified hypotheses

| ID | Classification | Summary |
| --- | --- | --- |
| CAL-F-031 | Potential | Claim/first-sync withhold appointments for providers who are not credentialed operateurs. First-sync SQL also does not exclude Deleted status. |
| CAL-H-001 | Unverified hypothesis | `toAppointmentPreview.ts` reads `appointment.type.id`. This was not classified as a defect without Watermelon relation runtime proof. |
| ISSUE-040 | Existing known issue | `requestSync` still swallows background sync errors. Path in the known-issues register is stale. |

## 12. Decisions requiring explicit approval before implementation

1. Authorization to implement at all.
2. CAL-D-010 navigation architecture.
3. Any change to query visibility (CAL-F-007 / CAL-D-004).
4. Any scheduling-rule change (CAL-D-001, CAL-D-005, CAL-D-022).
5. Any backend/Core contract change (CAL-D-006, CAL-D-007, CAL-F-028).
6. Any new professional gesture (CAL-D-011, CAL-D-012).
7. Any new dependency (CAL-P-*).
8. Overflow interaction (CAL-D-023).
9. Legacy removal after verification.

## 13. Finding template fields

Each finding in Document 01 includes identifier, severity, classification, path and lines, current behavior, evidence, consequences, Calendar Kit comparison, recommendation, verification, and related task. This register is the index; Document 01 is the evidence narrative.
