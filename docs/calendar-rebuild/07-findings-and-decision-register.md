# Document 07 — Findings and Decision Register

| Field | Value |
| --- | --- |
| Baseline | `6df877c74003718097d11a46319521c45e18cf98` |
| Calendar Kit | `f1b97f9771daf23ecc93cef3de0faee09f3a2b21` |
| Status | CAL-T-001 decisions recorded. CAL-T-002 characterization complete. CAL-T-003 procedure prepared; device findings remain unverified. Implementation not authorized. |

Identifiers are stable. New items append; existing IDs are not reused.

## 1. Confirmed source-code defects

| ID | Severity | Summary | Evidence | Task |
| --- | --- | --- | --- | --- |
| CAL-F-007 | High | Window queries filter by `start_time` only. | `useWeekAppointmentsCache.ts` 149–158; month cache, prefetch, free hours, search | CAL-T-006 |
| CAL-F-008 | Medium | Day/week ends use `N * 24h` milliseconds. | `clipEventToDay.ts` 16–17 | CAL-T-005 |
| CAL-F-013 | Medium | Timed layout drops events outside working hours. Target now requires visible distinction. | `layoutDayColumnEvents.ts` 56–65 | CAL-T-007 |
| CAL-F-015 | High | Mobile allows null `patient_id`; Core apply requires a patient GUID. Optional patients are approved; fake patients are forbidden. | `useAddAppointmentForm.ts`; `04_SP_ApplyAppointmentSync.sql` 109–117 | CAL-T-028 |
| CAL-F-016 | Medium | Mobile push nulls invalid optional FKs. | `MobilePushSyncAppointmentRepository.cs` 191–207 | CAL-T-018 |
| CAL-F-021 | High | Kept-alive views can ignore the shared selected day. | `WeekCalendar.tsx` 44; `useVisibleDay.ts` 73–83 | CAL-T-013 |
| CAL-F-022 | High | Day shell writes selection after an ignored stale page event. | `DayCalendar.tsx` 60–68 | CAL-T-010, CAL-T-013 |
| CAL-F-023 | Medium | Overflow `+N` is not pressable. Interactive overflow is now approved. | `TimedGridOverflowChip.tsx` 58–69 | CAL-T-017 |
| CAL-F-024 | Medium | Current snap is 60 minutes. Configurable snap is approved. | `timedGridSlot.constants.ts` 3 | CAL-T-002, CAL-T-027 |
| CAL-F-025 | Medium | Add-patient create skips schedule-form hours blocking. All paths must share validation. | `addPatientFormGates.ts` 29–34 | CAL-T-016 |
| CAL-F-028 | Medium | Mobile push stores description without the 150-character limit. | `MobilePushSyncAppointmentRepository.cs` 211 | CAL-T-018 |
| CAL-F-029 | Medium | Core apply never returns `CONFLICT`. | `CorePullAppointmentTableHandler.cs` 81–88 | CAL-T-018 |
| CAL-F-033 | High | Location sync is a flat name list. Hierarchy fields are absent from current contracts. | Document 01 section 2.4 | CAL-T-023, CAL-T-029, CAL-T-030 |
| CAL-F-034 | Medium | Day view excludes Sundays. Sundays must now be included. | `coerceDayViewDayKey.ts` 8–13 | CAL-T-010 |

## 2. Architectural weaknesses

| ID | Severity | Summary | Task |
| --- | --- | --- | --- |
| CAL-F-001 | High | Sliding PagerView remounts and 150 ms ignore window. | CAL-T-010 |
| CAL-F-002 | High | Render radius 1 leaves empty children. | CAL-T-010 |
| CAL-F-003 | High | Week/day mount index updates on settle only. | CAL-T-010 |
| CAL-F-004 | High | JS-thread axis lock. | CAL-T-012 |
| CAL-F-005 | Medium | Independent vertical ScrollViews. | CAL-T-012 |
| CAL-F-006 | High | Observers pause while dragging. | CAL-T-014 |
| CAL-F-009 | Medium | No explicit timezone engine. | CAL-T-005 |
| CAL-F-010 | Medium | Visited views stay mounted. | CAL-T-013 |
| CAL-F-011 | Medium | Month view runs two pagers. | CAL-T-011 |
| CAL-F-014 | Medium | Overlap warns and does not block. This is now the approved provider-overlap policy. | CAL-T-016 |
| CAL-F-017 | Medium | Backend copies start/end without interval invariants. Backend rejection is now approved. | CAL-T-018 |
| CAL-F-026 | Medium | Live pull is FullClinic. | CAL-T-014, CAL-T-025 |
| CAL-F-027 | Low | Delete command does not re-check ownership. | CAL-T-015 |
| CAL-F-030 | Medium | Types and working hours do not apply back to Core. | Out of calendar write scope; REQ-031 |
| CAL-F-032 | High | REQ-043/REQ-044 remain hop-local. Preserve current policy. | Separate sync task |
| CAL-F-035 | High | Core permission catalog is not enforced. | CAL-T-025 |
| CAL-F-036 | High | Appointment status catalog is not in this repository. | CAL-T-024 |

## 3. Potential performance risks

| ID | Severity | Summary | Verification |
| --- | --- | --- | --- |
| CAL-F-012 | Low | Pairwise overlap clustering is O(n²). | Dense-day benchmark |
| CAL-F-010 | Medium | Hidden mounted views retain work. | Memory campaign |
| CAL-F-004 | High | JS axis lock may hitch vertical scroll. | Device traces |
| Calendar Kit note | — | Reference library hops to JS for scroll offset and delays first layout. | Do not copy |

## 4. Runtime verification requirements

| ID | Lead | Status |
| --- | --- | --- |
| CAL-V-001 | Chunky vertical scrolling | Unverified on device |
| CAL-V-002 | Blank pages during rapid navigation | Source confirmed; device unverified |
| CAL-V-003 | Date jumps / recenter / stale selection writes | Source confirmed; device unverified |
| CAL-V-004 | Momentum inconsistency | Unverified |
| CAL-V-005 | Core apply of patient-less appointments | SQL confirmed; runtime unverified |
| CAL-V-006 | Production overnight appointments | Product now requires support regardless |
| CAL-V-007 | First-sync of Deleted Core appointments | Unverified |
| CAL-V-008 | Kept-alive view switch desync | Source confirmed; device unverified |
| CAL-V-009 | Maintainer confirmation of `TB_Location` hierarchy columns | Required before CAL-T-023 |
| CAL-V-010 | Maintainer-supplied Core status catalog | Required before CAL-T-024 |
| CAL-V-011 | Maintainer-supplied Core permission catalog | Required before CAL-T-025 |

## 5. Proposed improvements

| ID | Summary | Depends on |
| --- | --- | --- |
| CAL-I-001 | Virtualized date-indexed scroller | CAL-D-010, CAL-T-004 |
| CAL-I-002 | Shared vertical timeline | CAL-T-012 |
| CAL-I-003 | Overlap queries and cross-day segments | CAL-T-006 |
| CAL-I-004 | Device-local temporal engine using an established timezone solution | CAL-T-005, CAL-D-020 |
| CAL-I-005 | Remove drag-time subscription pause | CAL-T-014 |
| CAL-I-006 | Parallel flagged replacement | CAL-ADR-006 |
| CAL-I-007 | Pinch / drag / resize / long-press create | CAL-T-019 |
| CAL-I-008 | Add omitted layout tests to hardening gate | CAL-T-002 complete |
| CAL-I-009 | Selected-day identity across views | CAL-T-013 |
| CAL-I-010 | Interactive overflow | CAL-T-017 |
| CAL-I-011 | Hierarchical location resource columns | CAL-T-023, CAL-T-029, CAL-T-030 |
| CAL-I-012 | Centralized mutation commands | CAL-T-008, CAL-T-015 |

## 6. Missing features

| ID | Feature | Classification |
| --- | --- | --- |
| CAL-M-001 | Continuous virtualized navigation | Approved; missing |
| CAL-M-002 | Pinch-to-zoom | Approved; missing |
| CAL-M-003 | Drag-reschedule / resize | Approved after navigation stability; missing |
| CAL-M-004 | Long-press create | Approved after navigation stability; missing |
| CAL-M-005 | Multi-provider view | Approved; missing |
| CAL-M-006 | Resource view | Approved in principle; blocked on location contracts |
| CAL-M-007 | Recurrence | Deferred |
| CAL-M-008 | Status transition UI | Approved in principle; blocked on Core catalog |
| CAL-M-009 | Configurable slot interval | Approved; current snap 60 minutes |
| CAL-M-010 | Screen-reader period navigation | Partial |
| CAL-M-011 | Gesture/performance automation | Missing |
| CAL-M-012 | Actionable overflow | Approved; currently partial |
| CAL-M-013 | Permission-based other-provider access | Approved in principle; blocked on catalog |
| CAL-M-014 | Tablet / landscape layouts | Deferred |

## 7. Dependency proposals

| ID | Dependency | Recommendation |
| --- | --- | --- |
| CAL-P-001 | `@howljs/calendar-kit` | Do not add |
| CAL-P-002 | `luxon` | Candidate after CAL-T-005; requires CAL-D-020 |
| CAL-P-003 | `rrule` | Do not add; recurrence deferred |
| CAL-P-004 | Haptics library | Only if required for approved drag gestures |
| CAL-P-005 | Horizontal list library | Not preferred |
| CAL-P-006 | `dayjs` utc/timezone plugins | Candidate after CAL-T-005; requires CAL-D-020 |

## 8. Business decisions

| ID | Question | Decision |
| --- | --- | --- |
| CAL-D-001 | Overlapping provider appointments? | Approved: allow with warning |
| CAL-D-002 | Status catalog and who may change statuses? | Open. Use verified Core statuses only (CAL-Q-009) |
| CAL-D-003 | Timezone? | Approved: display in device timezone; do not change persisted instants |
| CAL-D-004 | Overnight / multi-day? | Approved: support |
| CAL-D-005 | Out-of-hours visibility? | Approved: display with visual distinction |
| CAL-D-006 | Patient mandatory? | Approved: optional. No fake patients. Core apply remains a blocker |
| CAL-D-007 | Reject invalid intervals? | Approved: frontend and backend |
| CAL-D-008 | Day view Sundays? | Approved: always include Sundays |
| CAL-D-009 | Other providers' appointments? | Approved: permission-based access. Catalog still required |
| CAL-D-015 | Multi-provider scheduling? | Approved |
| CAL-D-016 | Rooms/chairs? | Approved: hierarchical locations. Chair type unresolved |
| CAL-D-017 | Recurrence? | Deferred |
| CAL-D-018 | Status workflow? | Approved in principle; blocked on Core catalog |
| CAL-D-022 | Identical validation on all create paths? | Approved |
| CAL-D-024 | May the same treatment room/chair overlap? | Open. Provider overlap approval does not decide this |
| CAL-D-025 | Are dental chairs a Core location type, a child location, or another entity? | Open. Do not invent |
| CAL-D-026 | Core roles and permissions? | Approved in principle; blocked on REQ-Q-017 |
| CAL-D-027 | Tablets and landscape? | Deferred |

## 9. UX and architecture decisions

| ID | Question | Decision |
| --- | --- | --- |
| CAL-D-010 | Virtualized scroller? | Approved, subject to prototype |
| CAL-D-011 | Pinch-to-zoom? | Approved |
| CAL-D-012 | Drag / resize / long-press create? | Approved after navigation is stable |
| CAL-D-013 | Configurable snap? | Approved. Allowed values still CAL-Q-011. Default remains 60 until that list is set |
| CAL-D-014 | Availability visualization? | Approved: improve beyond current closed-hour shading |
| CAL-D-019 | Arabic RTL navigation? | Approved: platform conventions |
| CAL-D-020 | Timezone library? | Reevaluate in CAL-T-005. Custom IANA engine is not the default. New package needs approval |
| CAL-D-021 | New navigation dependency? | Avoid unless prototype requires it |
| CAL-D-023 | Interactive `+N`? | Approved |

## 10. Unresolved questions

| ID | Question |
| --- | --- |
| CAL-Q-001 | Closed as a product question: overnight/multi-day support is required. Production prevalence remains unknown. |
| CAL-Q-002 | Device vs clinic zone: display uses device timezone. Persistence remains instant-based. |
| CAL-Q-003 | Disabled-operator rule: enforce existing deactivation on calendar mutations. |
| CAL-Q-004 | Tablets/landscape: deferred. |
| CAL-Q-005 | Month continuation chips on later days of a multi-day appointment: required by CAL-D-004. |
| CAL-Q-006 | Lowest-end physical device for the campaign. |
| CAL-Q-007 | First-sync of Deleted Core appointments. |
| CAL-Q-008 | Maintainer confirmation of Core `TB_Location` columns: `Parent_Location`, `LocationType`, `Active`, `Visible`, `RecordStatus`, `SyncDate`. |
| CAL-Q-009 | Approved Core appointment status values and transitions. |
| CAL-Q-010 | Core permission catalog and which grants allow other-provider appointment access. Maps to REQ-Q-017. |
| CAL-Q-011 | Allowed configurable snap intervals and default. |
| CAL-Q-012 | Meaning of location `Active` vs `Visible` vs `RecordStatus` for booking and display. |
| CAL-Q-013 | Self-referencing root rule: is a branch its own parent, as in the supplied example `Saida / Parent_Location = 1`? |

## 11. Potential defects and unverified hypotheses

| ID | Classification | Summary |
| --- | --- | --- |
| CAL-F-031 | Potential | Claim/first-sync operateur filter; first-sync Deleted status. |
| CAL-H-001 | Unverified hypothesis | `toAppointmentPreview.ts` `appointment.type.id`. |
| ISSUE-040 | Existing known issue | `requestSync` swallows background errors. |
| ISSUE-013 | Existing known issue | Permission hook allows any authenticated principal. |

## 12. Remaining blockers before or during implementation

1. Explicit authorization to implement.
2. CAL-T-004 prototype go/no-go.
3. CAL-D-020 timezone dependency choice.
4. Core apply change for optional patients (CAL-T-028, REQ-039).
5. Verified location hierarchy fields (CAL-Q-008) before resource views.
6. Chair representation (CAL-D-025).
7. Resource overlap policy (CAL-D-024).
8. Core status catalog (CAL-Q-009).
9. Core permission catalog (CAL-Q-010).
10. Allowed snap intervals (CAL-Q-011).
11. Legacy removal after CAL-T-020.

## 13. Finding template fields

Document 01 remains the evidence narrative. This register is the index.
