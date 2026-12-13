# Mobile Application Agent Instructions

Applies to `mobile-app/`. Read [root AGENTS.md](../AGENTS.md) and [engineering principles](../docs/engineering/principles.md). Project instructions refine, not weaken, root rules.

## Required reading

Before writing any code, read the exact Expo SDK versioned documentation at https://docs.expo.dev/versions/v57.0.0/ (Expo has changed). Verify the installed versions against the manifest and lockfile. Do not assume guidance for another SDK applies.

Read [architecture](docs/engineering/architecture.md), [coding standards](docs/engineering/coding-standards.md), [project structure](docs/engineering/project-structure.md), and applicable nested/module instructions.

## Engineering rules

- Retain the technical-layer architecture with domain folders. Keep routes thin, use existing UI primitives and NativeWind/tokens, and respect state ownership. No speculative abstractions or new libraries.
- Protect Android/iOS runtime behavior, route paths and parameters, platform resolution, React hook order, component identity, lifecycle, layout, accessibility and translations. Web is not a production target; retain its existing code/configuration.
- Preserve API and WatermelonDB wire contracts, database schema/migrations, clinic file identities, SQLCipher keys, storage keys, tenant binding, auth/session behavior, retry and sync semantics. Never expose secrets or clinical data.
- Preserve Expo/React Native/TypeScript versions, dependencies, native configuration, React Compiler and decorator settings unless separately authorized.
- Follow approved import, type and naming conventions. Avoid self-barrel imports and new runtime cycles. Do not assume removing a cycle preserves initialization behavior.

## Active cleanup

While the [root cleanup protocol](../docs/maintenance/cleanup-plan.md) is Active, follow the [mobile cleanup plan](docs/maintenance/cleanup-plan.md). Separate approved CI tooling remediation from structural changes. Record pre-existing issues, not fixes, in the root known-issues register. Only mechanically adjust lint baseline identities with reviewed diagnostic correspondence; do not conceal violations. Defer changes when behavioral or visual equivalence cannot be demonstrated.

## Verification and reporting

Establish a current baseline and compare TypeScript, hardening and relevant tests, localization, lint diagnostics, Android export, and available iOS/native/runtime checks. Use synthetic data and isolated resources. High-risk UI/lifecycle changes require appropriate device/emulator and visual evidence or deferral. Do not publish, deploy, trigger remote EAS jobs, commit or push without explicit authorization. Report actual commands/outcomes, exclusions, affected paths, deferred findings and remaining risks; never claim unexecuted checks passed.
