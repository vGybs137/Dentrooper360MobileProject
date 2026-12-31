# Document 03 — Requirements Specification

| Field | Value |
| --- | --- |
| Status | Draft for maintainer approval |
| Baseline | `6df877c74003718097d11a46319521c45e18cf98` |
| Implementation | Not authorized |

Requirements below distinguish current behavior to preserve from proposed enhancements. Proposed items marked "requires approval" must not be implemented until Document 07 decisions are closed.

## 1. Existing functionality to preserve

| ID | Requirement |
| --- | --- |
| CAL-R-001 | Month, week, and day schedule views remain available. |
| CAL-R-002 | Users can switch views from the existing schedule drawer and restore the preferred/last view. |
| CAL-R-003 | Week-start preference remains configurable. |
| CAL-R-004 | 12-hour / 24-hour format preference remains. |
| CAL-R-005 | Selected day is shared across views. Current kept-alive pagers can violate this (CAL-F-021); the replacement must restore it. |
| CAL-R-006 | Month view shows day cells with appointment chips or dots and a day-events sheet. |
| CAL-R-007 | Month quick-add remains available on the selected day. |
| CAL-R-008 | Week and day views show a timed grid bounded by provider working hours. |
| CAL-R-009 | Closed weekdays are visually distinct. Day view of a closed day shows the existing empty/closed state. |
| CAL-R-010 | Tapping a working-hour slot selects a snapped start time and can open appointment creation. |
| CAL-R-011 | Overlapping timed events use the current column layout, max three visible, and a +N overflow affordance. Current chip is labeled but not pressable (CAL-F-023). |
| CAL-R-012 | Current-time indicator appears for today when now is inside working hours. |
| CAL-R-013 | Appointment details, edit, and delete remain available. |
| CAL-R-014 | Appointment search and filters remain available. |
| CAL-R-015 | Add-appointment sheet, patient step, type, location, notes, and duration defaults remain. |
| CAL-R-016 | Outside-working-hours save remains blocked on the schedule form. Add-patient create currently skips that block (CAL-F-025) until CAL-D-022 is decided. |
| CAL-R-017 | A provider can edit only their own appointments. |
| CAL-R-018 | Schedule queries remain scoped to the signed-in provider and active clinic database. |
| CAL-R-019 | Create, update, and delete remain local-first Watermelon writes followed by sync request. |
| CAL-R-020 | Offline viewing and editing of already-synced local data remain available. |
| CAL-R-021 | Core-authoritative conflict resolution remains unchanged. |
| CAL-R-022 | Arabic, English, and French localization and RTL layout remain supported. |
| CAL-R-023 | Existing visual identity, design tokens, and schedule chrome remain the default. UI improvements must stay within the design system. |
| CAL-R-024 | Recalls and patient details continue to consume public appointment APIs. |
| CAL-R-025 | Day view continues to skip Sundays unless CAL-D-008 changes that rule. |

## 2. Proposed new functionality

| ID | Feature | Classification | Approval |
| --- | --- | --- | --- |
| CAL-R-101 | Continuous date navigation without pager remount | Recommended | Architecture approval in CAL-D-010 |
| CAL-R-102 | Destination grids remain rendered during rapid horizontal navigation | Required quality goal | Implementation approval |
| CAL-R-103 | Shared vertical timeline offset across week/day pages | Recommended | Architecture approval |
| CAL-R-104 | Pinch-to-zoom of the timed grid | Recommended | CAL-D-011 |
| CAL-R-105 | Drag-to-reschedule | Recommended | CAL-D-001, CAL-D-012 |
| CAL-R-106 | Drag-to-resize duration | Recommended | CAL-D-001, CAL-D-012 |
| CAL-R-107 | Long-press to create | Recommended | CAL-D-012 |
| CAL-R-108 | Configurable slot interval | Recommended. Current snap is 60 minutes, not 15. | CAL-D-013 |
| CAL-R-109 | Availability visualization on the grid | Partially implemented (closed shading, free-hour labels in forms) | CAL-D-014 |
| CAL-R-110 | Multi-provider day/week view | Missing | CAL-D-015 |
| CAL-R-111 | Resource (chair/room) view | Unsuitable until a resource model exists | CAL-D-016 |
| CAL-R-112 | Recurring appointments | Missing; unsuitable without schema/sync approval | CAL-D-017 |
| CAL-R-113 | Explicit appointment status transitions | Missing | CAL-D-018 |
| CAL-R-114 | Accessible alternatives for every new gesture | Required if gestures are added | Implementation approval |
| CAL-R-115 | Cross-view preservation of selected day and timeline offset | Recommended | Architecture approval |

## 3. Interaction behavior

### 3.1 Horizontal navigation

- A swipe or fling moves to adjacent dates/weeks/months according to the active view.
- Destination content is present before the gesture settles.
- Direction reversal during a gesture follows the finger or native scroller; it does not jump to an unrelated date.
- Recenter remounts are forbidden in the replacement engine.
- Programmatic jumps (today, search result, month-cell press) land on the requested date without an intermediate blank frame.

### 3.2 Vertical navigation

- Week and day timed grids scroll vertically through the working-hour envelope.
- Vertical offset is preserved when moving to an adjacent week or day, unless the destination day is closed and has no grid.
- Initial entry may scroll near now or the working-day start, matching current behavior, without resetting on every horizontal page settle.

### 3.3 Gesture ownership

- Horizontal and vertical pans have a single owner after direction lock.
- Diagonal motion resolves by a documented slop rule.
- Opening the day sheet, add-appointment sheet, or a modal cancels calendar pans.
- New drag gestures, if approved, cannot start from an ambiguous pan; they require an explicit long-press or handle.

### 3.4 Existing tap behavior

- Month day tap selects the day; a second tap on the selected day opens the day sheet.
- Week day-header tap selects the day and opens the day sheet.
- Timed event tap opens details.
- Slot tap selects a snapped interval.

## 4. Functional requirements

| ID | Requirement |
| --- | --- |
| CAL-R-201 | Viewport date is derived from scroll offset and a deterministic date index. |
| CAL-R-202 | Appointment layout for a day is a pure function of clipped events and grid metrics. |
| CAL-R-203 | Interval queries return every appointment that overlaps the visible window. |
| CAL-R-204 | Cross-midnight appointments appear on every intersected local day in week/day views, and on continuation days in month view if CAL-D-004 confirms multi-day support. |
| CAL-R-205 | Window bounds use calendar-day arithmetic, including DST transitions. |
| CAL-R-206 | Cache and subscriptions remain bounded by a documented window. |
| CAL-R-207 | Rapid navigation does not wait for an arbitrary timer before showing already-local data. |
| CAL-R-208 | Writes remain atomic `database.write` transactions. |
| CAL-R-209 | Failed writes surface the existing error path; they are not swallowed. |
| CAL-R-210 | Sync conflict handling remains Core-authoritative / last-modified guard as today. |
| CAL-R-211 | The calendar renderer does not perform Watermelon writes. |
| CAL-R-212 | Scheduling validation does not import React components. |

## 5. Non-functional requirements

| ID | Requirement |
| --- | --- |
| CAL-R-301 | iOS and Android are equal production targets. |
| CAL-R-302 | Design references: 16.67 ms frame budget at 60 Hz and 8.33 ms at 120 Hz. Acceptance thresholds are set after profiling, not promised as perfect frame delivery. |
| CAL-R-303 | Memory and live Watermelon subscriptions remain bounded during unbounded date navigation. |
| CAL-R-304 | Dense-day layout remains interactive; exact event-count thresholds are set after measurement. |
| CAL-R-305 | No patient data in logs. |
| CAL-R-306 | Replacement ships behind a flag or parallel route until verification gates pass. Legacy implementation is not removed early. |
| CAL-R-307 | New dependencies require demonstrated benefit and approval. |
| CAL-R-308 | `npm run check` remains the mobile gate; backend/sync CI remains required if those projects change. |

## 6. Business constraints

- Do not invent clinical scheduling rules.
- Overbooking, multi-provider visibility, recurrence, resources, status workflow, and mandatory patient linkage require stakeholder decisions.
- Patient, clinic, and financial data remain tenant-isolated.
- Disabled-operator enforcement continues to follow existing authentication/session policy. No calendar-specific disabled-operator rule was found in appointment code; any such rule must be confirmed from auth/session behavior, not invented here.
- Web is not a production calendar target (`ISSUE-038`).

## 7. Edge-case matrix

| Case | Required behavior | Current status |
| --- | --- | --- |
| Rapid fling across several weeks | Destination week rendered; no date jump | Mechanism for failure exists; runtime unverified |
| Recenter at window edge | No remount flash or jump | Current engine remounts |
| Gesture reverse mid-swipe | Follows reversal | Unverified |
| Vertical scroll during horizontal intent | One owner | JS lock; runtime unverified |
| DST spring-forward / fall-back day |  Correct local day bounds | Millisecond arithmetic is unsafe |
| Leap day | Month grid and day keys remain valid | `Date` local arithmetic; needs tests |
| Week start change | Windows rebuild from preference | Implemented; needs regression tests |
| Sunday in day view | Coerce to Monday | Implemented |
| Closed weekday | No slot creation; shaded/empty | Implemented |
| Appointment outside hours | Grid currently hides it | CAL-D-005 |
| Cross-midnight appointment | Visible on both days | Query defect CAL-F-007 |
| Identical start times | Deterministic order | Layout sorts by start, duration, end, id |
| More than 3 overlaps | +N overflow | Chip renders; press does not open hidden events (CAL-F-023) |
| View switch after keep-alive | Visible period matches selected day | Source shows week/day/month pagers can desync (CAL-F-021) |
| Slot tap | Snapped start time | Current snap is 60 minutes (CAL-F-024) |
| Add-patient with appointment outside hours | Same rule as schedule form, if CAL-D-022 requires parity | Currently allowed |
| Clinic switch | Caches and selection reset through existing session teardown | Must preserve |
| Provider switch / logout | Prefetch and observers cleared | Must preserve |
| Offline create | Local row visible immediately | Implemented |
| Sync conflict | Existing conflict path | Preserve |
| Empty day | Empty grid, not a loading blank caused by paused observers | Cache pause can mimic empty |
| RTL Arabic | Paging direction and chrome mirrored | Must be specified in CAL-D-019 |
| 120 Hz device | No JS work required on each vertical scroll frame | Unverified |

## 8. Platform requirements

- Equal functional behavior on iOS and Android.
- Platform differences allowed only for native scrolling physics, not for date correctness or data visibility.
- Use Expo SDK 57 APIs as installed; do not upgrade Expo as part of this rebuild unless separately authorized.
- Development builds are required for native verification.

## 9. Accessibility requirements

- Every interactive day, slot, event, overflow chip, and navigation control has an accessible name.
- Screen-reader users can move to previous/next period without swiping.
- If drag-reschedule or pinch-zoom is approved, each action has a non-gesture alternative (details form already edits time and duration).
- Focus order follows visual order in LTR and RTL.
- Do not rely on color alone for appointment type.

## 10. Open business and UX decisions

See Document 07: CAL-D-001 through CAL-D-023. Implementation of proposed features that depend on those decisions is blocked until they are recorded.
