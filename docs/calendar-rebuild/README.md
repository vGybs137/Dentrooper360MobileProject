# Calendar, Scheduling, and Appointment Engine Rebuild

Status: CAL-T-001 architecture finalization and CAL-T-002 characterization tests complete. CAL-T-003 measurement procedure prepared; physical-device results pending. Implementation is not authorized.

| Field | Value |
| --- | --- |
| Source assessment commit | `6df877c74003718097d11a46319521c45e18cf98` |
| Documentation commit before CAL-T-001 | `bee8d1e02c306d997c36e68f1a753ace129b1ee6` |
| Branch | `feature/calendar-improvements` |
| Worktree | `D:/Dentrooper360-calendar` |
| Calendar Kit reference | `D:/reference/react-native-calendar-kit` @ `f1b97f9771daf23ecc93cef3de0faee09f3a2b21` (`v2.5.6`, MIT) |
| Date | 2026-12-31 |

This directory records the current-architecture assessment, Calendar Kit comparison, approved requirements, target design, implementation roadmap, verification plan, and decision register for a custom calendar engine. Calendar Kit is a technical reference. It is not a replacement component.

## Documents

1. [Current Architecture Assessment](01-current-architecture-assessment.md)
2. [Calendar Kit Comparative Analysis](02-calendar-kit-comparative-analysis.md)
3. [Requirements Specification](03-requirements-specification.md)
4. [Target Architecture Design](04-target-architecture-design.md)
5. [Implementation Roadmap](05-implementation-roadmap.md)
6. [Testing and Performance Validation](06-testing-and-performance-validation.md)
7. [Findings and Decision Register](07-findings-and-decision-register.md)

## Approved direction

- Custom date-indexed virtualized scroller, subject to prototype validation.
- Shared vertical timeline, UI-thread gestures, interval-overlap queries, and centralized mutation commands.
- Overlap allowed with warning. Invalid intervals rejected on frontend and backend.
- Optional patients, overnight/multi-day appointments, out-of-hours display, Sunday inclusion, and identical validation on every create path.
- Device-timezone display without rewriting persisted instants.
- Pinch, configurable snap, availability visualization, multi-provider and hierarchical-location resource views, interactive overflow, permission-based access, and Core status workflows.
- Recurrence, tablet layouts, and landscape support are deferred.

## Authority

- Implementation of the replacement calendar requires explicit maintainer approval.
- Backend schema, sync contracts, Core conflict policy, security, and tenant isolation change only in authorized tasks identified by this plan.
- Runtime performance claims require device profiling.
- Core status catalogs, permission catalogs, and unverified `TB_Location` columns must not be invented.
- The suspended comprehensive audit (`AUD-DEC-011`) is not resumed by this work.
