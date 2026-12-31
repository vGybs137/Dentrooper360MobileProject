# Document 04 — Target Architecture Design

| Field | Value |
| --- | --- |
| Status | Proposed; not approved for implementation |
| Baseline | `6df877c74003718097d11a46319521c45e18cf98` |
| Constraint | Custom engine inside existing mobile architecture. Calendar Kit is reference only. |

## 1. Design goals

- Deterministic viewport: date identity comes from an index, not from a remounted pager child.
- No blank supported pages during navigation.
- Shared timeline offset for week and day.
- Gesture ownership on the UI thread where the platform allows.
- Renderer independent of WatermelonDB and sync.
- Scheduling rules independent of React.
- Bounded caches.
- Preserve visual identity, offline writes, tenant isolation, and Core-authoritative sync.

## 2. Architectural alternatives

### 2.1 Horizontal navigation

| Option | Description | Advantages | Disadvantages |
| --- | --- | --- | --- |
| A. Keep PagerView, enlarge render radius, stop remounting | Incremental | Smaller rewrite | Native pager still wants a finite child list; unbounded navigation still needs a window or a huge child count |
| B. Virtualized snapping ScrollView (Calendar Kit pattern) | Continuous content width, mounted window | Matches the blank-page goal; no recenter remount | Must reimplement snapping, RTL, and iOS/Android physics carefully |
| C. FlashList/Recycler horizontal | Recycle views | Mature recycling | Extra dependency; calendar pages are large and stateful; gesture + snap coupling is harder |

**Selection:** Option B, subject to a prototype gate (CAL-T-004). Option A is the fallback if a bounded prototype cannot meet snap and accessibility requirements on both platforms. Option C requires a separate dependency approval and is not preferred.

PagerView is not retained as the primary engine unless the prototype fails. The known blank-page mechanism is the combination of finite remounting windows and unmounted children.

### 2.2 Date library

| Option | Advantages | Disadvantages |
| --- | --- | --- |
| Keep `Date` + day keys | No new dependency | DST and zone rules stay implicit |
| Luxon | Proven in Calendar Kit | New dependency |
| Small internal civil-time module | Fits existing day-key design; no dependency | Must be tested thoroughly |

**Selection:** Internal civil-time module built on existing day keys, using calendar-day arithmetic. Luxon is deferred unless tests prove the internal module insufficient (CAL-D-020).

### 2.3 State

Viewport state: React local state plus Reanimated shared values.  
Clinical records: WatermelonDB.  
Preferences: existing Zustand stores.  
No new global calendar store that duplicates appointment rows.

## 3. Module boundaries

All new calendar engine code remains inside `mobile-app/src/features/appointments/` unless a later approved architecture change creates a new owner. `core/database` and `core/sync` keep persistence and transport.

```
features/appointments/
  calendar-engine/          # proposed internal owner; kebab-case
    temporal/               # civil dates, ranges, DST-safe bounds
    coordinates/            # time <-> Y, index <-> offset
    viewport/               # visible range, overscan, selected date
    virtualization/         # horizontal window, recycling keys
    gestures/               # axis lock, pinch/drag if approved
    timeline/               # shared vertical offset, now indicator metrics
    layout/                 # existing timed-event-layout, evolved
  presentation/             # existing screens/components, thinned
  data/                     # window queries, bounded cache
  scheduling/               # validation, availability, write commands
```

Exact folder names require maintainer approval if they alter the current feature layout. Until then, the same boundaries can be expressed with the existing `utils/calendar`, `hooks`, `components`, and `services` folders, provided responsibilities stay separated.

Public feature exports remain the existing `index.ts` surface unless a consumer needs a new export.

## 4. Responsibilities

| Module | Owns | Must not own |
| --- | --- | --- |
| Presentation | Rendering, tokens, accessibility labels | Queries, writes, sync |
| Temporal | Day keys, week/month bounds, DST-safe starts/ends | Pixels, gestures |
| Coordinates | Minutes/Y conversion, page width, snap | Business validation |
| Viewport | Visible date, overscan, programmatic jumps | Appointment fetching policy beyond requesting a window |
| Virtualization | Which date pages mount | Event packing rules beyond asking layout |
| Gestures | Pan ownership, optional pinch/drag | Persistence |
| Layout | Overlap columns, overflow, clipping | Database |
| Data access | Interval queries, bounded observers, cache invalidation | Drawing |
| Scheduling | Working hours, duration, overlap policy as approved | Scroll offset |
| Lifecycle commands | Create/update/delete/reschedule writes | Gesture recognition |
| Backend/sync | Existing persistence, conflict, tenant rules | Calendar pixels |

## 5. Data contracts

### 5.1 Civil date

Existing `DayKey` (`YYYY-MM-DD`) and `YearMonth` remain the public date identity.

### 5.2 Viewport

```
CalendarViewport {
  view: "month" | "week" | "day"
  anchorDayKey: DayKey
  visibleStartIndex: number
  visibleEndIndex: number
  overscan: number
  timelineOffsetY: number
}
```

### 5.3 Appointment interval query

```
loadAppointmentsOverlapping({
  providerId,
  rangeStartMs,  // inclusive local start of first visible civil day
  rangeEndMs     // exclusive local start of the day after the last visible day
})
```

Predicate: `start_time < rangeEndMs AND end_time > rangeStartMs`, plus provider and clinic scope.

### 5.4 Layout input

Existing `TimedEventInput` remains: id, startMinutes, endMinutes after day and working-window clipping. Continuation segments use the same appointment id plus day key for React identity.

## 6. State ownership

| State | Owner |
| --- | --- |
| Selected day | Existing `calendarSelectionStore` |
| View mode / preferences | Existing Zustand stores |
| Viewport index and offset | Calendar engine viewport, not Watermelon |
| Appointment rows | WatermelonDB |
| Derived day maps | Bounded cache invalidated by observers and clinic/provider scope |
| Form drafts | React Hook Form / existing add-appointment store |
| Sync status | `core/sync` |

## 7. Data flows

### 7.1 Navigation

```
gesture/scroll offset (UI thread)
  -> date index
  -> viewport range + overscan
  -> mount date-keyed pages
  -> data layer ensures overlapping appointments for that range
  -> layout pure functions
  -> presentation
```

Scroll offset does not trigger Watermelon writes. Data loading may start as soon as the range changes; it must not block the gesture thread.

### 7.2 Appointment write

```
presentation intent
  -> scheduling command (validate approved rules)
  -> Watermelon transaction
  -> requestSync
  -> observers update derived maps
  -> layout recomputes
```

Drag-reschedule, if approved, uses the same command path as form edit.

## 8. Rendering lifecycle

1. Engine mounts with restored selected day and view.
2. Temporal module computes the initial index.
3. Virtualizer mounts visible + overscan pages with date keys.
4. Data layer loads overlapping appointments for the range.
5. Timeline applies shared offset.
6. On navigate, pages enter/leave by date key. No pager remount.
7. On clinic/provider change, caches drop and the engine rebinds to the active database.

## 9. Gesture lifecycle

1. Touch begins undecided.
2. After slop, axis lock chooses horizontal, vertical, or (if approved) pinch/drag.
3. Owner handles the gesture until end or cancel.
4. Competing sheets take ownership explicitly.
5. Cancel restores idle without committing a date change.

JS `setState` is not used to enable or disable the horizontal scroller on every touch move.

## 10. Caching and invalidation

- Live observers: visible range plus a small neighbor radius, queried by overlap.
- Soft cache: larger bounded radius of derived maps.
- Invalidate on appointment observer events, working-hours changes, locale/type changes, provider change, and clinic switch.
- Do not pause correctness-critical loads behind `isDragging` plus 200 ms. If load shedding is needed, show last-known maps and a non-blocking stale indicator; never an unexplained empty grid.
- Subscription count upper bound is a test assertion (Document 06).

## 11. Backend and synchronization integration

Default: no backend or sync protocol change for the rendering rebuild.

The replacement engine writes the same appointment fields through the same local-first path. Reschedule/resize, if approved, are ordinary `start_time` / `end_time` updates. Current contracts already carry those fields. They do not carry recurrence, resources, all-day, or timezone name.

A professional reschedule still has contract gaps that are not rendering work:

- Cloud and Core-push validators require start/end presence and do not require `start < end`. Core apply does (`04_SP_ApplyAppointmentSync.sql` lines 158–172, 373–379).
- Core apply requires a mapped patient GUID for create, update, and delete. Cloud allows a null patient (CAL-F-015).
- Core create also requires numeric location and provider.
- Mobile pull is watermark-based and currently FullClinic (CAL-F-026). There is no date-window appointment API.
- Types and working hours are Core → cloud only on the apply path (CAL-F-030, REQ-031).
- Core apply never returns `CONFLICT` (CAL-F-029). REQ-043/REQ-044 remain hop-local (CAL-F-032).

Backend changes are required only if stakeholders approve:

- server-side interval validation
- mandatory patient
- recurrence
- resources
- status workflow
- description-length alignment (CAL-F-028)

Core conflict policy stays: mobile push fails when the server row is newer than `lastPulledSince`; Core apply remains the later authoritative hop. This rebuild does not implement the unmet REQ-043/REQ-044 user-revert path.

## 12. Diagrams

```mermaid
flowchart TB
  UI[Calendar presentation]
  VP[Viewport and virtualization]
  GE[Gesture arbitration]
  TM[Temporal and coordinates]
  LY[Appointment layout]
  DA[Bounded appointment data]
  SC[Scheduling commands]
  DB[(WatermelonDB)]
  SY[core/sync]
  API[Backend mobile sync]
  CORE[Core via Windows service]

  GE --> VP
  VP --> TM
  VP --> UI
  DA --> LY
  LY --> UI
  UI --> SC
  SC --> DB
  DA --> DB
  DB --> SY
  SY --> API
  API --> CORE
```

## 13. Architecture decision records

### CAL-ADR-001 — Custom engine, not Calendar Kit

Adopt virtualization and shared-scroll principles. Do not add `@howljs/calendar-kit`.

### CAL-ADR-002 — Virtualized snapping scroller

Replace remounting PagerView windows with a date-indexed virtualized scroller, after prototype gate CAL-T-004.

### CAL-ADR-003 — Shared vertical timeline

Week and day views share one vertical offset.

### CAL-ADR-004 — Overlap queries

Visible windows load by interval overlap.

### CAL-ADR-005 — Internal civil-time module

No Luxon unless CAL-D-020 reverses this.

### CAL-ADR-006 — Parallel replacement

Legacy calendar remains until Document 06 gates pass.

### CAL-ADR-007 — No sync-contract change for the rendering rebuild

Rendering work does not alter wire contracts.

## 14. Compatibility

- Preserve Watermelon schema unless a later approved task adds fields.
- Preserve SecureStore keys, clinic isolation, and session epoch guards.
- Preserve public appointment exports used by patients, recalls, and settings.
- RTL paging direction is a product decision (CAL-D-019) and must be implemented explicitly; Calendar Kit does not provide it.
