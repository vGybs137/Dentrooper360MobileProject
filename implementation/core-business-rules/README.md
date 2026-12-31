# Core business rules — implementation workspace

Phase 0 documentation for integrating approved Core business rules into the Dentrooper 360 mobile ecosystem.

Phase 0 documentation is complete. P1-01 schema work, P1-02 operator authentication, P1-03 operator sessions, P1-04 outbox attribution, P1-05 operator-scoped local stores and P1-06 operator-scoped encryption keys are implemented. The Phase 1 completion audit is recorded in [reports/PHASE_01_COMPLETION_AUDIT.md](reports/PHASE_01_COMPLETION_AUDIT.md). Phase 1 is not verified. Phase 2 is not started. P1-06 results remain in [reports/P1-06_RESULTS.md](reports/P1-06_RESULTS.md) and [reports/P1-06_REMEDIATION.md](reports/P1-06_REMEDIATION.md).

## Baseline

| Field | Value |
| --- | --- |
| Branch | `main` |
| Commit | `6df877c74003718097d11a46319521c45e18cf98` |
| Commit subject | Merge branch `refactor/authentication-security-architecture` |
| Assessment date | 2026-12-29 |
| Original tasks | 39 (`P1-01` … `P8-03`) |
| Supplementary tasks | 8 (`P1-06`, `P2-07`, `P3-06`, `P3-07`, `P5-06`, `P7-06`, `P7-08`, `P8-04`) |
| Finalized task count | 47 |
| First implementation task | `P1-01` (Implemented — Unverified; awaiting review) |
| Current implementation task | Phase 1 completion audit recorded. Phase 1 remains Implemented — Unverified. Do not start Phase 2. |

## How to use this workspace

1. Read [DECISIONS.md](DECISIONS.md) and [REQUIREMENTS.md](REQUIREMENTS.md) before any task.
2. Use [MASTER_PLAN.md](MASTER_PLAN.md) for sequence, dependencies and phase gates.
3. Use [TRACEABILITY_MATRIX.md](TRACEABILITY_MATRIX.md) for status of every original and supplementary ID.
4. Implement from the task specification under `phases/phase-NN/`.
5. Record progress in [PROGRESS.md](PROGRESS.md). Do not skip a task. Do not start Phase 2 until the Phase 1 completion review is accepted.

## Contents

| Path | Purpose |
| --- | --- |
| [MASTER_PLAN.md](MASTER_PLAN.md) | Sequence, dependencies, cross-component integration, phase gates |
| [REQUIREMENTS.md](REQUIREMENTS.md) | Shared Core and approved requirements |
| [DECISIONS.md](DECISIONS.md) | Approved architectural decisions that supplement or supersede the source documents |
| [TRACEABILITY_MATRIX.md](TRACEABILITY_MATRIX.md) | All 47 tasks with status and mapping |
| [REPOSITORY_ASSESSMENT.md](REPOSITORY_ASSESSMENT.md) | Source-grounded current state |
| [PROGRESS.md](PROGRESS.md) | Implementation status and remaining work |
| [RISK_REGISTER.md](RISK_REGISTER.md) | Risks, blockers and missing evidence |
| [TEST_MATRIX.md](TEST_MATRIX.md) | Derived test matrix (not the unavailable original) |
| [reports/PHASE_00_RESULTS.md](reports/PHASE_00_RESULTS.md) | Phase 0 completion report and baseline verification |
| [reports/P1-01_RESULTS.md](reports/P1-01_RESULTS.md) | P1-01 implementation results |
| [reports/P1-01_REMEDIATION.md](reports/P1-01_REMEDIATION.md) | P1-01 post-implementation remediation |
| [reports/P1-02_RESULTS.md](reports/P1-02_RESULTS.md) | P1-02 implementation results |
| [reports/P1-02_REMEDIATION.md](reports/P1-02_REMEDIATION.md) | P1-02 authentication security remediation |
| [reports/P1-03_RESULTS.md](reports/P1-03_RESULTS.md) | P1-03 implementation results |
| [reports/P1-03_REMEDIATION.md](reports/P1-03_REMEDIATION.md) | P1-03 operator session security and performance remediation |
| [reports/P1-04_RESULTS.md](reports/P1-04_RESULTS.md) | P1-04 trusted clinical operation attribution results |
| [reports/P1-04_REMEDIATION.md](reports/P1-04_REMEDIATION.md) | P1-04 outbox integrity and attribution remediation |
| [reports/P1-05_RESULTS.md](reports/P1-05_RESULTS.md) | P1-05 operator-scoped local database and session isolation results |
| [reports/P1-05_REMEDIATION.md](reports/P1-05_REMEDIATION.md) | P1-05 operator database lifecycle and isolation remediation |
| [reports/PHASE_01_COMPLETION_AUDIT.md](reports/PHASE_01_COMPLETION_AUDIT.md) | Phase 1 consolidated completion and security audit |
| [CORE_TO_MOBILE_MAPPING.md](CORE_TO_MOBILE_MAPPING.md) | Core-to-mobile persistence mapping specification |
| `references/` | Copied source documents and extracted text |
| `phases/` | Phase gates and per-task specifications |

## Evidence labels

Every specification distinguishes:

- **Verified repository behavior** — current `main` source, scripts or tests.
- **Documented Core requirements** — supplied Word/Excel documents. Some rows are outdated relative to current source.
- **Proposed implementation decisions** — approved decisions in the Phase 0 request, recorded in `DECISIONS.md`.
- **Awaiting external verification** — Core desktop source, Core SQL reference and original test matrix are unavailable. Procedure bodies, schemas and permission semantics must not be invented.

## Constraints that remain in force

- Agents must never execute SQL against any Core database.
- Destructive development resets require explicit authorization.
- Core desktop compatibility must be preserved.
- Existing dual-session authentication, SQLCipher, pending-logout, tenant isolation and sync safeguards must be preserved unless a task explicitly replaces them.
- Implement and verify one task at a time. Do not start Phase 2 until the Phase 1 completion review is accepted.
