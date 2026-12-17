# Mobile Coding Standards

Status: Approved — 2026-12-13. Applies to handwritten mobile code; generated artifacts and framework-required conventions are protected. Follow root engineering principles and [architecture](architecture.md).

## 1. Naming and files (FE-DEC-018)

| Element | Convention |
|---|---|
| Multiword folders | camelCase; plural collections where meaningful |
| React component/model files | PascalCase matching primary export |
| Helpers and stores | camelCase |
| Hooks | use + camelCase; domain folder under hooks/ |
| Functions/variables | camelCase |
| Type names | PascalCase |
| Global constants/enum values | UPPER_SNAKE_CASE; preserve existing serialized values |
| Callback props | on* |
| Local event handlers | handle* |
| Tests | colocated *.test.ts; retain existing discovery |
| Route files | Expo Router naming and default exports |

Prefer one primary responsibility per file; closely related props, types and helpers may coexist. Do not impose file-length limits. Prefer named exports; preserve framework/established default exports for routes, models, schema, migrations and platform modules.

## 2. TypeScript and React

Maintain strict TypeScript, explicit public props/contracts and inferred clear locals. Prefer type aliases; interfaces are permitted when justified. Use type-only imports for types. Avoid any, unsafe casts and non-null assertions unless required by an established library boundary and justified. Preserve React Compiler and WatermelonDB decorator configuration. Follow Rules of Hooks for new/changed code; do not repair existing hook violations as incidental cleanup. Preserve hook invocation order, effects/dependencies, memoization, subscriptions, closures and component identity. Prefer function declarations for components/helpers and arrows for callbacks where consistent. Preserve error and cancellation behavior; record existing defects separately.

## 3. Imports (FE-DEC-014)

Use @/ across modules, direct relative imports for local siblings. Keep useful public barrels; never import a module's own barrel from its internals. Avoid new runtime cycles. Resolve schedule cache types via their existing owner scheduleAppointmentPreview.ts where equivalent, rather than introducing a redundant types module. Preserve platform-specific resolution and public exports. Do not convert test imports blindly if runner resolution differs.

## 4. Formatting (FE-DEC-008)

Two spaces, UTF-8, final newline, no trailing whitespace; respect existing line endings. Use local EditorConfig as non-breaking editor guidance. No new Prettier dependency, enforcement or mass formatting; no automatic Tailwind class sorting. Preserve generated CSS and native/generated artifacts; use approved generators only when authorized. Comments explain intent and constraints, not obvious syntax.

## 5. UI and state

Follow existing NativeWind and semantic tokens; use StyleSheet/inline native styles when required. Reuse existing primitives before adding abstractions. Keep state with its approved owner. Preserve user-facing text, accessibility, localization, RTL and visual behavior. Do not mechanically replace hardcoded values or change classes. Maintain existing React Hook Form and other library behavior.

## 6. Verification

No new lint violations. Existing diagnostic debt remains identifiable; mechanically remap baseline identities only with reviewed one-to-one diagnostic correspondence, not blanket regeneration. Do not suppress rules or hide failures. Remove code only after proving no imports, dynamic/platform resolution, tests, configuration or external/tool consumers. Preserve contracts, migrations and native settings. See cleanup plan for temporary restrictions.
