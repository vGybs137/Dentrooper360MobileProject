# Feature-first architecture
Status: target policy; migration governed by refactoring-plan.md.

```
src/
  app/                    # Expo Router routes/layouts only
  bootstrap/              # startup, root providers, app lifecycle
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
  shared/                 # components, hooks, utils, types, constants as needed
  design-system/          # components, theme, tokens
  localization/           # resources/{ar,en,fr}, configuration, RTL
```
Keep assets, native modules, plugins and build scripts outside src as currently required. Do not create empty folders. Feature folders may contain screens, components, hooks, state, services, repositories, api, models, types, constants, utils and named workflow folders only when needed. Screens compose UI; hooks bind UI to state and operations; services orchestrate business operations; repositories own persistence queries/writes; api owns endpoint adapters; models/types own contracts. No mandatory interface/use-case layer for trivial operations. Appointments owns calendar and scheduling; clinics owns clinic selection and membership UI; core/session owns switching/removal/logout orchestration; settings composes public feature controls. Authentication owns sign-in UI; onboarding owns pairing UI; core/security owns credential mechanisms. Bootstrap owns startup recovery and provider composition. Design-system owns primitives; shared/components owns domain-neutral composites. Feature preferences belong to their owner, global appearance to design-system, locale to localization, sync preferences to core/sync.

## Allowed dependencies
| From | To (in addition to self) |
|---|---|
| app | bootstrap, features, shared, design-system, localization |
| bootstrap | features, core, shared, design-system, localization |
| features | approved feature public APIs, core public APIs, shared, design-system, localization |
| core | approved core public APIs, shared |
| design-system | shared |
| localization | shared |
| shared | shared only |

Every feature and core module exposes explicit named exports in index.ts; no export-star, no implementation in barrels, no internal import through own barrel. Cross-module imports use public entry points; relative imports inside owner, @/ aliases across owners. No deep imports, circular imports or reverse dependencies, including type imports. Core adapters needing credentials receive injected ports/callbacks from bootstrap; never import feature stores. Shared must not import design-system; move themed composites into design-system or inject presentation. Initial proposed cross-feature edges: onboarding -> authentication, clinics; appointments -> patients; settings -> clinics, authentication, appointments, patients. Validate actual graph before approving; patient creation with optional appointment is composed via bootstrap or injected appointment operation, not a reverse edge. Any additional edge requires approval. Core graph must be inventoried and approved before enforcement; avoid api/session refresh cycles by injection. Route files may export default as required by Expo; route params/navigation guards are allowed, business decisions are delegated. No direct database/API calls in screens/components.
