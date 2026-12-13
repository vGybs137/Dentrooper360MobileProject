# Synchronization Service Agent Instructions

Applies to `sync-service/`. Read the [root instructions](../AGENTS.md) and [engineering principles](../docs/engineering/principles.md) first. These instructions refine, not weaken, repository-wide requirements.

## Required reading

- [Architecture](docs/engineering/architecture.md)
- [Coding standards](docs/engineering/coding-standards.md)
- [Project structure](docs/engineering/project-structure.md)
- Applicable nested instructions, operational documentation, project configuration and CI workflows.

## Engineering rules

- Preserve .NET 10, existing target framework variants, SDK pin, dependencies, WiX versions and deployment identity unless a separate task authorizes a change.
- Keep scheduling, coordination and engine abstractions in Sync; concrete SQL/HTTP sync execution and hosting in Worker; administrative operations in Management; UI in Manager; setup in Wizard; packaging in Installer and Bundle.
- Keep HTTP transport contracts in Worker `Clinic/Contracts`; do not reference backend projects or introduce a new contracts assembly. Keep IPC and installed configuration contracts with their existing owners.
- Follow approved C# conventions and namespace ownership rules. Preserve intentional constructor, test, platform and resource exceptions.
- Preserve tenant isolation, existing AsyncLocal runtime and DI lifetimes. Do not change Cloud credential fallback or background photo execution during cleanup. Never expose secrets or patient data.
- Preserve SQL packages, permissions, service identity, install/upgrade behavior, ProgramData paths, IPC names, serialized fields, logging contracts and all sync semantics.
- Treat SID calculation and ACL policy as distinct responsibilities; do not consolidate cross-project security helpers during cleanup.

## Active cleanup

While the root [cleanup protocol](../docs/maintenance/cleanup-plan.md) is Active, follow the [sync-service cleanup plan](docs/maintenance/cleanup-plan.md). Preserve observable behavior; record pre-existing defects in the root known-issues register, without fixing them. Stop an affected task if compatibility cannot be established; continue independent authorized tasks. Do not retire cleanup references until ecosystem-wide completion is approved.

## Verification and reporting

Use existing CI commands where safe and compare against an equivalent baseline. Exclude destructive SQL and lifecycle tests unless isolated resources and explicit authorization are established. Compile MSI and Bundle without installing when tooling and safe packaging inputs are available; report unverified checks. Do not run installers, provisioning, service registration or modify machine configuration without separate authorization. Report diffs, commands/results, compatibility checks, blockers and deferred items. No commit, push, merge or deployment without authorization.
