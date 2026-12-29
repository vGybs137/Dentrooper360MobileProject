# Core business rules — implementation workspace

Phase 0 documentation for integrating approved Core business rules into the Dentrooper 360 mobile ecosystem.

This workspace is analysis and planning only. Functional implementation has not started. Existing project documentation under `docs/`, `backend-api/docs/`, `mobile-app/docs/` and `sync-service/docs/` was left unchanged.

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
| First implementation task | `P1-01` (awaiting maintainer approval) |

## How to use this workspace

1. Read [DECISIONS.md](DECISIONS.md) and [REQUIREMENTS.md](REQUIREMENTS.md) before any task.
2. Use [MASTER_PLAN.md](MASTER_PLAN.md) for sequence, dependencies and phase gates.
3. Use [TRACEABILITY_MATRIX.md](TRACEABILITY_MATRIX.md) for status of every original and supplementary ID.
4. Implement from the task specification under `phases/phase-NN/`.
5. Record progress in [PROGRESS.md](PROGRESS.md). Do not skip a task or start Phase 1 without approval.

## Contents

| Path | Purpose |
| --- | --- |
| [MASTER_PLAN.md](MASTER_PLAN.md) | Sequence, dependencies, cross-component integration, phase gates |
| [REQUIREMENTS.md](REQUIREMENTS.md) | Shared Core and approved requirements |
| [DECISIONS.md](DECISIONS.md) | Approved architectural decisions that supplement or supersede the source documents |
| [TRACEABILITY_MATRIX.md](TRACEABILITY_MATRIX.md) | All 47 tasks with status and mapping |
| [REPOSITORY_ASSESSMENT.md](REPOSITORY_ASSESSMENT.md) | Source-grounded current state |
| [PROGRESS.md](PROGRESS.md) | Phase 0 status and remaining work |
| [RISK_REGISTER.md](RISK_REGISTER.md) | Risks, blockers and missing evidence |
| [TEST_MATRIX.md](TEST_MATRIX.md) | Derived test matrix (not the unavailable original) |
| [reports/PHASE_00_RESULTS.md](reports/PHASE_00_RESULTS.md) | Phase 0 completion report and baseline verification |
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
- Implement and verify one task at a time. Do not start Phase 1 until the maintainer approves.
