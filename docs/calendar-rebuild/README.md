# Calendar, Scheduling, and Appointment Engine Rebuild

Status: investigation and architecture planning complete, including follow-up verification of worker findings. Implementation is not authorized.

| Field | Value |
| --- | --- |
| Baseline commit | `6df877c74003718097d11a46319521c45e18cf98` |
| Branch | `feature/calendar-improvements` (tracks `origin/main`) |
| Worktree | `D:/Dentrooper360-calendar` |
| Calendar Kit reference | `D:/reference/react-native-calendar-kit` @ `f1b97f9771daf23ecc93cef3de0faee09f3a2b21` (`v2.5.6`, MIT) |
| Date | 2026-12-30 |

This directory records the current-architecture assessment, Calendar Kit comparison, requirements, target design, implementation roadmap, verification plan, and decision register for a custom calendar engine. Calendar Kit is a technical reference. It is not a replacement component.

## Documents

1. [Current Architecture Assessment](01-current-architecture-assessment.md)
2. [Calendar Kit Comparative Analysis](02-calendar-kit-comparative-analysis.md)
3. [Requirements Specification](03-requirements-specification.md)
4. [Target Architecture Design](04-target-architecture-design.md)
5. [Implementation Roadmap](05-implementation-roadmap.md)
6. [Testing and Performance Validation](06-testing-and-performance-validation.md)
7. [Findings and Decision Register](07-findings-and-decision-register.md)

## Authority

- Implementation of the replacement calendar requires explicit maintainer approval.
- Backend schema, sync contracts, Core conflict policy, security, and tenant isolation remain unchanged unless a later task authorizes a specific change.
- Runtime performance claims require device profiling. Static source analysis is not sufficient.
- The suspended comprehensive audit (`AUD-DEC-011`) is not resumed by this work.
