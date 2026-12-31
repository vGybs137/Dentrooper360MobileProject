# Document 05 — Implementation Roadmap

| Field | Value |
| --- | --- |
| Status | CAL-T-001 complete. Later tasks are not authorized. |
| Strategy | Build the replacement beside the legacy calendar behind a feature flag. Remove legacy only after Document 06 gates. |
| Branch | `feature/calendar-improvements` in worktree `D:/Dentrooper360-calendar` |

No implementation task is authorized by this document.

## Phase 0 — Approvals and characterization

### CAL-T-001 — Architecture finalization

- Objective: Record approved decisions and remaining Core blockers.
- Scope: `docs/calendar-rebuild/` only.
- Dependencies: None.
- Deliverables: Updated Documents 01–07 and README.
- Acceptance: Approved decisions are traceable; remaining blockers are explicit.
- Tests: None.
- Risks: Treating unverified Core fields as implemented contracts.
- Rollback: Revert documentation commit.
- Approval: This documentation task. Implementation remains unauthorized.
- Status: Complete as documentation. Remaining blockers stay open.

### CAL-T-002 — Characterization tests for current contracts

- Objective: Freeze current layout, pager-window, Sunday skip, 60-minute snap, overflow, and query behaviors before replacement.
- Scope: Mobile unit tests. Include omitted timed-layout tests in `test:hardening`.
- Dependencies: CAL-T-001.
- Affected modules: `mobile-app` tests, `scripts/run-hardening-tests.mts`.
- Deliverables: Characterization tests. Current defects asserted as current, not as target.
- Acceptance: Tests fail if current preserve-only contracts change accidentally.
- Tests: `npm run test:hardening`, `npm run check`.
- Risks: Encoding defects as desired target behavior.
- Rollback: Delete added tests.
- Approval: Maintainer authorization to add tests.
- Recommended first implementation task after approval.

### CAL-T-003 — Device reproduction of known navigation problems

- Objective: Confirm or refute blank pages, jumps, and chunky vertical scroll on physical devices.
- Dependencies: None beyond device access. May run in parallel with CAL-T-002.
- Deliverables: Trace notes for CAL-F-001–006, CAL-F-021, CAL-F-022.
- Acceptance: Each lead is runtime-confirmed or not reproduced.
- Approval: Device access.

## Phase 1 — Engine foundations

### CAL-T-004 — Horizontal virtualization prototype

- Objective: Prove a date-indexed snapping scroller on iOS and Android without blank pages.
- Scope: Isolated prototype. Viewport stub must accept date, provider, and location column identities.
- Dependencies: CAL-T-001, CAL-T-003.
- Acceptance: Rapid fling shows destination content; no remount; RTL direction recorded.
- Approval: Maintainer. No new dependency unless CAL-D-021.

### CAL-T-005 — Device-local temporal and coordinate engine

- Objective: DST-safe device-timezone bounds and time-to-Y conversion. Persisted instants unchanged.
- Scope: Compare `dayjs` timezone plugins and Luxon. Do not add a package until CAL-D-020.
- Dependencies: CAL-T-002.
- Deliverables: Temporal module, DST/leap/Sunday-inclusive tests, dependency recommendation.
- Acceptance: Window end equals next device-local midnight on DST days.
- Approval: CAL-D-020 before any new dependency.

### CAL-T-006 — Overlap appointment queries

- Objective: Load appointments that intersect a civil range, including overnight continuation.
- Dependencies: CAL-T-005.
- Acceptance: An appointment starting before the window and ending inside it is returned.
- Approval: Required because visible data can change.

### CAL-T-007 — Layout engine consolidation

- Objective: One layout path, including continuation segments, interactive overflow inputs, and out-of-hours distinction.
- Dependencies: CAL-T-005, CAL-T-006.
- Acceptance: Deterministic positions; out-of-hours events remain in the layout result.
- Approval: UX review of distinction styling.

### CAL-T-008 — Shared scheduling command skeleton

- Objective: Centralize create/update/delete/reschedule entry points without changing wire behavior yet.
- Dependencies: CAL-T-001.
- Acceptance: Form, quick-add, and add-patient call the same command API. Characterization of current validation differences is recorded.
- Approval: Implementation authorization.
- Note: Full rule parity lands in CAL-T-016.

### CAL-T-009 — Core contract confirmation pack

- Objective: Collect maintainer-verified Core status catalog, permission catalog, and `TB_Location` column list.
- Scope: Documentation and maintainer-supplied evidence. Agents do not query Core.
- Dependencies: CAL-T-001.
- Acceptance: CAL-Q-008, CAL-Q-009, CAL-Q-010, and location field verification are closed or remain explicitly blocked.
- Approval: Maintainer.

## Phase 2 — Replacement views behind a flag

### CAL-T-010 — Virtualized month/week/day viewport

- Objective: Production virtualizer with overscan, date keys, and Sunday-inclusive day view.
- Dependencies: CAL-T-004 go, CAL-T-005.
- Acceptance: Document 06 blank-page and jump scenarios pass; Sundays are reachable.
- Rollback: Flag off.

### CAL-T-011 — Month engine including week strip

- Dependencies: CAL-T-010.
- Acceptance: Month interactions preserved; continuation chips on multi-day appointments.

### CAL-T-012 — Shared timeline and UI-thread gestures

- Dependencies: CAL-T-010.
- Acceptance: Shared offset; one owner for diagonal pans; pinch-ready hour-height value.

### CAL-T-013 — Viewport preservation and view switching

- Dependencies: CAL-T-011, CAL-T-012, CAL-T-014.
- Acceptance: Selected day preserved; CAL-F-021 and CAL-F-022 cannot recur.

### CAL-T-014 — Bounded reactive data window

- Dependencies: CAL-T-006.
- Acceptance: Overlap queries, bounded observers, no drag-delay empty grids. Provider filters remain fail-closed until CAL-T-025.

### CAL-T-022 — Multi-provider columns

- Objective: Day/week resource-style provider columns using granted provider sets.
- Dependencies: CAL-T-010, CAL-T-014, CAL-T-009 for permission catalog if visibility is permission-based.
- Acceptance: Columns render granted providers only; queries stay bounded.
- Risks: Shipping multi-provider UI before permission enforcement.
- Rollback: Flag off.
- Blocked for permission-complete behavior until CAL-T-025.

### CAL-T-023 — Hierarchical location sync and resource columns

- Objective: Extend location contracts with verified Core hierarchy fields and render resource columns.
- Dependencies: CAL-T-009 location verification, CAL-T-010, CAL-T-014.
- Affected modules: Wizard SQL package, worker claim mapping, backend contracts/EF/Watermelon schema, mobile location tree, resource view.
- Acceptance: Parent/child locations sync in order; branch and treatment-room filters work; appointment `location_id` still maps to Core `OwnerKey`.
- Risks: REQ-039; unverified chair type.
- Rollback: Revert schema/sync commits; flag off.
- Approval: Mandatory. Agents do not execute Core SQL.
- Blocked until location fields are verified. Chair columns blocked on CAL-D-025.

## Phase 3 — Lifecycle, rules, permissions

### CAL-T-015 — Command-layer writes

- Dependencies: CAL-T-008.
- Acceptance: Create/edit/delete/location reassignment go through commands; own-only check lives in the command until permissions land.

### CAL-T-016 — Approved scheduling rules

- Objective: Identical validation on every path: invalid interval reject, provider overlap warning, optional patient, out-of-hours allowed with distinction, Sunday-inclusive scheduling.
- Dependencies: CAL-T-015.
- Acceptance: Form, quick-add, add-patient, and later drag/resize share one rule set.
- Approval: Already recorded in CAL-T-001; implementation still needs authorization.

### CAL-T-017 — Accessibility, overflow, RTL, availability

- Dependencies: CAL-T-010–013.
- Acceptance: Interactive +N, screen-reader period navigation, platform RTL, improved availability visualization.

### CAL-T-018 — Backend interval and description validation

- Objective: Reject invalid intervals on backend; align description length if approved with the same task.
- Dependencies: CAL-D-007.
- Acceptance: Contract tests; Core-authoritative policy unchanged.
- Approval: Mandatory.

### CAL-T-028 — Optional-patient Core apply

- Objective: Allow Core apply of appointments without a patient, without fake patients.
- Dependencies: CAL-D-006, maintainer Core SQL approval.
- Acceptance: Patient-less mobile appointment can apply; existing patient-linked appointments unchanged.
- Approval: Mandatory. Agents do not execute Core SQL.
- Blocker: REQ-039 / Core apply currently requires patient GUID.

### CAL-T-024 — Status workflow

- Dependencies: CAL-T-009 status catalog, CAL-T-015.
- Acceptance: Only verified Core statuses and transitions are offered.
- Blocked on CAL-Q-009.

### CAL-T-025 — Permission enforcement and disabled operators

- Dependencies: CAL-T-009 permission catalog.
- Acceptance: Other-provider access follows verified grants; deactivated operators cannot mutate; fail closed if grants are missing.
- Blocked on CAL-Q-010.

### CAL-T-019 — Pinch, drag-reschedule, resize, long-press create

- Dependencies: CAL-T-012, CAL-T-016, CAL-T-017. Resource-aware drag also depends on CAL-T-023 and CAL-D-024.
- Acceptance: Gestures call scheduling commands; snap uses configured interval; accessibility alternatives exist.
- Rollback: Feature flags.

### CAL-T-027 — Configurable snap and availability visualization completion

- Dependencies: CAL-T-005, CAL-T-012, CAL-Q-011.
- Acceptance: Snap interval is configurable; availability visualization matches CAL-D-014.

## Phase 4 — Verification and cutover

### CAL-T-020 — Performance and regression campaign

- Dependencies: CAL-T-010–017, CAL-T-019, CAL-T-022. CAL-T-023–025 if those features are in the release cut.
- Acceptance: Document 06 release criteria.

### CAL-T-021 — Legacy removal

- Dependencies: CAL-T-020.
- Approval: Explicit.

## Sequencing

```
CAL-T-001
  -> CAL-T-002, CAL-T-003, CAL-T-009
    -> CAL-T-004, CAL-T-005, CAL-T-008
      -> CAL-T-006, CAL-T-007
        -> CAL-T-010, CAL-T-014
          -> CAL-T-011, CAL-T-012
            -> CAL-T-013, CAL-T-015, CAL-T-017, CAL-T-027
              -> CAL-T-016, CAL-T-018, CAL-T-022
                -> CAL-T-023 (after location verification)
                  -> CAL-T-019
                    -> CAL-T-024, CAL-T-025, CAL-T-028 (as blockers close)
                      -> CAL-T-020
                        -> CAL-T-021
```

CAL-T-009 can start immediately and unblocks later Core-dependent tasks. Engine work must not wait for recurrence, tablets, or landscape.

## Rollback strategy

Until CAL-T-021, the production schedule route renders the legacy calendar when the flag is off. Location schema/sync changes, if authorized, need their own rollback because they alter contracts. Appointment writes otherwise remain on the existing appointment schema.
