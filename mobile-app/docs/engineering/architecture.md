# Mobile Application Architecture

Status: Approved direction — 2026-12-13. Data-layer ownership addendum — 2026-12-19. Scope: mobile-app. Read [repository principles](../../../docs/engineering/principles.md) and [root AGENTS.md](../../../AGENTS.md). This is the approved target; existing deviations are not permission to redesign runtime behavior.

## 1. Architectural approach (FE-DEC-001)

Retain the technical-layer layout with domain subfolders. No new features/, domain/, repositories/ or utils/ hierarchy solely for conformity. Use focused modules, composition and existing patterns. Avoid generic helpers with unclear ownership and new circular runtime dependencies.

| Owner | Responsibility |
|---|---|
| app | Expo Router entry points, layouts, navigation composition |
| components | Screen composition, domain UI, shared primitives |
| hooks | React-specific interaction, observation and lifecycle |
| helpers | Non-React calculations, transformations, focused domain operations |
| stores | Shared session, preferences, UI state and justified derived caches |
| api | HTTP transport, endpoint functions and transport integration |
| database | WatermelonDB persistence, queries, models, sync integration |
| security | Credential protection, device identity, pairing, biometrics, gates |
| session | Login/logout, restoration/refresh, clinic switch/removal orchestration |
| services | Background operations and execution triggers |
| providers / contexts | Scoped dependencies and local coordination |
| types / constants | Shared type definitions and stable constants |
| theme / tokens / i18n | Design system and localization |

## 2. Dependency rules

Routes compose screens and layouts; components may use hooks, state and established helpers. Hooks coordinate React lifecycle and use data/services as appropriate. Non-React helpers must not depend on React hooks for type ownership. API owns transport; persistence owns database details. Prefer importing from the actual owner. Existing session/API/database cycles support current runtime and are not authorization to add new cycles. Remove only proven-safe structural cycles; defer redesign of token refresh and initialization dependencies. No direct project dependency on backend or sync-service source.

## 3. State ownership (FE-DEC-016)

| Mechanism | Authoritative responsibility |
|---|---|
| WatermelonDB | Persistent clinic clinical data |
| TanStack Query | Remote query/mutation lifecycle |
| Zustand | Shared session, preference and presentation state |
| React Context | Scoped dependency access and local coordination |
| Local React state | Ephemeral UI |
| Reanimated shared values | Animation and gesture state |

Keep existing libraries, subscriptions, query keys, cache semantics, hydration and lifecycle. Do not duplicate authoritative clinical data in Zustand; justified derived caches must identify their source and lifetime. No new state library.

## 4. Security and session ownership (FE-DEC-015)

Auth HTTP stays in api; React auth hooks in hooks/auth; screens in components/auth. Security owns device identity and pairing credentials (pairing/), token storage (vault/), token protection (session/), biometrics and gates. The top-level session/ module owns login/logout, restoration, refresh and clinic switch/removal orchestration. Inventory actual implementations and re-exports before relocation. Avoid unnecessary indirection only if runtime/import order, public surfaces and behavior remain equivalent. Preserve tenant/provider isolation, token lifetimes, storage keys, pairing binding, encryption, authentication gates and startup order. No redesign of existing auth cycles.

SecureStore remains unchanged (FE-DEC-012). Future storage separation requires classification of sensitive vs non-secret values, migration and compatibility planning; registry and privacy settings are not automatically non-sensitive. Do not migrate storage in cleanup.

## 5. Platform and transport boundaries

Android and iOS are the supported production targets (FE-DEC-009). Retain existing web code, dependencies and configuration without promising web production support. Preserve native module interfaces, permissions, plugins, backup/transport settings, app identity, deep links, platform resolution, Expo SDK 57 and existing dependency versions. Preserve HTTP paths, request/response fields, status/error behavior, auth binding, WatermelonDB protocol, sync triggers/order/retry/conflict behavior and per-clinic database identity. Schema and migrations are protected. Do not change permissions, storage or dependency versions under cleanup.

## 6. Presentation and design (FE-DEC-017)

Use existing NativeWind, semantic tokens, themed primitives and theme hooks. Native style objects are appropriate when required by native APIs. Preserve appearance, accessibility, translations, gestures, safe-area insets, layouts, dark mode, RTL, component lifecycle and navigation. Shared abstractions must represent shared responsibility, not visual resemblance alone. No redesign.

## 7. Verification

Typecheck, lint comparison, existing tests, localization and platform exports are necessary but do not prove native or visual equivalence. Use appropriate isolated native/runtime/visual evidence for high-risk changes. If unavailable, defer the affected work. Record baseline and actual results; no production data or remote EAS actions without authorization.

## 8. Data-layer ownership (authorized 2026-12-19)

This section records the approved data-layer refactor. It does not replace FE-DEC-001. Keep the technical-layer layout. Do not introduce `features/`, `repositories/`, `domain/`, or `utils/` trees.

Current source still mixes some of these responsibilities. The inventory of present owners is in [data operations](data-operations.md). Implementation proceeds incrementally on `refactor/mobile-data-layer`, branched from `main`. `feature/calendar-reconstruction` remains a separate line of work.

### Target owners

| Owner | Responsibility |
|---|---|
| `api/` | Axios instance, interceptors, HTTP endpoint functions, transport mapping |
| `database/` | Schema, models, migrations, SQLCipher, clinic database lifecycle, Watermelon sync execution |
| `database/access/` | Focused query, observation, and persistence modules for clinical aggregates and lookups |
| `helpers/{domain}/` | Pure domain rules and application commands that orchestrate validation, access modules, transactions, and `requestSync` |
| `hooks/{domain}/` | React observation, form state, and calls into commands or access modules |
| `session/` | Login/logout, refresh orchestration, clinic switch/removal, captured clinic execution context |
| `services/` | Periodic, connectivity, and token-refresh triggers |
| TanStack Query | Remote auth/sync request lifecycle only |
| WatermelonDB | Clinical records, pending local changes, reactive local queries |
| Zustand | Session, preferences, sheet drafts, justified derived UI caches |

Do not create `database/access/` until the first access module is implemented. Do not add empty folders for symmetry.

### Dependency direction

Presentation → hooks → application commands / helpers → `database/access` and `api`.

Simple reads may go hook → `database/access` without a pass-through command. Access modules return Watermelon models or observation sources. Hooks keep snapshot and view-model mapping.

Commands must be callable without React. Form hooks own field state and submission UX. They must not own `database.write` after their command is extracted.

### Decisions

- Local clinical writes stay on WatermelonDB. Do not wrap them in TanStack Query and do not add a second offline mutation queue.
- Compound writes use one `database.write`, prepared operations, and one `batch`. Nested writers are forbidden. `requestSync` runs only after a successful commit.
- Capture clinic execution context at command start: customer id, user/provider id, database instance, and session epoch. Fail the operation if that context is no longer active.
- Keep `ClinicDatabaseManager`, per-clinic files, binding checks, Wi-Fi-only policy, and Watermelon pull/push. Extend sync joining so a write during an in-flight cycle is not overlooked.
- Keep `ApiError` for HTTP failures and existing domain error classes. Add a clinic-context error when stale execution context is rejected.
- Preserve deletion, duplicate-patient, financial, and provider-scope business rules unless a listed correctness fix is in the authorized task.
- Appointment persistence belongs with appointment helpers/commands. Schedule owns calendar presentation, navigation, and justified calendar caches.

Confirmed correctness fixes in this refactor: login HTTP 401 must not be treated as token expiry; 401 retry must not rebind to a different clinic or session; an in-flight sync join must not drop a later local write; membership-only `observe()` on lookup/working-hour queries must emit field updates; patient-delete balance must be re-checked inside the writer.

### Merge note

`main` still contains month/week/day calendar caches, appointment search, and month quick-add writes. `feature/calendar-reconstruction` replaces that presentation. Data-layer work on this branch must inventory `main` and later reconcile appointment read/write modules with the calendar branch. Do not edit calendar-branch files from this worktree.
