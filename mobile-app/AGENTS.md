# Mandatory mobile engineering rules

Scope: `mobile-app/` and all descendants. MUST = required; MUST NOT = prohibited; SHOULD = default unless approved exception.

Read this file and the canonical policies before editing:

- [architecture.md](docs/architecture.md)
- [naming-conventions.md](docs/naming-conventions.md)
- [file-responsibilities.md](docs/file-responsibilities.md)
- [state-management.md](docs/state-management.md)
- [data-access.md](docs/data-access.md)
- [security-boundaries.md](docs/security-boundaries.md)
- [validation.md](docs/validation.md)
- [refactoring-plan.md](docs/refactoring-plan.md)
- [architecture-policy.json](architecture-policy.json)
- [src/core/security/MODULE.md](src/core/security/MODULE.md)

Consult exact Expo SDK 57 documentation (https://docs.expo.dev/versions/v57.0.0/) for Expo changes; verify installed versions before implementation.

These rules remain in force after the feature-first migration is complete. Migration sequencing belongs only in `docs/refactoring-plan.md`.

- Identify owning module, public contract, existing implementation, tests and security impact before editing. Search before creating. Do not invent roots, patterns, terminology or dependencies. Ask for approval for exceptions or ambiguous ownership.
- One primary responsibility per file; one primary component, hook, operation or class per implementation file. Extract independently meaningful operations and reusable contracts. No catch-all modules, duplicate implementations, unrelated cleanup or speculative abstraction.
- Routes are routing adapters only. No direct HTTP, database writes, token handling or business orchestration in presentation. Respect public module boundaries and prohibit cycles, including type-only cycles between modules.
- Preserve API contracts, route URLs, persisted keys, database schema and encryption, clinic isolation, session epochs, cancellation and sync ordering. No destructive migration, dependency upgrade or UI redesign without explicit approval.
- During migration follow the approved phase and inventory; legacy violations are not precedent. Do not add new legacy dependencies. Never bypass checks with suppressions, casts, exclusions or baseline expansion in `architecture-baseline.json` or `eslint-baseline.json`.
- Before completion run applicable checks in `docs/validation.md`; report exact commands/results, skipped checks, changed paths, exceptions and remaining risks. Never claim unrun tests passed. Update affected documentation. Do not commit/push unless requested.
- Conflicts: stop and ask the maintainer; do not silently choose. Security invariants are non-negotiable. Only maintainer-approved recorded exceptions may relax other rules.
