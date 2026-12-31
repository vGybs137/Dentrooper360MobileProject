# Document 05 — Implementation Roadmap

| Field | Value |
| --- | --- |
| Status | CAL-T-001 and CAL-T-002 complete. CAL-T-003 procedure prepared; physical-device results pending. Later tasks are not authorized. |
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
- Status: Complete as tests and documentation. Implementation remains unauthorized.
- Recommended first later task after approval: CAL-T-003 device reproduction, in parallel with remaining Phase 1 engine work.

### CAL-T-003 — Device reproduction of known navigation problems

- Objective: Confirm or refute blank pages, jumps, and chunky vertical scroll on physical devices.
- Dependencies: None beyond device access. May run in parallel with CAL-T-002.
- Deliverables: Trace notes for CAL-F-001–006, CAL-F-021, CAL-F-022. Procedure, fixtures, checklist, and results template are in Document 06 section 12.
- Acceptance: Each lead is runtime-confirmed or not reproduced. Physical-device evidence is still required.
- Approval: Device access.
- Status: Procedure prepared. Device campaign not run. CAL-T-004 remains unauthorized.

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
- Dependencies: CAL-T-001, CAL-T-002.
- Acceptance: Form, quick-add, and add-patient call the same command API. Characterization of current validation differences is recorded.
- Approval: Implementation authorization.
- Note: Full rule parity lands in CAL-T-016. Patient-less create is not released here.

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

### CAL-T-025 — Permission enforcement and disabled operators

- Objective: Enforce verified Core grants and block deactivated operators before any other-provider calendar surface ships.
- Dependencies: CAL-T-009 permission catalog.
- Acceptance: Other-provider access follows verified grants; deactivated operators cannot mutate; fail closed if grants are missing.
- Blocked on CAL-Q-010.
- Sequencing: Completes before CAL-T-022.

### CAL-T-022 — Multi-provider columns

- Objective: Day/week resource-style provider columns using granted provider sets.
- Dependencies: CAL-T-010, CAL-T-014, CAL-T-025.
- Acceptance: Columns render granted providers only; queries stay bounded.
- Risks: Shipping multi-provider UI before permission enforcement.
- Rollback: Flag off.

### CAL-T-023 — Location schema extension

- Objective: Add verified Core hierarchy fields to Watermelon and backend location contracts.
- Dependencies: CAL-T-009 location verification.
- Affected modules: Backend contracts/EF, Watermelon schema and migrations, mobile location model.
- Acceptance: Schema stores verified parent, type, and status fields. Appointment `location_id` still maps to Core `OwnerKey`. Unverified columns are not invented.
- Risks: REQ-039; unverified chair type.
- Rollback: Revert schema commits.
- Approval: Mandatory. Agents do not execute Core SQL.
- Blocked until location fields are verified. Chair columns blocked on CAL-D-025.
- Note: Synchronization is CAL-T-029. Resource UI is CAL-T-030.

### CAL-T-029 — Location synchronization

- Objective: Sync hierarchical locations parent-before-child through the existing wizard, worker, and mobile pull/push path.
- Dependencies: CAL-T-023.
- Affected modules: Wizard SQL package, worker claim mapping, backend and mobile sync payloads.
- Acceptance: Parent rows apply before children; current appointment `location_id` mapping is preserved.
- Risks: REQ-039; unverified `Active` / `Visible` / `RecordStatus` semantics (CAL-Q-012).
- Rollback: Revert sync commits.
- Approval: Mandatory. Agents do not execute Core SQL.

### CAL-T-030 — Resource location UI

- Objective: Render hierarchical location resource columns and filters after schema and sync exist.
- Dependencies: CAL-T-010, CAL-T-014, CAL-T-029.
- Acceptance: Branch and treatment-room filters work; resource columns use synced location identities.
- Risks: CAL-D-024 resource overlap remains open; CAL-D-025 chair representation remains open.
- Rollback: Flag off.

## Phase 3 — Lifecycle, rules, permissions

### CAL-T-015 — Command-layer writes

- Dependencies: CAL-T-008.
- Acceptance: Create/edit/delete/location reassignment go through commands; own-only check lives in the command until CAL-T-025.

### CAL-T-028 — Optional-patient Core apply

- Objective: Allow Core apply of appointments without a patient, without fake patients.
- Dependencies: CAL-D-006, maintainer Core SQL approval.
- Acceptance: Patient-less mobile appointment can apply; existing patient-linked appointments unchanged.
- Approval: Mandatory. Agents do not execute Core SQL.
- Blocker: REQ-039 / Core apply currently requires patient GUID.
- Sequencing: Completes before CAL-T-016 releases patient-less appointment creation.

### CAL-T-016 — Approved scheduling rules

- Objective: Identical validation on every path: invalid interval reject, provider overlap warning, optional patient, out-of-hours allowed with distinction, Sunday-inclusive scheduling.
- Dependencies: CAL-T-015, CAL-T-028.
- Acceptance: Form, quick-add, add-patient, and later drag/resize share one rule set. Patient-less create is released only after CAL-T-028.
- Approval: Already recorded in CAL-T-001; implementation still needs authorization.

### CAL-T-017 — Accessibility, overflow, RTL, availability

- Dependencies: CAL-T-010–013.
- Acceptance: Interactive +N, screen-reader period navigation, platform RTL, improved availability visualization.

### CAL-T-018 — Backend interval and description validation

- Objective: Reject invalid intervals on backend; align description length if approved with the same task.
- Dependencies: CAL-D-007.
- Acceptance: Contract tests; Core-authoritative policy unchanged.
- Approval: Mandatory.

### CAL-T-024 — Status workflow

- Dependencies: CAL-T-009 status catalog, CAL-T-015.
- Acceptance: Only verified Core statuses and transitions are offered.
- Blocked on CAL-Q-009.

### CAL-T-027 — Configurable snap and availability visualization completion

- Dependencies: CAL-T-005, CAL-T-012, CAL-Q-011.
- Acceptance: Snap interval is configurable; availability visualization matches CAL-D-014.
- Sequencing: Completes before CAL-T-019 drag and resize.

### CAL-T-019 — Pinch, drag-reschedule, resize, long-press create

- Dependencies: CAL-T-012, CAL-T-016, CAL-T-017, CAL-T-027. Resource-aware drag also depends on CAL-T-030 and CAL-D-024.
- Acceptance: Gestures call scheduling commands; snap uses the configured interval from CAL-T-027; accessibility alternatives exist.
- Rollback: Feature flags.

## Phase 4 — Verification and cutover

### CAL-T-020 — Performance and regression campaign

- Dependencies: CAL-T-008, CAL-T-010–019, CAL-T-022–025, CAL-T-027–030. CAL-T-009 catalogs must be closed or the corresponding feature explicitly excluded from the cut.
- Acceptance: Document 06 release criteria for every approved release feature. Recurrence, tablets, and landscape stay deferred.
- Note: Final verification includes multi-provider, hierarchical resources, permission enforcement, status workflow, optional-patient Core apply, configurable snap, pinch/drag/resize, overnight/DST/Sunday/out-of-hours, and interactive overflow.

### CAL-T-021 — Legacy removal

- Dependencies: CAL-T-020.
- Approval: Explicit.

## Sequencing

```
CAL-T-001
  -> CAL-T-002, CAL-T-003, CAL-T-009
    -> CAL-T-004, CAL-T-005, CAL-T-008, CAL-T-018, CAL-T-023 (after location verification), CAL-T-025 (after permission catalog), CAL-T-028 (after Core SQL approval)
      -> CAL-T-006, CAL-T-015, CAL-T-029
        -> CAL-T-007, CAL-T-010, CAL-T-014
          -> CAL-T-011, CAL-T-012, CAL-T-022, CAL-T-024, CAL-T-030
            -> CAL-T-013, CAL-T-016, CAL-T-027
              -> CAL-T-017
                -> CAL-T-019
                  -> CAL-T-020
                    -> CAL-T-021
```

CAL-T-009 can start immediately and unblocks later Core-dependent tasks. Permission enforcement (CAL-T-025) precedes multi-provider columns (CAL-T-022). Configurable snap (CAL-T-027) precedes drag and resize (CAL-T-019). Optional-patient Core apply (CAL-T-028) precedes releasing patient-less creation (CAL-T-016). Location schema (CAL-T-023), synchronization (CAL-T-029), and resource UI (CAL-T-030) stay separate. Engine work must not wait for recurrence, tablets, or landscape.

## Rollback strategy

Until CAL-T-021, the production schedule route renders the legacy calendar when the flag is off. Location schema and sync changes, if authorized, need their own rollback because they alter contracts. Appointment writes otherwise remain on the existing appointment schema.
