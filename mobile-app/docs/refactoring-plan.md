# Incremental migration (Historical Archive — Completed)

> **Status: Structurally completed in Phase 8.** All 9 migration phases (Phases 0–8) are complete, legacy `src/` roots and temporary bridges have been removed, active violation and lint baselines have been retired, and permanent automated enforcement is active. For current authoritative rules and workflows, consult [architecture.md](architecture.md), [naming-conventions.md](naming-conventions.md), [file-responsibilities.md](file-responsibilities.md), [state-management.md](state-management.md), [data-access.md](data-access.md), [security-boundaries.md](security-boundaries.md), [validation.md](validation.md), and `architecture-policy.json`. Phase-by-phase historical records remain in `phase-2-migration-results.md` through `phase-7-migration-results.md`.

Target combined repository `mobile-app` only. Separate reviewable phases kept move-only changes distinct from responsibility extraction and preserved rollback safety throughout the migration.

| Phase | Scope | Outcome |
|---|---|---|
| 0 | Inventory full tree, import graph, routes, tests, persisted keys, native config; confirm core edges | Completed — baseline recorded from `239e4bac79959ff7fdc9e994d94e4faabe65211f` |
| 1 | Install agent rules and validation tooling | Completed — AST/graph validators and CI workflow installed |
| 2 | Move tokens/theme, UI primitives, localization, and domain-neutral utilities | Completed — see [phase-2-migration-results.md](phase-2-migration-results.md) |
| 3 | Move API, database, security, session, sync; preserve adapters and injection boundaries | Completed — see [phase-3-migration-results.md](phase-3-migration-results.md) |
| 4 | Move auth/onboarding/clinics and bootstrap; thin startup route | Completed — see [phase-4-migration-results.md](phase-4-migration-results.md) |
| 5 | Move patients and appointments as coordinated subphases; resolve reverse dependency via bootstrap binding | Completed — see [phase-5-migration-results.md](phase-5-migration-results.md) |
| 6 | Move payments, recalls, and settings | Completed — see [phase-6-migration-results.md](phase-6-migration-results.md) |
| 7 | Extract oversized files by responsibility and align naming | Completed — see [phase-7-migration-results.md](phase-7-migration-results.md) |
| 8 | Remove legacy roots and temporary bridges, decompose remaining multi-export files, retire active baselines, and enable permanent enforcement | Completed — `0` legacy roots, `0` active baseline violations, `0` ESLint errors/warnings, permanent `contentSha256`-locked policy active |

Historical mapping summary: `components/ui` -> `design-system/components`; `components/search` -> `design-system/components`; `components/schedule` and `hooks/helpers/schedule` -> `features/appointments`; `components/patients` and matching hooks/helpers/stores -> `features/patients`; payment/recall/settings equivalents -> matching features; `components/app` -> `bootstrap` or owning feature; `api` -> `core/api` transport plus endpoint owners; `database` -> `core/database`; `security` -> `core/security`; `session` -> `core/session`; sync modules -> `core/sync`; `providers` -> `bootstrap`; `types`/`constants` -> owning module; `i18n` -> `localization`; `theme`/`tokens` -> `design-system`; brand SVGs -> `assets/brand/`. All `src/app` route URLs, WatermelonDB schema v7 and migrations v2–v7, SQLCipher encryption, SecureStore keys, query keys, and translation keys were preserved unchanged.
