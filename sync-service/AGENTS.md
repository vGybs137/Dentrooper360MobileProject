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
- Preserve tenant isolation, existing AsyncLocal runtime and DI lifetimes. Preserve the Cloud credential fallback and background photo execution unless a separate task authorizes a change. Never expose secrets or patient data.
- Preserve SQL packages, permissions, service identity, install/upgrade behavior, ProgramData paths, IPC names, serialized fields, logging contracts and all sync semantics.
- Never execute the Wizard SQL package, its stored procedures, or any other SQL against a Core database, including a demonstration database and a read-only query. Reading those script files in the repository is allowed. Preparing a script for the maintainer is allowed. Executing it is not. This restriction is permanent and is not lifted by cleanup tasks or by earlier maintainer approval of a script.
- Treat SID calculation and ACL policy as distinct responsibilities. Do not consolidate those helpers unless a separate task authorizes it.

## Verification and reporting

Use existing CI commands where safe and compare against an equivalent baseline. Exclude destructive SQL and lifecycle tests unless isolated resources and explicit authorization are established. Compile MSI and Bundle without installing when tooling and safe packaging inputs are available; report unverified checks. Do not run installers, provisioning, service registration or modify machine configuration without separate authorization. Report diffs, commands/results, compatibility checks, blockers and deferred items. No commit, push, merge or deployment without authorization.
