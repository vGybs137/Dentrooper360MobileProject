# Document 03 — Requirements Specification

| Field | Value |
| --- | --- |
| Status | Approved requirements after CAL-T-001. Implementation is not authorized. |
| Baseline | `6df877c74003718097d11a46319521c45e18cf98` |
| Implementation | Not authorized |

Approved decisions are recorded in Document 07. Remaining blockers stay blocked. This document does not invent Core statuses, permissions, or location types.

## 1. Existing functionality to preserve

| ID | Requirement |
| --- | --- |
| CAL-R-001 | Month, week, and day schedule views remain available. |
| CAL-R-002 | Users can switch views from the existing schedule drawer and restore the preferred/last view. |
| CAL-R-003 | Week-start preference remains configurable. |
| CAL-R-004 | 12-hour / 24-hour format preference remains. |
| CAL-R-005 | Selected day is shared across views. |
| CAL-R-006 | Month view shows day cells with appointment chips or dots and a day-events sheet. |
| CAL-R-007 | Month quick-add remains available on the selected day. |
| CAL-R-008 | Week and day views show a timed grid. Working hours bound the default working window. Out-of-hours appointments remain visible with visual distinction (CAL-D-005). |
| CAL-R-009 | Closed weekdays are visually distinct. A closed day still shows out-of-hours appointments when they exist. |
| CAL-R-010 | Tapping a working-hour slot selects a snapped start time and can open appointment creation. |
| CAL-R-011 | Overlapping timed events use column layout, max three visible, and an interactive +N overflow affordance (CAL-D-023). |
| CAL-R-012 | Current-time indicator appears for today when now is inside the displayed timeline. |
| CAL-R-013 | Appointment details, edit, and delete remain available. |
| CAL-R-014 | Appointment search and filters remain available. |
| CAL-R-015 | Add-appointment sheet, optional patient step, type, location, notes, and duration defaults remain. |
| CAL-R-016 | Every appointment creation and mutation path uses the same scheduling validation, including add-patient and quick-add (CAL-D-022). |
| CAL-R-017 | Appointment mutation is limited by verified Core permissions. Until that catalog exists, current own-provider edit/delete remains the fail-closed default. |
| CAL-R-018 | Schedule queries remain clinic-isolated. Provider and resource filters follow the active view and granted permissions. |
| CAL-R-019 | Create, update, and delete remain local-first Watermelon writes followed by sync request. |
| CAL-R-020 | Offline viewing and editing of already-synced local data remain available. |
| CAL-R-021 | Core-authoritative conflict resolution remains unchanged. |
| CAL-R-022 | Arabic, English, and French localization and RTL layout remain supported. |
| CAL-R-023 | Existing visual identity, design tokens, and schedule chrome remain the default. UI improvements must stay within the design system. |
| CAL-R-024 | Recalls and patient details continue to consume public appointment APIs. |
| CAL-R-025 | Day view includes Sundays (CAL-D-008). |

## 2. Approved new functionality

| ID | Feature | Classification | Decision |
| --- | --- | --- | --- |
| CAL-R-101 | Continuous date navigation without pager remount | Approved | CAL-D-010 |
| CAL-R-102 | Destination grids remain rendered during rapid horizontal navigation | Required quality goal | Implementation approval |
| CAL-R-103 | Shared vertical timeline offset within each timed view | Approved | CAL-D-010 |
| CAL-R-104 | Pinch-to-zoom of the timed grid | Approved | CAL-D-011 |
| CAL-R-105 | Drag-to-reschedule | Approved after navigation is stable | CAL-D-012 |
| CAL-R-106 | Drag-to-resize duration | Approved after navigation is stable | CAL-D-012 |
| CAL-R-107 | Long-press to create | Approved after navigation is stable | CAL-D-012 |
| CAL-R-108 | Configurable slot interval | Approved. Current snap is 60 minutes. Allowed values remain CAL-Q-011. | CAL-D-013 |
| CAL-R-109 | Improved availability visualization | Approved | CAL-D-014 |
| CAL-R-110 | Multi-provider day/week view | Approved | CAL-D-015 |
| CAL-R-111 | Treatment-room / resource view using hierarchical locations | Approved in principle; blocked on location contract extension | CAL-D-016 |
| CAL-R-112 | Recurring appointments | Deferred | CAL-D-017 |
| CAL-R-113 | Appointment status workflows using approved Core statuses | Approved in principle; blocked on Core status catalog | CAL-D-018 |
| CAL-R-114 | Accessible alternatives for every new gesture | Required | Implementation approval |
| CAL-R-115 | Cross-view preservation of selected day and timeline offset | Approved | Architecture |
| CAL-R-116 | Permission-based access to other providers' appointments | Approved in principle; blocked on Core permission catalog | CAL-D-009 |
| CAL-R-117 | Core-based roles and permissions | Approved in principle; blocked on REQ-Q-017 / CAL-Q-010 | CAL-D-026 |
| CAL-R-118 | Interactive overflow indicators | Approved | CAL-D-023 |
| CAL-R-119 | Tablet-specific and landscape layouts | Deferred | CAL-D-027 |

## 3. Interaction behavior

### 3.1 Horizontal navigation

- A swipe or fling moves to adjacent dates/weeks/months according to the active view.
- Destination content is present before the gesture settles.
- Direction reversal follows the native scroller and does not jump to an unrelated date.
- Recenter remounts are forbidden in the replacement engine.
- Programmatic jumps land on the requested date without an intermediate blank frame.
- Arabic RTL navigation follows platform conventions (CAL-D-019).

### 3.2 Vertical navigation

- Week, day, multi-provider, and resource timed views share one vertical offset inside that view.
- Vertical offset is preserved when moving to an adjacent period.
- Out-of-hours appointments remain reachable on the timeline.

### 3.3 Gesture ownership

- Horizontal and vertical pans have a single owner after direction lock.
- Pinch, drag-reschedule, resize, and long-press create start only after navigation is stable and after an explicit gesture, not from an ambiguous pan.
- Opening a sheet or modal cancels calendar pans.

### 3.4 Existing tap behavior

- Month day tap selects the day; a second tap on the selected day opens the day sheet.
- Week day-header tap selects the day and opens the day sheet.
- Timed event tap opens details.
- Slot tap selects a snapped interval using the configured snap.
- Overflow +N opens the hidden appointments.

## 4. Functional requirements

| ID | Requirement |
| --- | --- |
| CAL-R-201 | Viewport date is derived from scroll offset and a deterministic date index. |
| CAL-R-202 | Appointment layout for a column is a pure function of clipped events and grid metrics. |
| CAL-R-203 | Interval queries return every appointment that overlaps the visible window. |
| CAL-R-204 | Overnight and multi-day appointments appear on every intersected device-local day in week/day views and on continuation days in month view. |
| CAL-R-205 | Window bounds use calendar-day arithmetic in the device timezone, including DST transitions. Persisted instants are unchanged. |
| CAL-R-206 | Cache and subscriptions remain bounded by a documented window. |
| CAL-R-207 | Rapid navigation does not wait for an arbitrary timer before showing already-local data. |
| CAL-R-208 | Writes remain atomic `database.write` transactions through centralized commands. |
| CAL-R-209 | Failed writes surface the existing error path. |
| CAL-R-210 | Sync conflict handling remains the current Core-authoritative / last-modified guard. |
| CAL-R-211 | The calendar renderer does not perform Watermelon writes. |
| CAL-R-212 | Scheduling validation does not import React components. |
| CAL-R-213 | Overlapping provider appointments are allowed and produce a warning (CAL-D-001). |
| CAL-R-214 | Invalid intervals (`end <= start`) are rejected on the frontend and backend (CAL-D-007). |
| CAL-R-215 | Patients remain optional. Fake patient records are forbidden (CAL-D-006). |
| CAL-R-216 | Engine interfaces accept date, provider-column, and location-column identities before production views are finalized. |
| CAL-R-217 | Resource overlap policy is independent of provider overlap policy (CAL-D-024). |
| CAL-R-218 | Disabled operators cannot authenticate or mutate appointments. Session deactivation remains fail-closed. |
| CAL-R-219 | Appointment location reassignment uses the existing location foreign key / Core `OwnerKey` mapping. |

## 5. Non-functional requirements

| ID | Requirement |
| --- | --- |
| CAL-R-301 | iOS and Android are equal production targets. |
| CAL-R-302 | Design references: 16.67 ms at 60 Hz and 8.33 ms at 120 Hz. Thresholds are set after profiling. |
| CAL-R-303 | Memory and live Watermelon subscriptions remain bounded. |
| CAL-R-304 | Dense-day layout remains interactive; thresholds are set after measurement. |
| CAL-R-305 | No patient data in logs. |
| CAL-R-306 | Replacement ships behind a feature flag until verification gates pass. |
| CAL-R-307 | New dependencies require demonstrated benefit and approval. |
| CAL-R-308 | `npm run check` remains the mobile gate; backend/sync CI remains required if those projects change. |
| CAL-R-309 | Phone portrait is the first layout target. Tablet and landscape are deferred. |

## 6. Business constraints

- Do not invent clinical scheduling rules, Core statuses, permission codes, or location types.
- Provider overlap warning does not imply that the same treatment room or chair may be double-booked.
- Patient, clinic, and financial data remain tenant-isolated.
- Disabled-operator enforcement follows existing session deactivation and must also block calendar mutations.
- Web is not a production calendar target (`ISSUE-038`).
- REQ-039: existing Core tables must not be changed without approval. Optional-patient Core apply and location-field projection are Core integration blockers.

## 7. Edge-case matrix

| Case | Required behavior | Current status |
| --- | --- | --- |
| Rapid fling across several weeks | Destination week rendered; no date jump | Mechanism for failure exists; runtime unverified |
| Recenter at window edge | No remount flash or jump | Current engine remounts |
| Gesture reverse mid-swipe | Follows reversal | Unverified |
| Vertical scroll during horizontal intent | One owner | JS lock; runtime unverified |
| DST spring-forward / fall-back day | Correct device-local day bounds | Millisecond arithmetic is unsafe |
| Leap day | Month grid and day keys remain valid | Needs tests |
| Week start change | Windows rebuild from preference | Implemented; needs regression tests |
| Sunday in day view | Sunday remains selectable and swipeable | Currently coerced to Monday |
| Closed weekday | Distinguished; out-of-hours appointments still visible | Closed state implemented; out-of-hours events hidden |
| Appointment outside hours | Visible with visual distinction | Currently omitted from the grid |
| Cross-midnight / multi-day appointment | Visible on every intersected day | Query defect CAL-F-007 |
| Identical start times | Deterministic order | Implemented |
| More than 3 overlaps | Interactive +N | Chip is not pressable |
| View switch after keep-alive | Visible period matches selected day | Source desync CAL-F-021 |
| Slot tap | Configurable snap | Current snap is 60 minutes |
| Add-patient / quick-add / form | Identical validation | Paths currently disagree |
| Invalid interval | Rejected on device and backend | Form rejects; backend copies values |
| Optional patient | Allowed on mobile; Core apply currently requires a patient | Contract mismatch; no fake patients |
| Provider overlap | Warning, save allowed | Warning only |
| Same resource overlap | Independent policy | CAL-D-024 open |
| Clinic switch | Caches and selection reset | Must preserve |
| Permission-limited provider | Sees only granted appointments | Catalog missing |
| Disabled operator | Cannot use calendar mutations | Session deactivation exists; calendar commands do not re-check |
| RTL Arabic | Platform-convention paging | CAL-D-019 approved |
| Location reassignment | Updates `location_id` / Core `OwnerKey` | Field exists; hierarchy unused |

## 8. Platform requirements

- Equal functional behavior on iOS and Android.
- Platform differences allowed only for native scrolling physics and RTL platform conventions.
- Use Expo SDK 57 APIs as installed.
- Development builds are required for native verification.
- Tablet and landscape are out of the first replacement scope.

## 9. Accessibility requirements

- Every interactive day, slot, event, overflow chip, and navigation control has an accessible name.
- Screen-reader users can move to previous/next period without swiping.
- Pinch, drag-reschedule, resize, and long-press create each have a non-gesture alternative.
- Focus order follows visual order in LTR and RTL.
- Do not rely on color alone for appointment type, status, or out-of-hours distinction.

## 10. Remaining blockers

See Document 07. Implementation of status workflow, Core permission enforcement, hierarchical resource views, and optional-patient Core apply remains blocked until the listed Core contracts are verified.
