# Document 05 — Implementation Roadmap

| Field | Value |
| --- | --- |
| Status | Proposed; implementation not authorized |
| Strategy | Build the replacement beside the legacy calendar. Remove legacy only after Document 06 gates. |
| Branch | `feature/calendar-improvements` in worktree `D:/Dentrooper360-calendar` |

No task in this roadmap is authorized by the existence of this document.

## Phase 0 — Approvals and characterization

### CAL-T-001 — Close blocking decisions

- Objective: Record answers for CAL-D-001 through CAL-D-020 that block engine behavior.
- Scope: Decision register only.
- Dependencies: None.
- Affected modules: Documentation.
- Deliverables: Updated Document 07 with approved/rejected decisions.
- Acceptance: Every blocked requirement in Document 03 has an explicit decision.
- Tests: None.
- Risks: Implementing against implicit rules.
- Rollback: Not applicable.
- Approval: Maintainer / stakeholders.

### CAL-T-002 — Characterization tests for current contracts

- Objective: Freeze current layout, pager-window, DST, and query behaviors as tests before replacement.
- Scope: Mobile unit tests only. Include existing timed-layout tests in `test:hardening` if they are currently omitted.
- Dependencies: CAL-T-001 for any contract that will change; otherwise can start for preserve-only contracts.
- Affected modules: `mobile-app` tests, `scripts/run-hardening-tests.mts`.
- Deliverables: Tests for overlap layout, day clipping, week window, 60-minute slot snap, view-switch selection, overflow chip behavior, and documented query predicates.
- Acceptance: Tests fail if current preserve-only contracts change accidentally. Current defects are asserted as current, not as target.
- Tests: `npm run test:hardening`, `npm run check`.
- Risks: Encoding current defects as desired behavior. Defects must be asserted as current, not as target, where they will change.
- Rollback: Delete added tests.
- Approval: Maintainer authorization to add tests.

### CAL-T-003 — Device reproduction of known navigation problems

- Objective: Confirm or refute blank pages, jumps, and chunky vertical scroll on physical devices.
- Scope: Manual/protocol measurement of the legacy calendar. No production code changes.
- Dependencies: None.
- Deliverables: Trace notes attached to CAL-F-001–006.
- Acceptance: Each known problem is marked runtime-confirmed or not reproduced, with device and build type.
- Tests: Document 06 gesture scenarios on legacy build.
- Risks: Debug-build results misread as release behavior.
- Rollback: Not applicable.
- Approval: Access to devices.

## Phase 1 — Engine foundations (no user-facing swap)

### CAL-T-004 — Horizontal virtualization prototype

- Objective: Prove a date-indexed snapping scroller can navigate months/weeks/days on iOS and Android without blank pages.
- Scope: Isolated prototype under the appointments feature or a throwaway branch path that does not replace production schedule. No new dependency unless CAL-D-021 approves one.
- Dependencies: CAL-T-001 architecture direction, CAL-T-003.
- Affected modules: appointments presentation prototype.
- Deliverables: Prototype, measurements, go/no-go for CAL-ADR-002.
- Acceptance: Rapid fling shows destination content; no remount recenter; RTL direction recorded.
- Tests: Prototype gesture script on both platforms.
- Risks: Snap physics differ by platform.
- Rollback: Delete prototype.
- Approval: Maintainer.

### CAL-T-005 — Civil-time and coordinate engine

- Objective: Deterministic day/week/month bounds and time-to-Y conversion, DST-safe.
- Scope: Pure functions and unit tests. No UI swap.
- Dependencies: CAL-T-002.
- Affected modules: `utils/calendar` or new temporal module.
- Deliverables: Engine + tests for leap day, DST, week start, Sunday day-view rule.
- Acceptance: Window end equals next civil midnight, not start+24h, on DST days.
- Tests: Unit tests in hardening gate.
- Risks: Diverging from existing day-key helpers.
- Rollback: Keep old helpers until callers migrate.
- Approval: None beyond implementation authorization.

### CAL-T-006 — Overlap appointment queries

- Objective: Load appointments that intersect a civil range.
- Scope: Prefetch, month cache, week cache, day free hours, search range queries.
- Dependencies: CAL-T-005.
- Affected modules: appointment data hooks/services.
- Deliverables: Shared overlap query helper; tests with synthetic overnight fixtures.
- Acceptance: An appointment starting before the window and ending inside it is returned.
- Tests: Unit tests with mocked/local Watermelon if available; otherwise query-builder tests plus manual DB fixture.
- Risks: Broader queries increase row counts; must remain indexed by provider/start and filtered by end in memory if needed.
- Rollback: Restore start-time predicates.
- Approval: Required because visible calendar data can change.

### CAL-T-007 — Layout engine consolidation

- Objective: One layout path for day/week timed events, including continuation segments.
- Scope: Existing timed-event-layout plus day clipping. Preserve current visual overflow contract unless CAL-D-014/UX changes it.
- Dependencies: CAL-T-005, CAL-T-006, CAL-D-004, CAL-D-005.
- Deliverables: Layout tests for overnight, identical starts, dense overlap.
- Acceptance: Deterministic positions for documented fixtures.
- Tests: Layout unit tests in hardening gate.
- Risks: Visual drift.
- Rollback: Keep current layout functions.
- Approval: UX if clipping rules change.

## Phase 2 — Replacement views behind a flag

### CAL-T-010 — Virtualized month/week/day viewport

- Objective: Production-quality virtualizer with overscan and date keys.
- Dependencies: CAL-T-004 go decision, CAL-T-005.
- Affected modules: appointments calendar presentation.
- Deliverables: Viewport module used by a flagged schedule host.
- Acceptance: Document 06 blank-page and jump scenarios pass on the flagged engine.
- Tests: Gesture scenarios, unit tests for range math.
- Risks: Memory growth if overscan is unbounded.
- Rollback: Flag off; legacy calendar remains.
- Approval: Implementation authorization.

### CAL-T-011 — Month engine including week strip

- Objective: One month viewport; week strip derived from selected day, not a second remounting pager.
- Dependencies: CAL-T-010.
- Deliverables: Month presentation matching current sheet/quick-add behavior.
- Acceptance: Existing month interactions preserved; no dual-window desync.
- Tests: Month navigation and sheet scenarios.
- Risks: Sheet animation regressions.
- Rollback: Flag off.
- Approval: UX review.

### CAL-T-012 — Shared timeline and gesture arbitration

- Objective: One vertical offset; UI-thread axis lock.
- Dependencies: CAL-T-010.
- Deliverables: Week/day timeline.
- Acceptance: Vertical offset preserved across adjacent periods; diagonal pans have one owner.
- Tests: Gesture scenarios on both platforms.
- Risks: Nested sheet gestures.
- Rollback: Flag off.
- Approval: Implementation authorization.

### CAL-T-013 — Viewport preservation and view switching

- Objective: Switching month/week/day preserves selected day and, where applicable, timeline offset. Inactive heavy trees do not keep unbounded subscriptions. Fixes CAL-F-021 and CAL-F-022.
- Dependencies: CAL-T-011, CAL-T-012, CAL-T-014.
- Acceptance: View switch does not jump date; visible period matches `selectedDayKey`; ignored pager events do not write selection; subscription count stays within Document 06 limits.
- Rollback: Flag off.

### CAL-T-014 — Bounded reactive data window

- Objective: Overlap queries, bounded observers, no drag-delay empty grids.
- Dependencies: CAL-T-006.
- Acceptance: Rapid navigation shows last-known or loaded events; subscription bound held; clinic switch clears state.
- Tests: Cache unit tests; manual clinic-switch.
- Risks: Over-fetch.
- Rollback: Flag off.
- Approval: Required if query semantics change user-visible data.

## Phase 3 — Appointment lifecycle alignment

### CAL-T-015 — Command-layer writes

- Objective: Move create/update/delete orchestration out of form components into scheduling commands without changing wire behavior.
- Dependencies: CAL-T-001.
- Acceptance: Existing create/edit/delete still work offline and sync.
- Tests: Existing form flows; add command tests.
- Risks: Accidental validation changes.
- Rollback: Revert command extraction.
- Approval: Implementation authorization.

### CAL-T-016 — Approved scheduling rules

- Objective: Implement only approved overlap/overbooking/out-of-hours visibility rules.
- Dependencies: CAL-D-001, CAL-D-005, CAL-T-015.
- Acceptance: UI and commands enforce the same approved rules.
- Tests: Validation unit tests.
- Approval: Business.

### CAL-T-017 — Accessibility for navigation and any new gestures

- Dependencies: CAL-T-010–013; CAL-D-011/012 if those features are in scope.
- Acceptance: Screen-reader period navigation; labels preserved; non-gesture alternatives for approved gestures.
- Tests: Manual accessibility pass on iOS and Android.

### CAL-T-018 — Backend/sync changes only if approved

- Objective: Apply approved server validations or contract fixes (patient requirement, interval checks, description length). Rendering work does not change FullClinic pull, Core SQL, or REQ-043/044 handling.
- Dependencies: CAL-D-006, CAL-D-007. CAL-F-028 if description alignment is approved.
- Scope: Explicitly authorized backend/sync files only. No Core SQL execution by agents.
- Acceptance: Contract tests updated; Core-authoritative policy unchanged.
- Rollback: Revert backend commit.
- Approval: Mandatory.

### CAL-T-019 — Optional professional gestures

- Objective: Pinch, drag-reschedule, resize, long-press create — only those approved.
- Dependencies: CAL-T-012, CAL-T-015, CAL-T-016, CAL-D-011, CAL-D-012.
- Acceptance: Snap, cancel, and persistence use scheduling commands; accessibility alternatives exist.
- Rollback: Feature flags.

## Phase 4 — Verification and cutover

### CAL-T-020 — Performance and regression campaign

- Dependencies: CAL-T-010–017, and CAL-T-019 if in scope.
- Deliverables: Document 06 results.
- Acceptance: Release criteria in Document 06.
- Approval: Maintainer sign-off.

### CAL-T-021 — Legacy removal

- Objective: Remove legacy pager calendar only after CAL-T-020.
- Dependencies: CAL-T-020.
- Risks: Missed consumer of legacy internals.
- Rollback: Revert removal commit.
- Approval: Explicit.

## Sequencing

```
CAL-T-001
  -> CAL-T-002, CAL-T-003
    -> CAL-T-004, CAL-T-005
      -> CAL-T-006, CAL-T-007
        -> CAL-T-010, CAL-T-014
          -> CAL-T-011, CAL-T-012
            -> CAL-T-013, CAL-T-015, CAL-T-017
              -> CAL-T-016, CAL-T-018, CAL-T-019 (as approved)
                -> CAL-T-020
                  -> CAL-T-021
```

## Rollback strategy

Until CAL-T-021, the production schedule route continues to render the legacy calendar when the replacement flag is off. Data writes remain on the existing Watermelon schema so rollback does not require a database migration.
