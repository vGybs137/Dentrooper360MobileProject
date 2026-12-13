# Backend Agent Instructions

Applies to `backend-api/`. Read the [root instructions](../AGENTS.md) and [engineering principles](../docs/engineering/principles.md) first. These instructions refine, not weaken, repository-wide rules.

## Required reading

- [Architecture](docs/engineering/architecture.md)
- [Coding standards](docs/engineering/coding-standards.md)
- [Project structure](docs/engineering/project-structure.md)
- Applicable nested instructions and module documentation.

## Engineering rules

- Retain net9.0, SDK pin, server hosting and existing dependencies unless a separate task explicitly authorizes a change.
- Respect project ownership and dependency directions. Public wire contracts belong in Clinic.Contracts; internal sync processing belongs in Clinic.Sync. Do not introduce reverse dependencies from Contracts to implementation projects.
- Retain lightweight Domain and Infrastructure-owned EF entities. Keep API controllers focused on transport and composition. Existing photo repository and audit wiring exceptions are not authorization for new violations.
- Organize Application security responsibilities under Security. Preserve existing registration, configuration and runtime semantics.
- Use explicit DI by default; preserve existing Core push registry-driven scanning. Follow C# naming, file organization and sealing rules. Preserve existing public contract extensibility.
- Preserve tenant isolation, authorization, sync processing order, transactions, cancellation, serialized names, error codes, persisted enum values and database schema. Never expose secrets or patient data.

## Active cleanup

While the root [cleanup protocol](../docs/maintenance/cleanup-plan.md) is Active, follow the [backend cleanup plan](docs/maintenance/cleanup-plan.md). Perform only the authorized batch. Do not fix existing defects, change dependencies or redesign workflows. Record deferred findings in the root known-issues register. Stop an affected change when compatibility or behavioral equivalence cannot be demonstrated.

## Verification and reporting

Inspect the current diff and baseline; use the existing CI commands where safe. Verify isolated SQL resources before running database-destructive tests; otherwise exclude and disclose the affected tests. Compare exact test outcomes, warnings and audit findings. Report affected paths, commands/results, contract checks, deferred items and blockers. Do not claim successful checks that were not executed. No commits, pushes, deployment or destructive operations without explicit authorization.
