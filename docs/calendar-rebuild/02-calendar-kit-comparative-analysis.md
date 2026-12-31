# Document 02 — Calendar Kit Comparative Analysis

| Field | Value |
| --- | --- |
| Reference repository | https://github.com/howljs/react-native-calendar-kit |
| Local clone | `D:/reference/react-native-calendar-kit` |
| Commit | `f1b97f9771daf23ecc93cef3de0faee09f3a2b21` |
| Version | `2.5.6` (2025-10-10) |
| License | MIT, Copyright (c) 2024 howljs |
| Dentrooper baseline | `6df877c74003718097d11a46319521c45e18cf98` |

Calendar Kit was studied as source, not as a candidate dependency. Dentrooper will build its own engine.

## 1. Reference architecture

Calendar Kit is a timeline calendar for day / multi-day / week / resource views. It is not a month-grid product.

```
CalendarContainer (providers, range, zoom, drag state)
  CalendarHeader (day bar list, all-day events)
  CalendarBody
    vertical Gesture Handler ScrollView
      TimeColumn
      CalendarListView -> CalendarList -> HorizontalVirtualizedList
        BodyItem per page (TimelineBoard + Events + NowIndicator)
      Drag overlays
```

State is split across React context providers and small external stores (`storeBuilder.tsx`). Events are supplied by the host as an in-memory array. The library does not own persistence, tenancy, or synchronization.

Default date range is approximately two years before and after today (`constants.tsx` lines 22–32). That range is precomputed by `prepareCalendarRange` (`utils/utils.ts`).

## 2. Rendering and scrolling algorithms

### 2.1 Horizontal virtualization

`CalendarList` (`service/CalendarList/index.tsx`):

- Uses a horizontal `ScrollView`, not `PagerView`.
- Content width is `count * itemSize`.
- Visible range is derived from `scrollOffset`, `itemSize`, and `drawDistance` (default 600 px).
- `scrollOffset` is React state. `CalendarList` copies the Reanimated offset to JS with `runOnJS(setScrollOffset)` (`service/CalendarList/index.tsx` lines 138, 191–196). A fast fling can therefore paint a scrolled viewport before the mounted range catches up.
- `HorizontalVirtualizedList` mounts only `visibleRange.start..end`, absolutely positioned, and translates the container by the first visible item position.
- On Android/iOS it renders `RCTView` directly (`View.tsx`) to reduce wrapper cost.

This is the central performance pattern: continuous scrolling over a long content width, with a small mounted window.

### 2.2 Render-ahead

`pagesPerSide` defaults to 2 (`CalendarContainer.tsx` line 122). Event packing in `EventsProvider` loads `offset * pagesPerSide` days around the visible date. Horizontal draw distance is independent of React page index.

### 2.3 Native paging versus virtualized scrolling

Calendar Kit uses `snapToInterval` / `disableIntervalMomentum` rather than a native pager. Momentum and snapping are ScrollView behaviors. Dentrooper uses `react-native-pager-view`, which gives native page snapping but couples navigation to discrete children and remounts.

### 2.4 Vertical timeline

`CalendarBody.tsx` wraps the timeline in one vertical `ScrollView`. `offsetY` is a shared value updated from `onScroll`. All visible day columns share that offset. Extra height (`EXTRA_HEIGHT = 300`) pads the board.

Dentrooper mounts an independent vertical ScrollView on every rendered week/day page and re-runs initial scroll-to-now per page.

### 2.5 Header and body synchronization

`useLinkedScrollGroup` mirrors horizontal offsets between the day bar and the grid. Active scroller identity prevents feedback loops. Dentrooper month weekday header is static; week day headers live inside each pager page.

### 2.6 JS-thread costs inside Calendar Kit

Calendar Kit is not purely UI-thread:

- `CalendarList` `useAnimatedReaction` calls `runOnJS(setScrollOffset)` and `runOnJS(handleColumnChanged)` on offset changes (lines 191–197). Visible-range updates therefore pass through React state.
- Initial scroll uses `setTimeout(..., 0)` (lines 246–261).
- `useSyncedList` debounces `onDateChanged` by 150 ms (lines 95–109).
- RTL is explicitly unimplemented (`CalendarContainer.tsx` line 141).

These are weaknesses. The architectural win is virtualization and shared scroll ownership, not the absence of JS work.

## 3. Gesture architecture

`CalendarBody.tsx` lines 294–301 compose:

- pinch-to-zoom
- drag-to-edit
- drag-to-create

Android requires long-press (200 ms) before drag activation. iOS races the gestures without that delay.

Pinch zoom updates `timeIntervalHeight` on the UI thread and adjusts vertical offset to keep the focal point (`usePinchToZoom.tsx`). Drag math lives in worklets (`useDragEventGesture.tsx`, `useDragToCreateGesture.tsx`) with `dragStep` snapping (default 15 minutes).

Haptics are optional peer dependencies (`expo-haptics` or `react-native-haptic-feedback`). Dentrooper currently has neither as a direct dependency.

Nested scrolling is simpler in Calendar Kit because vertical and horizontal scrollers are distinct axes of one timeline, not a pager containing multiple vertical lists.

## 4. Event layout algorithms

`utils/eventUtils.ts`:

1. Filter events to the loaded unix range.
2. Expand recurrence through `rrule`.
3. Split cross-midnight events with `divideEvents`.
4. Pack regular events with either `handleNoOverlap` (column packing + span expansion) or `handleOverlap` (stacked overlap with width expansion).
5. Pack all-day events into week rows.

Deterministic sort: start, title, longer duration first (`sortEvents`, lines 471–493).

Dentrooper uses connected overlap clusters, greedy columns, a visibility cap of 3, and a +N chip. That visual contract is product-specific and should be preserved unless UX approval changes it. Calendar Kit's overlap mode is a different visual language.

Calendar Kit splits multi-day timed events. Dentrooper can clip a loaded event to a day, but month maps and start-time queries do not load or display continuation days reliably (CAL-F-007).

## 5. State and data management

Calendar Kit expects the host to fetch events (`apps/docs/docs/guides/fetch-events.md`). `EventsProvider` recomputes packed events when the visible date or event array changes. There is no database subscription model.

Dentrooper is local-first: WatermelonDB observers, provider filters, clinic isolation, prefetch, and sync. Adopting Calendar Kit's "pass all events" model would be a regression for large clinic datasets and offline guarantees.

## 6. Platform-specific behavior

| Concern | Calendar Kit | Dentrooper |
| --- | --- | --- |
| iOS / Android | Shared JS engine; Android drag long-press | Shared PagerView; axis lock + platform nested-scroll flags |
| Web | Optional; `IS_WEB` disables some swipe | Web is not a production target; pager-view blocks export |
| RTL | TODO, forced false | App supports Arabic RTL; calendar paging RTL must be specified |
| Haptics | Optional peers | Not used on calendar |
| New Architecture | Release notes include new-arch fixes | App is Expo 57 / RN 0.86 |

## 7. Tests and examples

- Example app under `apps/example`.
- Docusaurus docs under `apps/docs`.
- Package test script exists; `src/__tests__/index.test.tsx` is a todo. Do not treat Calendar Kit as a verified algorithm suite.

## 8. Strengths

- Continuous date index instead of remounting a pager window.
- Virtualized horizontal window keyed by date index.
- Shared vertical offset.
- UI-thread pinch and drag math.
- Timezone-aware date utilities via Luxon.
- Cross-day event splitting.
- Configurable overlap versus column packing.
- Resource view and all-day row as first-class timeline features.
- MIT license permits study and, if ever needed, attributed reuse. Reuse is still discouraged: Dentrooper needs its own engine, visual identity, and data ownership.

## 9. Weaknesses and patterns not to adopt

| Pattern | Why not adopt as-is |
| --- | --- |
| Install `@howljs/calendar-kit` | Task requires a custom engine; library does not own WatermelonDB, clinic tenancy, or Dentrooper visuals |
| Host-supplied full event arrays | Unbounded memory and no reactive local queries |
| Default ±2 year precomputed range without virtualization of date metadata cost | Acceptable for a library demo; Dentrooper should compute dates from indexes without materializing unbounded arrays |
| `runOnJS(setScrollOffset)` on every offset change | Recreates JS work on the gesture path and can leave the virtualized window behind a fast fling |
| LayoutProvider 200 ms `DEBOUNCE_TIME` before children mount (`LayoutProvider.tsx` lines 29–37, 45–53; `constants.tsx` line 62) | First layout can render an empty calendar body |
| 150 ms date-change debounce and `setTimeout(0)` initial scroll | Arbitrary delays |
| Unimplemented RTL | Dentrooper requires Arabic |
| Calendar Kit theme | Conflicts with Dentrooper design system |
| `rrule` recurrence | Recurrence is deferred. Do not add `rrule` in this rebuild. |
| Lodash helpers | Unnecessary new dependencies |
| Resource calendar copy | Calendar Kit resource columns are a UI pattern only. Dentrooper resource identity must come from hierarchical Core locations, not from a copied resource model. |
| Month grid absence | Dentrooper month view is a required existing feature |

## 10. Subsystem comparison

| Subsystem | Dentrooper today | Calendar Kit | Adopt for Dentrooper |
| --- | --- | --- | --- |
| Horizontal navigation | 25-page PagerView, recenter remount, render radius 1 | Virtualized snapping ScrollView | Virtualized date window, keep PagerView only if it can meet blank-page requirements (see Document 04 alternatives) |
| Vertical scroll | Per-page ScrollView | One shared timeline scroller | Shared scroller |
| Header sync | Per-page headers | Linked horizontal lists | Linked or derived header from viewport date |
| Gestures | JS axis lock | Gesture Handler composition | UI-thread arbitration |
| Zoom | Fixed hour height (day view stretches to fill) | Pinch changes interval height | Approved. Implement after navigation is stable. |
| Drag create/edit | Tap slot + sheet/form | Long-press drag | Approved after navigation is stable. |
| Date engine | Local day keys + `Date` | Luxon + unix index | Reevaluate established timezone libraries against a custom module (CAL-T-005, CAL-D-020). |
| Overlap layout | Clusters, cap 3, +N | Column pack or stacked overlap | Preserve Dentrooper visuals; keep deterministic sort. Overflow becomes interactive. |
| Data | Watermelon window caches | In-memory props | Keep Watermelon ownership |
| Timezone | Implicit device local | Explicit zone | Display in the device timezone. Do not change persisted instants. |
| Resources | Flat location picker | Resource columns | Hierarchical Core locations after contract extension. |
| Tests | Partial unit tests | Essentially none | Dentrooper must exceed both |

## 11. Dependency compatibility and licensing

Calendar Kit 2.5.6 depends on `luxon`, `rrule`, and lodash packages. Peers: React, React Native, Gesture Handler, Reanimated, optional haptics.

Dentrooper already has Gesture Handler `~2.32.0`, Reanimated `^4.5.1`, and worklets `0.10.1`. It does not have Luxon or rrule.

CAL-T-001 requires reevaluating custom date utilities against established timezone solutions. `dayjs` is already a dependency; `dayjs` timezone plugins are not installed. Luxon remains a candidate. A custom IANA/DST engine is no longer the default. Any new date/timezone dependency still needs demonstrated benefit and explicit approval (CAL-D-020). Introducing rrule remains unjustified while recurrence is deferred.

MIT requires retaining copyright if substantial Calendar Kit code is copied. The implementation plan is to adopt principles, not copy source. Any later copied snippet requires license notice and a recorded decision.

## 12. Architectural principles worth adopting

1. Date identity is an index in a calendar range, not a pager child position after remount.
2. Mount only the visible window plus overscan.
3. One vertical timeline offset.
4. Gesture math on the UI thread.
5. Split events at day boundaries before layout.
6. Pack events from a bounded visible-date set.
7. Keep the renderer ignorant of persistence.

These principles can be implemented inside `features/appointments` without adding Calendar Kit as a dependency.
