# Mandatory mobile engineering rules

Scope: `mobile-app/` and all descendants. `MUST` = required; `MUST NOT` = prohibited; `SHOULD` = default unless an approved exception applies.

Read this file and the canonical policies before editing:

- [architecture.md](docs/architecture.md)
- [naming-conventions.md](docs/naming-conventions.md)
- [file-responsibilities.md](docs/file-responsibilities.md)
- [state-management.md](docs/state-management.md)
- [data-access.md](docs/data-access.md)
- [security-boundaries.md](docs/security-boundaries.md)
- [validation.md](docs/validation.md)
- [architecture-policy.json](architecture-policy.json)
- [src/core/security/MODULE.md](src/core/security/MODULE.md)

 Historical migration records (`docs/refactoring-plan.md`, `docs/phase-*-migration-results.md`) are archived references only and do not override active policies.

Consult exact Expo SDK 57 documentation (`https://docs.expo.dev/versions/v57.0.0/`) for Expo APIs and configuration; verify installed versions before implementation.

Permanent enforcement rules:

- Identify the owning module (`app`, `bootstrap`, `features/<name>`, `core/<name>`, `shared`, `design-system`, or `localization`), public contract, existing implementation, tests, and security impact before editing. Search before creating. Do not reintroduce legacy roots (`src/components`, `src/constants`, `src/helpers`, `src/hooks`, `src/stores`, `src/assets`), unapproved cross-module edges, or speculative abstractions. Ask for maintainer approval before changing `architecture-policy.json` or adding exceptions.
- Maintain one primary responsibility and one primary component, hook, operation, or class per implementation file (subject to the explicit store, context/provider, and `.constants.ts` rules in `docs/file-responsibilities.md`). Extract independently meaningful operations and reusable contracts into descriptive files; never create generic `utils.ts`, `helpers.ts`, `types.ts`, or `constants.ts` dumping grounds.
- Keep `src/app/` routes as thin Expo Router adapters only. No direct HTTP calls, database writes, token handling, or business orchestration in routes or presentation components. Cross-module imports MUST use public `index.ts` entry points (`@/` aliases across owners, relative imports within an owner); prohibit deep imports, `export *`, implementation in barrels, and circular dependencies (including `import type`).
- Preserve API wire contracts, route URLs, persisted SecureStore/Zustand keys, WatermelonDB schema and migrations, SQLCipher encryption, clinic isolation, monotonic `sessionEpoch` guards, cancellation, and sync ordering. Do not perform destructive migrations, dependency upgrades, or UI redesigns without explicit maintainer approval.
- Never bypass permanent gates with suppressions, unsafe casts, exclusions, active violation entries in `architecture-baseline.json`, metric ceiling increases, or unsuppressed entries in `eslint-baseline.json`. Modifying any file covered by a `contentSha256`-locked exception in `architecture-policy.json` requires maintainer reassessment.
- Before completion, run `npm run check` (or all applicable commands in `docs/validation.md`); report exact commands and outcomes, unrun checks and reasons, changed paths, approved exceptions, and remaining risks. Never claim an unexecuted check passed. Update affected documentation. Do not commit or push unless explicitly requested.
- Escalate material conflicts between instructions, docs, and implementation to the maintainer rather than silently choosing. Security invariants are non-negotiable.
