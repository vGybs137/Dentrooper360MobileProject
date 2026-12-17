# Structural Cleanup Protocol

**Status:** Retired (2026-12-17). The maintainer accepted [final closure](final-closure-report.md) and the standardized, simplified codebase for `backend-api`, `sync-service`, and `mobile-app`, including the documented verification limitations and deferred issues. This file is a historical record. Do not open a new cleanup batch from it.  
**Scope:** Entire Dentrooper 360 monorepository, one project at a time  
**Owner:** Repository maintainers

## Objective

Reorganize and standardize the existing codebase quickly, with focused, behavior-preserving changes. Do not use this phase to remediate existing defects or redesign the application.

## Restrictions

| ID | Requirement |
| --- | --- |
| CL-001 | Preserve existing observable behavior, including edge cases and failure behavior. |
| CL-002 | Do not fix existing bugs or security defects; report urgent findings immediately and defer remediation. |
| CL-003 | Do not implement new features. |
| CL-004 | Do not modify business rules, algorithms or operational semantics. |
| CL-005 | Do not modify public contracts, including serialization, routes, sync payloads and installer interfaces. |
| CL-006 | Do not modify database schemas or migrations. Preserve stored procedure behavior and deployment ordering. |
| CL-007 | Do not upgrade or introduce dependencies. |
| CL-008 | Do not introduce new architectural patterns without explicit approval. |
| CL-009 | Record discovered issues in the known-issues register; distinguish suspected from confirmed findings. |
| CL-010 | Work on one top-level project at a time, except explicitly authorized repository governance changes. |
| CL-011 | Verify changes against the existing build and test baseline. Report unavailable checks. |
| CL-012 | Stop the affected change and escalate when behavioral equivalence cannot reasonably be established. |

## Permitted work

Read-only assessment; approved file and folder moves; internal naming and namespace alignment; import adjustments; formatting; member organization; documentation; mechanical extraction or consolidation only when behavior equivalence can be established. Remove code only when its lack of use is established, including reflection, DI, serialization, tooling and external consumers where relevant. Do not assume a successful compile establishes equivalence.

## Execution

1. Establish the current baseline and inventory for the selected project.
2. Propose its target structure and conventions based on actual implementation and approved principles.
3. Apply approved structural changes in small, reviewable batches.
4. Check references, runtime discovery, configuration, contracts, builds and relevant tests after each batch.
5. Record deferred issues and verification limitations; review changes before proceeding to the next project.

Proposed sequence: repository governance, `backend-api`, `sync-service`, `mobile-app`, cross-project verification. Maintain existing CI and deployment behavior; any enforcement changes that alter build acceptance require separate approval.

## Exit criteria

No intentional behavioral, contract, schema or dependency changes; no new known verification failures; approved organization and standards applied; deferred findings documented; remaining verification gaps disclosed. Maintainers must approve completion and change this protocol's status to Retired. Permanent engineering principles and agent instructions remain applicable.

The maintainer accepted the [final closure report](final-closure-report.md) on 2026-12-17 and set this status to Retired. The verification limitations and deferred issues in that report remain. This retirement does not authorize defect remediation and does not resume audit phases A03–A13.
