# Mobile Project Structure

Status: Approved target — 2026-12-13. This is an ownership guide, not a mandate to create empty folders or migrate every file. Existing exceptions require evidence before relocation.

```text
mobile-app/
  AGENTS.md
  CURSOR.md
  .editorconfig
  docs/engineering/
  docs/maintenance/
  src/
    app/                      Expo Router routes and layouts
    api/                      HTTP client and endpoint functions
    components/
      app/                    Shell and startup presentation
      auth/                   Auth screens (when safely extracted)
      ui/                     Shared primitives
      list/                   Shared clinical lists
      search/                 Shared search
      patients/ payments/ recalls/ schedule/ settings/
    hooks/{domain}/
    helpers/{domain}/
    stores/
    database/                 Models, schema, migrations, SQLCipher, sync
      access/                 Clinical query, observation, and persistence modules (create when first used)
    security/                 Vault, pairing, session protection, gates, biometrics
    session/                  Session lifecycle orchestration
    services/                 Background operations
    providers/ contexts/
    types/{domain}/
    constants/ theme/ tokens/ i18n/
  modules/                    Existing native modules
  plugins/                    Existing Expo config plugins
  scripts/                    Existing tooling
```

## Placement rules

- Keep api singular, camelCase folders and domain folders under hooks/ and helpers/. Do not create utils/. Preserve calendar math in helpers/schedule/calendar/. Preserve the intentional appointments route versus schedule UI path asymmetry.
- Keep the technical-layer layout. Do not add `features/` or `repositories/`. Put clinical data-access modules in `database/access/` when implementation starts. Put application commands in `helpers/{domain}/`. Record current owners in [data operations](data-operations.md).
- app retains existing route paths, layouts, params, scheme and default exports. Extract login, onboarding and QR scanner screens into components/auth and startup screen into components/app only with lifecycle/navigation equivalence. Route composition may remain in app. Do not extract hooks mechanically.
- Reuse existing layout components first; shared patients/payments/recalls wrapper is permitted only with visual/lifecycle evidence. Do not force schedule/settings into that wrapper. Rename the layout wrapper symbol that collides with ScheduleScreen only after reference checks; do not rename the route path.
- Separate security mechanisms from top-level session orchestration as described in [architecture](architecture.md). Prepare file/type mapping and check initialization before relocating. Preserve public re-exports where needed; remove indirection only after compatibility proof.
- Keep transport types, local persistence models and UI types distinct. Keep existing type owners when coherent; no duplicate type definitions. Maintain platform file suffixes and resource/native module identities.
- Decompose large modules only by meaningful independent responsibilities, with proof of equivalence. Preserve parser behavior, form state, database writes and effects. No arbitrary file-size thresholds.
- Preserve schema, migrations, native configuration, asset paths, localization files, dependency manifests and tooling behavior except separately authorized CI task.

## Agent instructions

AGENTS.md is authoritative. CURSOR.md consolidates tool-specific guidance and links to AGENTS.md; remove the old CLAUDE.md explicitly during integration as requested by maintainer. Do not duplicate competing standards. Claude-specific automatic discovery may no longer occur; agents must receive or be directed to AGENTS.md/CURSOR.md explicitly.
