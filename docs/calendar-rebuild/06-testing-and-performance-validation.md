# Document 06 — Testing and Performance Validation

| Field | Value |
| --- | --- |
| Status | Plan only. No performance measurements were taken. |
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

Legacy characterization tests land in CAL-T-002 before the engine swap.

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
- Location parent/child sync order after CAL-T-023.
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
