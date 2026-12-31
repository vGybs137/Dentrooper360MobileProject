# Document 06 — Testing and Performance Validation

| Field | Value |
| --- | --- |
| Status | Plan only. No performance measurements were taken in this investigation. |
| Frame-budget references | 16.67 ms at 60 Hz; 8.33 ms at 120 Hz |
| Rule | Do not claim runtime improvement from source review. |

## 1. Test strategy

| Layer | Purpose |
| --- | --- |
| Unit | Civil time, coordinates, layout, query predicates, scheduling commands |
| Integration | Watermelon observers, clinic/provider scope, write + sync request |
| Component | Viewport mounting, accessibility labels, sheet interaction |
| Gesture | Axis lock, fling, reverse, cancel |
| Sync/security | Existing backend and mobile sync suites; no Core SQL by agents |
| Device performance | Release-like builds on physical iOS and Android |

Legacy characterization tests land in CAL-T-002 before the engine swap.

## 2. Regression matrix

| Scenario | Month | Week | Day | Search/form |
| --- | --- | --- | --- | --- |
| Open schedule cold / warm | Yes | Yes | Yes | Yes |
| Swipe next/previous | Yes | Yes | Yes | n/a |
| Rapid fling 5+ periods | Yes | Yes | Yes | n/a |
| Reverse mid-gesture | Yes | Yes | Yes | n/a |
| Jump to today | Yes | Yes | Yes | n/a |
| Select day / open sheet | Yes | Yes | n/a | n/a |
| Create / edit / delete | Yes | Yes | Yes | Yes |
| Quick-add | Yes | n/a | n/a | n/a |
| Working-hours closed day | n/a | Yes | Yes | Yes |
| Overlap +N | n/a | Yes | Yes | n/a |
| View switch preserves selected day | Yes | Yes | Yes | n/a |
| Slot snap 60 minutes unless CAL-D-013 changes it | n/a | Yes | Yes | Yes |
| Add-patient appointment vs schedule hours rule | n/a | n/a | n/a | Yes |
| Overnight appointment | Yes | Yes | Yes | Yes |
| DST boundary day | Yes | Yes | Yes | Yes |
| Week-start change | Yes | Yes | Yes | n/a |
| Locale ar/en/fr and RTL | Yes | Yes | Yes | Yes |
| Clinic switch | Yes | Yes | Yes | Yes |
| Offline create then sync | Yes | Yes | Yes | Yes |
| Provider cannot edit others | n/a | n/a | n/a | Yes |

## 3. Synthetic datasets

Use synthetic patients and appointments only.

| Dataset | Contents |
| --- | --- |
| Sparse | 0–3 appointments/day, 14-day window |
| Typical clinic day | 12–20 appointments, mixed durations, 2 overlaps |
| Dense | 40+ appointments/day, identical starts, nested overlaps, 5-way concurrency |
| Overnight | Appointments crossing midnight and week/month boundaries |
| DST | Locale with spring-forward and fall-back; appointments at 00:30 and 23:30 |
| Large history | 2 years of sparse data to prove bounded subscriptions |

## 4. Gesture stress scenarios

1. 30 consecutive week flings in one direction, then reverse.
2. Fling, catch mid-momentum, reverse.
3. Vertical scroll, then immediately horizontal swipe.
4. Diagonal pan from timed grid.
5. Open day sheet during a horizontal swipe.
6. Switch month -> week -> day during pending data load, including after each view has already been visited once.
7. Recenter the day window and confirm a stale page event cannot change the selected day.
8. Rotate or resize if tablets are in scope; otherwise record phone-only.

Record: blank frames, date after settle, whether destination events appeared, crashes.

## 5. Device matrix

Minimum:

| Device class | OS | Refresh |
| --- | --- | --- |
| Mid-range Android | Current supported Android | 60 Hz and 90/120 Hz if available |
| Recent iPhone | Current supported iOS | 60 Hz and 120 Hz if available |
| Older supported phone | Lowest OS the app supports | 60 Hz |

Debug builds may be used for diagnosis. Acceptance uses release-like builds (no remote debugger, production JS bundle).

## 6. Profiling procedure

1. Install a release-like build of the candidate engine and, separately, the legacy engine.
2. Load the same synthetic clinic fixture.
3. Warm the schedule screen.
4. Run each gesture scenario three times.
5. Capture:
   - JS FPS / UI FPS or equivalent platform traces
   - dropped frames
   - time to first destination content
   - memory before/after 50 period navigations
   - live appointment observer count
6. Repeat on both platforms.
7. Store traces with device model, OS, refresh rate, commit SHA, and dataset name.

Do not execute SQL against Core. Use local synthetic Watermelon fixtures or maintainer-provided sanitized exports.

## 7. Metrics

| Metric | How measured | Design reference |
| --- | --- | --- |
| Blank destination frames | Screen recording + frame inspection | Zero in supported scenarios |
| Unintended date jumps | Settled date vs expected | Zero |
| JS thread work during fling | Profiler | Avoid observer setup on the gesture-critical path |
| Time to populated destination | Timestamp first paint of events or empty-state | Set after baseline |
| Vertical scroll hitch | Trace during fast fling | Compare to legacy; thresholds after baseline |
| Memory growth | After 50 navigations | Bounded; no monotonic leak |
| Observer count | Instrumentation or debug counter | Documented maximum |
| Layout time dense day | Unit benchmark plus device | Set after baseline |

Acceptance thresholds for frame time are chosen after the legacy baseline is measured. The 16.67 ms / 8.33 ms figures are design references, not a promise of perfect delivery.

## 8. Memory and subscription limits

Proposed initial bounds, to be confirmed by measurement:

| Resource | Proposed bound |
| --- | --- |
| Live appointment observers | Visible range + 1 neighbor period, month and week not both live unless both views remain mounted |
| Soft-cached periods | Existing ±6 radius or smaller if memory requires |
| Mounted timed grids | Visible + overscan only |
| Inactive view trees | Must not retain live observers after CAL-T-013 |

## 9. Security and synchronization tests

- Live mobile pull currently returns FullClinic appointments (`MobileSyncService.ResolveScope`). Repository panel filters exist but are inactive until that resolver changes. Calendar queries remain provider-filtered.
- Clinic database isolation on switch.
- Mobile push conflict when `LastModifiedAt > lastPulledSince`.
- Offline write survives process death and later syncs.
- No appointment payloads in logs.
- Existing `MobilePushEngineTests`, `MobilePullEngineTests`, `CorePullAppointmentTests` remain green if backend/sync files change.
- Agents do not run Core SQL. Maintainer executes any Core apply verification.

## 10. Release acceptance criteria

The replacement may replace the legacy schedule only when all of the following are true:

1. Document 03 preserve-requirements pass on iOS and Android.
2. Supported navigation scenarios show zero blank grids and zero unintended date jumps in the recorded campaign.
3. Overnight/overlap query fixtures display on every intersected day required by CAL-D-004.
4. DST fixtures pass.
5. Subscription and memory bounds hold.
6. Offline create/edit/delete and sync conflict behavior match current policy.
7. `npm run check` passes. Backend/sync CI passes if those projects changed.
8. Accessibility period navigation works.
9. Maintainer signs CAL-T-020.
10. No performance claim is published without the traces in section 6.

Legacy removal is a separate approval (CAL-T-021).
