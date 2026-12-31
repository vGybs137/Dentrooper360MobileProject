# Document 04 — Target Architecture Design

| Field | Value |
| --- | --- |
| Status | CAL-T-001 finalized. Implementation is not authorized. |
| Baseline | `6df877c74003718097d11a46319521c45e18cf98` |
| Constraint | Custom engine inside existing mobile architecture. Calendar Kit is reference only. |

## 1. Design goals

- Deterministic viewport: date identity comes from an index, not from a remounted pager child.
- No blank supported pages during navigation.
- Shared vertical timeline within each timed view.
- UI-thread gesture handling.
- Interval-overlap queries.
- Separate rendering, viewport, temporal, layout, data access, and scheduling responsibilities.
- Centralized appointment mutation commands.
- Bounded caches and subscriptions.
- Multi-provider and resource columns designed before engine interfaces freeze.
- Device-timezone display; persisted instants unchanged.
- Optional patients without fake Core patients.
- Core-authoritative synchronization preserved.
- Feature-flagged parallel replacement.

## 2. Architectural alternatives

### 2.1 Horizontal navigation

| Option | Description | Advantages | Disadvantages |
| --- | --- | --- | --- |
| A. Keep PagerView | Incremental | Smaller rewrite | Finite child list and remounts remain |
| B. Virtualized snapping ScrollView | Continuous content width, mounted window | Matches the blank-page goal | Must reimplement snap, RTL, and platform physics |
| C. FlashList/Recycler horizontal | Recycle views | Mature recycling | Extra dependency; large stateful pages |

**Selection (CAL-D-010):** Option B, subject to prototype gate CAL-T-004. Option A is the fallback only if the prototype fails on both platforms. Option C is not preferred.

### 2.2 Date and timezone library

Approved display rule (CAL-D-003): show appointments in the device timezone. Do not rewrite persisted instants.

| Option | Advantages | Disadvantages |
| --- | --- | --- |
| Custom `Date` + day keys | No new dependency | DST and zone rules stay hand-written |
| `dayjs` + utc/timezone plugins | `dayjs` is already installed | Plugins are not installed; plugin correctness must be proven |
| Luxon | Used by Calendar Kit; explicit zones | New dependency |
| Temporal / polyfill | Modern API | Not an established React Native 0.86 path without extra packages |

**Selection:** Do not build a custom IANA engine as the default. CAL-T-005 compares `dayjs` timezone plugins and Luxon with DST fixtures. The winner requires CAL-D-020 approval before any new package is added. Existing day keys remain the public date identity.

### 2.3 Resource model

| Option | Advantages | Disadvantages |
| --- | --- | --- |
| New room and chair tables | Familiar resource calendar | Duplicates Core locations; violates the approved hierarchy direction |
| Hierarchical `locations` | Matches Core `TB_Location` and existing appointment `location_id` | Requires contract, schema, and sync changes |

**Selection:** Resource scheduling uses typed hierarchical locations. No redundant room or branch entities. Dental-chair representation is unresolved (CAL-D-025).

### 2.4 State

Viewport state: React local state plus Reanimated shared values.  
Clinical records: WatermelonDB.  
Preferences: existing Zustand stores, extended for snap interval if needed.  
No global store that duplicates appointment rows.

## 3. Module boundaries

```
features/appointments/
  calendar-engine/
    temporal/               # device-local civil dates, DST-safe bounds
    coordinates/            # time <-> Y, index <-> offset, snap
    viewport/               # date index, column identity, overscan
    virtualization/         # horizontal window, date/column keys
    gestures/               # axis lock, pinch, drag, long-press
    timeline/               # shared vertical offset
    layout/                 # overlap, overflow, out-of-hours distinction
  presentation/
  data/                     # overlap queries, bounded cache, location tree
  scheduling/               # shared validation and mutation commands
```

Exact folder names may follow existing `utils/calendar`, `hooks`, `components`, and `services` if responsibilities stay separated.

Engine interfaces are designed for:

- date pages
- provider columns
- location/resource columns

before CAL-T-010 production views freeze.

## 4. Responsibilities

| Module | Owns | Must not own |
| --- | --- | --- |
| Presentation | Rendering, tokens, accessibility | Queries, writes, sync |
| Temporal | Device-local day keys, ranges, DST-safe bounds | Persistence rewriting, gestures |
| Coordinates | Minutes/Y, snap, zoom scale | Business validation |
| Viewport | Visible date, column set, overscan | Fetch policy beyond requesting a window |
| Virtualization | Which pages/columns mount | Packing rules |
| Gestures | Pan/pinch/drag ownership | Persistence |
| Layout | Overlap columns, overflow, clipping, out-of-hours styling inputs | Database |
| Data access | Overlap queries, location tree, bounded observers | Drawing |
| Scheduling | Shared validation, overlap warnings, resource-conflict checks once policy exists | Scroll offset |
| Lifecycle commands | Create/update/delete/reschedule/resize/status/location reassignment | Gesture recognition |
| Authorization | Permission and disabled-operator checks | Calendar pixels |
| Backend/sync | Persistence, conflict, tenant rules, contract extensions | Calendar pixels |

## 5. Data contracts

### 5.1 Civil date and instant

- Public date identity remains `DayKey` (`YYYY-MM-DD`) and `YearMonth`, interpreted in the device timezone.
- Stored `start_time` / `end_time` remain instants. Display converts instant → device-local civil time. Writes convert device-local input → instant.

### 5.2 Viewport

```
CalendarViewport {
  view: "month" | "week" | "day" | "providers" | "resources"
  anchorDayKey: DayKey
  columnKind: "date" | "provider" | "location"
  columnIds: string[]
  visibleStartIndex: number
  visibleEndIndex: number
  overscan: number
  timelineOffsetY: number
  hourHeight: number
  snapMinutes: number
}
```

### 5.3 Appointment interval query

```
loadAppointmentsOverlapping({
  providerIds,          // granted providers for the active view
  locationIds?,         // optional resource filter
  rangeStartMs,         // inclusive device-local start of first visible day
  rangeEndMs            // exclusive device-local start of the next day after the window
})
```

Predicate: `start_time < rangeEndMs AND end_time > rangeStartMs`, plus clinic scope and granted provider/location filters.

### 5.4 Location tree

Target location record, after verified Core projection:

```
LocationNode {
  id, coreId,
  parentId,             // null or self for roots, matching Core Parent_Location semantics once verified
  locationType,         // verified Core LocationType values only
  nameEn, nameAr, nameFr,
  active, visible,
  recordStatus?
}
```

Until those fields are on the wire, resource views cannot ship. Current contracts carry names only.

Appointment `location_id` continues to identify one Core location. Resource columns are locations whose verified type is a bookable descendant, not a new entity.

### 5.5 Layout input

`TimedEventInput` remains id, startMinutes, endMinutes after day clipping. Out-of-hours segments remain in the layout with a distinction flag. Continuation segments use appointment id plus day key.

## 6. State ownership

| State | Owner |
| --- | --- |
| Selected day | `calendarSelectionStore` |
| View mode / preferences / snap | Zustand stores |
| Viewport index, columns, zoom, offset | Calendar engine |
| Appointment rows | WatermelonDB |
| Location tree | WatermelonDB after schema/sync extension |
| Derived maps | Bounded cache |
| Form drafts | Existing form stores |
| Permissions | Session/auth layer; calendar reads grants, does not invent them |
| Sync status | `core/sync` |

## 7. Data flows

### 7.1 Navigation

```
UI-thread scroll/pinch
  -> date/column index
  -> viewport + overscan
  -> mount keyed pages/columns
  -> overlap query for granted providers/locations
  -> layout
  -> presentation
```

### 7.2 Appointment write

```
intent (form, quick-add, add-patient, drag, resize, long-press, status, location)
  -> authorization / disabled-operator check
  -> shared scheduling command
  -> Watermelon transaction
  -> requestSync
```

All create paths use the same command. Provider overlap warns and does not block. Invalid intervals reject. Resource conflicts follow CAL-D-024 once decided.

## 8. Rendering lifecycle

1. Engine mounts with restored selected day, view, and column mode.
2. Temporal module computes the initial index in the device timezone.
3. Virtualizer mounts visible + overscan pages or columns.
4. Data layer loads overlapping appointments.
5. Shared timeline offset and hour height apply.
6. Navigation changes keys; no pager remount.
7. Clinic/provider/permission change drops caches and rebinds.

## 9. Gesture lifecycle

1. Touch begins undecided.
2. After slop, axis lock chooses horizontal or vertical.
3. Pinch may run with the timeline after navigation is stable.
4. Drag/resize/create require long-press or an explicit handle.
5. Sheets take ownership explicitly.
6. Cancel restores idle without committing.

## 10. Caching and invalidation

- Live observers: visible window plus neighbor radius, overlap predicate.
- Soft cache: bounded derived maps.
- Invalidate on appointment, location, working-hours, locale, provider, permission, and clinic changes.
- No drag-time pause of correctness-critical loads.
- Multi-provider and resource views must keep observer counts bounded by visible columns, not by the whole clinic history.

## 11. Backend, database, and synchronization integration

Rendering work can start behind a flag without wire changes. Approved product features require later authorized contract work:

| Change | Why | Blocker |
| --- | --- | --- |
| Reject `end <= start` on mobile push and Core push | CAL-D-007 | Implementation approval of CAL-T-018 |
| Description length alignment | CAL-F-028 | Same |
| Core apply of optional-patient appointments | CAL-D-006; no fake patients | Core SQL change; REQ-039; maintainer execution |
| Project verified location hierarchy fields | CAL-D-016 | Maintainer confirmation of `TB_Location` columns; SQL package, cloud schema, Watermelon schema, payloads |
| Status catalog and transitions | CAL-D-018 | CAL-Q-009 |
| Permission catalog and enforcement | CAL-D-009, CAL-D-026 | CAL-Q-010 / REQ-Q-017 |
| Resource overlap enforcement | CAL-D-024 | Policy decision |
| Recurrence | Deferred | CAL-D-017 |

Locations must continue to sync before appointments. Parent rows must exist before children if parent identifiers are added. Inactive/invisible semantics cannot be designed until `Active` / `Visible` values are verified.

Core conflict policy stays hop-local until a separate sync task implements REQ-043/REQ-044 user revert. This rebuild does not invent that path.

## 12. Diagrams

```mermaid
flowchart TB
  UI[Calendar presentation]
  VP[Viewport columns and virtualization]
  GE[UI-thread gestures]
  TM[Device-local temporal engine]
  LY[Layout]
  DA[Bounded overlap data]
  SC[Scheduling commands]
  AZ[Permissions and disabled-operator checks]
  LOC[Hierarchical locations]
  DB[(WatermelonDB)]
  SY[core/sync]
  API[Backend mobile sync]
  CORE[Core via Windows service]

  GE --> VP
  VP --> TM
  VP --> UI
  DA --> LY
  LOC --> DA
  LY --> UI
  UI --> AZ
  AZ --> SC
  SC --> DB
  DA --> DB
  LOC --> DB
  DB --> SY
  SY --> API
  API --> CORE
```

## 13. Architecture decision records

### CAL-ADR-001 — Custom engine, not Calendar Kit

### CAL-ADR-002 — Virtualized snapping scroller after CAL-T-004

### CAL-ADR-003 — Shared vertical timeline within each timed view

### CAL-ADR-004 — Overlap queries

### CAL-ADR-005 — Established timezone solution preferred over a custom IANA engine

CAL-T-005 selects `dayjs` plugins or Luxon. CAL-D-020 records the dependency approval.

### CAL-ADR-006 — Parallel flagged replacement

### CAL-ADR-007 — Rendering rebuild does not by itself change wire contracts

Approved product features that need contract work are separate tasks.

### CAL-ADR-008 — Hierarchical locations, not new room/chair tables

### CAL-ADR-009 — Centralized mutation commands for every create and edit path

### CAL-ADR-010 — Device timezone display; persisted instants unchanged

### CAL-ADR-011 — Optional patients; no fake Core patients

### CAL-ADR-012 — Permission checks fail closed until a verified Core catalog exists

## 14. Compatibility

- Watermelon schema stays unchanged until authorized location/status/permission migrations.
- Public appointment exports used by patients, recalls, and settings remain compatible or are versioned in the same authorized task.
- RTL paging follows platform conventions.
- Legacy calendar remains until Document 06 gates pass.
