# Feature-first architecture
Status: active permanent policy (feature-first migration completed in Phase 8).

```
src/
  app/                    # Expo Router routes/layouts only
  bootstrap/              # startup, root providers, app lifecycle, service bindings
  features/
    authentication/
    onboarding/
    clinics/
    appointments/
    patients/
    payments/
    recalls/
    settings/
  core/
    api/
    database/
    security/
    session/
    sync/
  shared/                 # domain-neutral, theme-independent hooks, utils, state, types, constants
  design-system/          # components, theme, tokens, icons, motion
  localization/           # resources/{ar,en,fr}, configuration, RTL, locale preference state
```

Keep static assets (`assets/brand/`, `assets/images/`), native modules (`modules/`), config plugins (`plugins/`), and build/validation scripts (`scripts/`) outside `src/`. Legacy root folders (`src/components`, `src/constants`, `src/helpers`, `src/hooks`, `src/stores`, `src/assets`, etc.) are permanently retired and blocked by `ARCH-ROOT`. Do not create empty folders.

Feature folders may contain `screens`, `components`, `hooks`, `state`, `services`, `repositories`, `api`, `models`, `types`, `constants`, `utils`, and named workflow folders only when needed. Screens compose UI; hooks bind UI to state and operations; services orchestrate business operations; repositories own persistence queries/writes; `api` owns endpoint adapters; `models`/`types` own contracts. No mandatory interface/use-case layer for trivial operations.

Ownership boundaries:
- `appointments` owns calendar, schedule views, quick-add parsing, availability, and scheduling workflows.
- `clinics` owns clinic selection and membership UI.
- `core/session` owns clinic switching, clinic removal, token refresh, registration recovery, offline unlock, and provider logout orchestration.
- `settings` composes public feature and core controls.
- `authentication` owns sign-in UI and auth transitions; `onboarding` owns QR pairing UI; `core/security` owns credential vaults, biometrics, auth gates, and RBAC helpers.
- `bootstrap` owns startup recovery, root provider composition, and cross-layer port binding (`bindCoreServices.ts`, `bindFeatureServices.ts`).
- `design-system` owns visual primitives, tokens, theme generation, and global appearance preferences (`themePreferencesStore.ts`).
- `localization` owns translation resources, i18n initialization, RTL application, and locale preference state (`localePreferencesStore.ts`).
- `shared` owns strictly domain-neutral, theme-independent utilities, hooks, and lightweight client stores.

## Allowed dependencies

| From | To (in addition to self) |
|---|---|
| `app` | `bootstrap`, `features`, `shared`, `design-system`, `localization` |
| `bootstrap` | `features`, `core`, `shared`, `design-system`, `localization` |
| `features` | approved `features` public APIs, `core` public APIs, `shared`, `design-system`, `localization` |
| `core` | approved `core` public APIs, `shared` |
| `design-system` | `shared` |
| `localization` | `shared` |
| `shared` | `shared` only |

Approved cross-feature dependency allowlist (`architecture-policy.json` `featureAllowlist`):
- `authentication` -> *(none)*
- `onboarding` -> `authentication`, `clinics`
- `clinics` -> *(none)*
- `patients` -> *(none)*
- `appointments` -> `patients`
- `payments` -> `patients`
- `recalls` -> `patients`, `appointments`
- `settings` -> `clinics`, `appointments`, `patients`

Approved core module dependency allowlist (`architecture-policy.json` `coreAllowlist`):
- `api` -> *(shared only)*
- `security` -> `api`
- `database` -> `security`
- `sync` -> `api`, `database`, `security`
- `session` -> `api`, `database`, `security`, `sync`

Public boundary rules:
- Every feature and core module (plus `shared`, `design-system`, and `localization`) exposes explicit named/type exports in `index.ts`; no `export *`, no implementation logic in barrels, and no internal self-imports through own barrel (`ARCH-SELF-BARREL`).
- Cross-module imports use public entry points (`@/features/<name>`, `@/core/<name>`, `@/shared`, `@/design-system`, `@/localization`); use relative imports inside the same owner.
- No deep imports (`ARCH-DEEP-FEATURE`, `ARCH-DEEP-CORE`, `ARCH-PUBLIC-ENTRY`), relative boundary escapes (`ARCH-RELATIVE-ESCAPE`), circular dependencies (`ARCH-CYCLE`), or reverse dependencies, including `import type`.
- Route files under `src/app/` may export `default` as required by Expo Router; route params and navigation guards are allowed, while infrastructure imports (`@/core/*` except through `bootstrap` or `features`) and business orchestration are prohibited (`ARCH-ROUTE-INFRASTRUCTURE`).

Dependency inversion at `bootstrap`:
- `src/bootstrap/bindCoreServices.ts` injects SecureStore persistence into `design-system` (`themePreferencesStore`) and `localization` (`localePreferencesStore`) via `createDeferredPersistStorage` before store hydration, and binds localized message callbacks into `core/api`, `core/session`, and `core/sync` so `design-system`, `localization`, and `core` never import upward.
- `src/bootstrap/bindFeatureServices.ts` binds feature workflow ports during `initializeApplication()` (authentication login teardown/schedule entry, plus `addPatientAppointmentBinding` and `patientScheduleBinding` so `patients` coordinates optional appointment creation and schedule navigation without a reverse `patients -> appointments` edge). The add-patient appointment step consumes a compile-time-checked form-state contract for the fields `AddAppointmentDetailsStep` reads.

## Permanent extension workflows

1. **Adding a new feature**: Obtain maintainer approval, create `src/features/<feature>/index.ts` with explicit named exports, register `<feature>` in `architecture-policy.json` (`features`, `featureAllowlist`, `publicEntryPoints`), and run `npm run check`.
2. **Adding a new core module**: Obtain maintainer approval, create `src/core/<module>/index.ts`, register `<module>` in `architecture-policy.json` (`coreModules`, `coreAllowlist`, `publicEntryPoints`) preserving a directed acyclic core graph, and run `npm run check`.
3. **Adding a public API export**: Re-export the symbol or type explicitly from the owning module's `index.ts` (`export { symbol } from "./path"` / `export type { Type } from "./path"`). Never add `export *` or runtime logic in `index.ts`.
4. **Adding a shared utility**: Place under `src/shared/` only when genuinely domain-neutral and independent of theme, localization, core, and features (`shared -> shared` only); export from `src/shared/index.ts` if consumed across modules.
5. **Adding a design-system component**: Place under `src/design-system/components/` in a PascalCase file matching its primary component export, consume semantic design tokens (`semantic` / `useNativeColors`), depend only on `design-system` internals or `@/shared`, and export from `src/design-system/index.ts`.
6. **Adding a cross-module dependency**: Prefer bootstrap port injection (`bindCoreServices.ts` / `bindFeatureServices.ts`) over widening allowlists. Any new `featureAllowlist` or `coreAllowlist` edge requires explicit maintainer approval before editing `architecture-policy.json` and updating this document.
7. **Requesting a permanent exception**: Only maintainer-approved exceptions may be added to `architecture-policy.json` (`exceptions` or `approvedNameExceptions`). Every code exception must target an exact file path (no wildcards) and include `symbol` (or `allowedTypeOnlyEdges` for `ARCH-CYCLE`), `justification`, `approver`, `removalCondition`, `reassessmentTrigger`, and normalized LF `contentSha256`. Any modification to an exempted file invalidates `contentSha256` and fails `loadPolicy` until reassessed.
