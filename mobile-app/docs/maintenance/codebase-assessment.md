# Mobile Application Codebase Assessment

## 1. Document information

| Field | Value |
| --- | --- |
| Document | Mobile application codebase assessment |
| Status | Assessment baseline; not an approved standards document |
| Scope | `mobile-app` only |
| Branch | `refactor/codebase-standrization` |
| Commit | `c9caaf1bdb14d8c09ec5fef8107601f83f52f1d8` |
| HEAD at completion | `d4bdab858665f9d8f6e32a0d8c0612f088e98fa7` (`docs(sync-service): document codebase assessment and deferred issues`). `mobile-app` source is unchanged between the assessed commit and this HEAD. |
| Assessed on | 2026-12-13 |
| Governing documents | `AGENTS.md`, `docs/engineering/principles.md`, `docs/maintenance/cleanup-plan.md`, `docs/maintenance/known-issues.md`, `mobile-app/AGENTS.md`, `mobile-app/CLAUDE.md`, `mobile-app/CURSOR.md`, `mobile-app/README.md` |
| Mode | Read-only source assessment under the active cleanup protocol |
| Backend contract inspection | Working tree at the assessed commit. Backend and sync-service implementations were not modified. Mobile HTTP paths and WatermelonDB payload names were inspected as integration contracts. |

This document records the observed mobile organization, conventions, inconsistencies, cleanup candidates, and deferred defects. Proposed conventions in section 20 are candidates only. They are not approved standards.

## 2. Executive summary

The mobile application is an Expo SDK 57 / React Native 0.86 clinic client. It pairs a device to a clinic, authenticates a provider, stores clinic data in per-customer WatermelonDB files, and synchronizes with the Clinic API over the mobile pull/push protocol. The implemented architecture is a pragmatic technical-layer layout with feature folders inside those layers. It is appropriate for the current size: about 552 files under `src`, 165 of them UI components, with schedule as the largest feature.

Route files under `src/app` are mostly thin Expo Router entries. Screens live in `src/components/{domain}`. Session and preference state live in Zustand stores. Server mutations for auth and startup sync use TanStack Query. Clinical lists observe WatermelonDB. Tokens, pairing, and SQLCipher keys use a dedicated security surface. This split is established and should be treated as the baseline, not replaced with a new architectural pattern.

The most useful cleanup work is consistency work that preserves behavior: leftover deprecated aliases, unused constants, documentation drift, mixed barrel versus direct imports, mixed relative versus `@/` imports in a few auth helpers, duplicate tab-route wrappers, large screen and hook files, and agent instructions that do not yet describe the implemented conventions. Route names, sync payloads, schema, migrations, native module interfaces, and visual behavior are protected compatibility boundaries.

Verification baseline on this machine: `npx tsc --noEmit` succeeded. `npm run test:hardening` succeeded. `npm run i18n:check` succeeded. The Android JavaScript export succeeded. The tracked lint baseline did not match current diagnostics: 134 errors, 72 warnings, 6 suppressed, with two added groups. `npm audit` reported 37 advisories, including 2 critical and 15 high. CI commands `npm run typecheck` and `npm run lint:ci` are missing from `package.json`, and `engines` is undeclared. Those outcomes are recorded and were not changed.

## 3. Assessment scope and methodology

Inspected:

- Project configuration: `package.json`, lockfile, `app.json`, `eas.json`, TypeScript, ESLint, Babel, Metro, Tailwind, NativeWind, and `.nvmrc`.
- Application source under `src`, local Expo module `modules/clinic-file-protection`, config plugins, scripts, and assets.
- Navigation, UI, state, API, synchronization, persistence, authentication, localization, tests, and agent instructions.
- CI workflow `.github/workflows/mobile-app.yml`.
- Expo SDK 57 versioned documentation for framework identity. Installed versions were read from `package.json` and `node_modules`.

Method:

- Verified the actual tree rather than assuming the starter Expo layout described by `README.md`.
- Sampled equivalent screens, hooks, stores, and models rather than treating every formatting difference as a separate finding.
- Distinguished internal names from route paths, serialized API names, database table/column names, and storage keys.
- Recorded defects without changing them.
- Did not read `.env.local` contents. The file exists locally and is gitignored.

Out of scope: separate assessment of `backend-api` and `sync-service`. Those projects were considered only as counterparts of authentication and synchronization contracts.

## 4. Repository and project structure

### 4.1 Directory tree

```text
mobile-app/
  AGENTS.md
  CLAUDE.md
  CURSOR.md
  README.md
  LICENSE
  package.json
  package-lock.json
  .nvmrc
  app.json
  eas.json
  tsconfig.json
  eslint.config.js
  eslint-baseline.json
  babel.config.js
  metro.config.js
  tailwind.config.js
  global.css
  nativewind-env.d.ts
  expo-env.d.ts
  .gitignore
  .claude/settings.json
  .vscode/{extensions.json,settings.json}
  assets/images/
  assets/expo.icon/
  plugins/
    withClinicBackupRules.js
    withReleaseTransport.js
  modules/clinic-file-protection/
    package.json
    expo-module.config.json
    src/index.ts
    ios/ClinicFileProtectionModule.swift
    android/.../ClinicFileProtectionModule.kt
  scripts/
    check-i18n-keys.mts
    check-lint-baseline.mjs
    generate-theme-css.mjs
    run-hardening-tests.mts
    bench-month-view-perf.mjs
    bench-scale.mjs
    test-quick-add-parser.ts
  src/
    app/                  Expo Router entries
    api/                  HTTP client and endpoint functions
    assets/               In-app SVG logos
    components/
      app/                Shell, auth chrome, tabs, overlays
      ui/                 Shared design-system components
      list/               Shared entity list
      search/             Shared entity search
      patients/
      payments/
      recalls/
      schedule/
      settings/
    constants/
    contexts/             Two schedule UI contexts
    database/
      models/
      sqlcipher/
    helpers/
      api/ auth/ i18n/ patients/ payments/ recalls/ schedule/ sync/ ui/
    hooks/
      auth/ data/ patients/ payments/ recalls/ schedule/ sync/ ui/
    i18n/resources/{en,fr,ar}/
    providers/
    security/
      biometric/ clinicSwitch/ gates/ pairing/ rbac/ session/ vault/
    services/             Periodic sync, connectivity sync, token refresh
    session/              Logout, clinic switch, clinic removal
    stores/               Zustand stores
    theme/
    tokens/
    types/{api,auth,schedule,sync}/
```

Generated or local output omitted from the tree: `node_modules/`, `.expo/`, `android/` (present locally, gitignored), and `artifacts/` (gitignored). There is no `mobile-app/docs` tree before this assessment. There is no `ios/` directory in the working tree. There is no `utils/` directory, matching `CURSOR.md`.

### 4.2 Installed framework and library versions

| Package | Declared | Installed / notes |
| --- | --- | --- |
| Node (`.nvmrc`) | `24.22.1` | Local `node -v` is `v24.22.1` |
| npm | undeclared in `package.json` | Local `npm -v` is `11.19.1` |
| `expo` | `~57.0.15` | Installed `57.0.15` |
| `react-native` | `0.86.2` | Installed `0.86.2` |
| `react` / `react-dom` | `19.2.3` | Matches Expo 57 docs (`19.2.3`, RN `0.86`) |
| `expo-router` | `~57.0.15` | File-based routing, typed routes enabled |
| `typescript` | `~6.0.3` | Installed `6.0.3` |
| `eslint` | `^9.0.0` | Installed `9.39.5` |
| `nativewind` | `^4.2.7` | Installed `4.2.7` |
| `@nozbe/watermelondb` | `^0.28.0` | Installed `0.28.0` |
| `zustand` | `^5.0.15` | Global and feature state |
| `@tanstack/react-query` | `^5.101.4` | Auth/session queries and mutations |
| `axios` | `^1.19.0` | HTTP client |
| `i18next` / `react-i18next` | `^26.4.2` / `^17.0.13` | `en`, `fr`, `ar` |

Expo 57 documentation lists React Native 0.86, React 19.2.3, and minimum Node 22.13.x. The project pin is newer than that minimum and matches the installed SDK line.

### 4.3 Scripts, package management, and CI

Package manager is npm with `package-lock.json`. Declared scripts:

| Script | Command |
| --- | --- |
| `tokens:css` | `node scripts/generate-theme-css.mjs` |
| `prestart` | `npm run tokens:css` |
| `start` | `expo start` |
| `reset-project` | `node ./scripts/reset-project.js` |
| `android` / `ios` / `web` | Expo run/start commands |
| `lint` | `expo lint` |
| `test:hardening` | `npx --yes tsx scripts/run-hardening-tests.mts` |
| `i18n:check` | `npx --yes tsx scripts/check-i18n-keys.mts` |

CI (`.github/workflows/mobile-app.yml`) expects `engines.node`, `engines.npm`, `npm run typecheck`, `npm run lint:ci`, `npm ci --engine-strict`, hardening tests, i18n validation, and `npm audit`. Those engines fields and the `typecheck` / `lint:ci` scripts are absent. See FE-001 and ISSUE-030.

### 4.4 Native, build, and release configuration

- `app.json` sets scheme `dentrooper360`, portrait orientation, automatic UI style, typed routes, and React Compiler.
- Plugins: `expo-router`, `expo-camera` with barcode scanning, splash screen, `expo-build-properties` (Android cleartext off; iOS simdjson pod for WatermelonDB), SecureStore and local authentication Face ID copy, `expo-sqlite` with SQLCipher, `withClinicBackupRules`, `withReleaseTransport`.
- Android package: `com.gabielchabab.Dentrooper360`. `allowBackup` is false. Declared permissions: `CAMERA`, `RECORD_AUDIO`.
- iOS: `usesNonExemptEncryption: false`. `NSAllowsLocalNetworking` is true in `app.json`; `withReleaseTransport` removes local-network ATS allowances for non-development EAS profiles.
- `eas.json` defines `development`, `preview`, and `production` profiles. Production uses remote app versioning and auto-increment. This assessment did not start EAS jobs.
- `LICENSE` is the Expo MIT license from the starter template.

## 5. Architecture and dependency analysis

### 5.1 Observed architecture

The application uses technical layers with feature folders:

- Routing and composition: `src/app`, `src/providers`.
- Presentation: `src/components`, `src/theme`, `src/tokens`.
- Interaction and screen orchestration: `src/hooks`, some Zustand stores.
- Domain helpers: `src/helpers`.
- Transport: `src/api`, `src/helpers/api`.
- Persistence: `src/database`.
- Session orchestration: `src/session`, `src/security`.
- Background work: `src/services`.

This is not a feature-sliced architecture and not Clean Architecture. Screens still contain some orchestration. Business rules such as patient deletion, appointment creation, and pull-page merging live mainly in helpers. That existing separation is coherent enough for the current size (EP-006, EP-020).

### 5.2 Observed dependency direction

```mermaid
flowchart TD
  App[src/app routes]
  Providers[providers]
  Components[components]
  Hooks[hooks]
  Stores[stores]
  Helpers[helpers]
  Api[api]
  Database[database]
  Security[security]
  Session[session]
  Services[services]
  Types[types / constants / i18n / tokens]

  App --> Components
  App --> Hooks
  App --> Stores
  App --> Providers
  Components --> Hooks
  Components --> Stores
  Components --> Helpers
  Components --> Database
  Hooks --> Database
  Hooks --> Stores
  Hooks --> Helpers
  Hooks --> Api
  Providers --> Database
  Providers --> Stores
  Session --> Api
  Session --> Database
  Session --> Security
  Session --> Stores
  Services --> Database
  Services --> Stores
  Api --> Helpers
  Helpers --> Database
  Helpers --> Security
  Helpers --> Stores
  Security --> Stores
  Security --> Api
  Database --> Stores
  Database --> Security
  Components --> Types
  Helpers --> Types
```

The intended direction is mostly downward from routes to screens to hooks/helpers to API and database. Several reverse or cross-layer imports exist and are part of the current runtime:

- Database and helpers read Zustand auth state.
- Auth API functions open clinic databases and write the registry.
- Security re-exports API functions, session orchestrators, and store hooks.
- HTTP interceptors call session refresh helpers, which call auth API functions.

These couplings support session and tenant binding. Changing them would be an architectural decision, not a mechanical cleanup (FE-008).

### 5.3 Import aliases and barrels

`tsconfig.json` maps `@/*` to `./src/*` and `@/assets/*` to `./assets/*`. Most application imports use `@/`. Remaining relative imports are local (`../httpClient`) or concentrated in `helpers/auth` tests and a few auth helpers (`../../types/...`).

Barrels exist for `api`, `stores`, `security`, `database`, `constants`, `theme`, `tokens`, `components/ui`, and several feature folders. Usage is mixed: many screens import `@/components/ui`, while some UI internals import sibling files directly. `InlineSelect` imports from `@/components/ui`, which creates a barrel cycle (FE-009).

### 5.4 Circular dependencies

A static import walk of `src` found these cycle groups:

| Cycle | Assessment |
| --- | --- |
| `components/ui/index.ts` ↔ `InlineSelect.tsx` | Barrel cycle. Structural. |
| Watermelon model type imports among `Appointment`, `Patient`, `Payment`, `Recall`, `Service`, `AppointmentType`, `Location` | Expected for relation typing. Intentional. |
| Auth API ↔ session refresh ↔ interceptors ↔ HTTP client | Runtime cycle around token refresh. Behavioral, not a cleanup target. |
| `useMonthAppointmentsCache` ↔ `scheduleEvents` | Helper imports cache types from the hook module. Structural. |
| Add-appointment barrel ↔ add-patient barrel | Feature barrels import each other through sheets. Structural. |

No architectural enforcement tool exists beyond TypeScript, ESLint, and the lint baseline.

### 5.5 Suitability for size and complexity

The technical-layer layout with domain folders is appropriate. Schedule UI is large and already subdivided (`monthView`, `weekView`, `dayView`, `timedGrid`, `addAppointment`). Shared list and search screens exist. A move to feature-sliced packages would be a new pattern and is not justified by current evidence (EP-001, EP-020, CL-008).

## 6. Build, lint, type-check and test baseline

Environment: Windows, Node `v24.22.1`, npm `11.19.1`, working tree on the assessed commit. Commands were run from `mobile-app`. `node_modules` was already present. Dependencies were not installed or upgraded.

| Command | Outcome |
| --- | --- |
| `npx tsc --noEmit --pretty false` | Succeeded. Exit code 0. No TypeScript diagnostics. `package.json` has no `typecheck` script. |
| `npm run typecheck` | Failed. `Missing script: "typecheck"`. |
| `npm run test:hardening` | Succeeded. Exit code 0. Printed `hardening: all mobile unit tests passed`. `clinicalPull.test.ts` logged an expected photo-timeout `ApiError`. `recordIdCache.test.ts` produced no console line and exited 0. |
| Extra unit tests omitted from the hardening list | `offlineHelpers`, `overlap`, `scheduleEvents`, `layoutTimedDayColumn`, `monthViewLayout`, and `assignColumns` tests succeeded. |
| `npx --yes tsx --tsconfig tsconfig.json scripts/test-quick-add-parser.ts` | Failed. Transform error loading `react-native/index.js` (`Unexpected "typeof"`). |
| `npm run i18n:check` | Succeeded. `fr/ar cover all 12 en namespaces`. |
| `npm run lint` | Not used as the CI gate. Available as `expo lint`. |
| `node scripts/check-lint-baseline.mjs` | Failed. Exit code 1. `eslint: 134 errors, 72 warnings, 6 suppressed`. Added diagnostics versus baseline: `ThemedText.tsx` `react-hooks/rules-of-hooks`; `ClinicSessionProvider.tsx` `react-hooks/exhaustive-deps` unnecessary `managerVersion`. |
| `npm run lint:ci` | Failed. `Missing script: "lint:ci"`. |
| `npm audit --json` | Failed. Exit code 1. Totals: info 0, low 0, moderate 20, high 15, critical 2, total 37. |
| `npx expo export --platform android --output-dir artifacts/android-export` | Succeeded. Android Hermes bundle written under gitignored `artifacts/`. |
| `npx expo export --platform web --output-dir artifacts/web-export` | Failed. `react-native-pager-view` imports a native-only module during web static rendering. |
| Native Android/iOS compile, EAS build, `expo start` | Not run. Native release builds and remote EAS jobs are outside the safe assessment baseline. |

`tsconfig.json` excludes `**/*.test.ts`, so the type-check baseline does not cover test files.

Lint baseline file `eslint-baseline.json` currently tracks 198 diagnostic groups. Dominant tracked rules include `react-hooks/refs` (82), `react-hooks/exhaustive-deps` (39), `react-hooks/set-state-in-effect` (29), `react-hooks/immutability` (21), and `@typescript-eslint/array-type` (16). The baseline is the enforcement mechanism; `expo lint` itself reports existing debt.

npm audit advisories include direct packages `axios` (high), `expo-router` (high), `expo` (moderate), `@nozbe/watermelondb` (moderate), and `react-native-svg` (moderate). Critical reports name transitive `cross-spawn` and `shell-quote`. Advisory identifiers are recorded in ISSUE-032 without exploit details. Dependency upgrades are outside cleanup scope (CL-007).

## 7. File and folder organization

### 7.1 Dominant patterns

- `src/app` holds Expo Router files. Most detail and search routes re-export a screen and normalize params.
- Feature UI lives under `src/components/{patients,payments,recalls,schedule,settings}`.
- Shared UI lives under `components/ui`, with `list` and `search` as shared screen patterns.
- Hooks live under `src/hooks/{domain}` matching `CURSOR.md`. None were found at the `hooks/` root.
- Helpers live under `src/helpers/{domain}`. Calendar math lives in `helpers/schedule/calendar/`.
- Folder names are camelCase (`patientDetails`, `monthView`, `addPatient`). No kebab-case source folders were found.
- Tests are colocated as `*.test.ts` beside the unit under test. There is no separate test project.
- One primary export per file is the usual rule. Exceptions include UI prop types, form sections, and wire mappers.

### 7.2 Exceptions and inconsistencies

| Pattern | Dominant | Exceptions |
| --- | --- | --- |
| Route thinness | Detail/search routes re-export screens | `index.tsx`, `login.tsx`, `onboarding.tsx`, and `qr-scanner.tsx` contain flow logic |
| Tab screens | Patients, payments, and recalls wrap a list in `ThemedView` | Settings returns `SettingsScreen` only; schedule returns `ScheduleCalendarViews` |
| Feature path names | Appointments UI lives under `components/schedule` | Documented as intentional in `CURSOR.md` |
| Deprecated aliases | Current names `PatientFormFieldSection` / `PatientFormSectionErrorTrigger` | `FormFieldSection.tsx` and `FormSectionErrorTrigger.tsx` remain as deprecated re-exports |
| NativeWind theme sources | Tokens in `src/tokens` | `nativewindTheme.js` and color modules are JavaScript with declaration files |
| Session ownership | `session/` orchestrates logout and clinic switch | `security/clinicSwitch/switchClinic.ts` re-exports `session/switchClinic` |
| Device identity | `helpers/auth/deviceId.ts` owns device id storage | `security/pairing/pairingVault.ts` re-exports those helpers |
| Token recycle | `helpers/auth/sessionRefresh.ts` owns recycle/restore | `security/session/tokenRecycle.ts` re-exports it |

`components/schedule/ScheduleScreen.tsx` is a layout wrapper. The schedule tab route is also named `ScheduleScreen`. That is a naming collision, not a routing defect.

## 8. Naming conventions

### 8.1 Observed conventions

| Element | Dominant convention | Examples |
| --- | --- | --- |
| Components | PascalCase files and named exports | `PatientCard.tsx`, `ThemedText` |
| Hooks | `use` + camelCase | `usePatientDetails`, `useObservedQuery` |
| Helpers and stores | camelCase files | `httpClient.ts`, `authStore.ts` |
| Database models | PascalCase files, default class export | `Patient.ts` |
| Route files | Expo Router names, default export | `patients/[id].tsx` |
| Constants | UPPER_SNAKE_CASE | `API_TIMEOUT_MS`, `SYNC_TABLE_NAMES` |
| Types | PascalCase `type` aliases | `AuthUser`, `MobilePullRequest` |
| Translation files | camelCase namespaces | `patients.json`, `a11y.json` |
| Database tables/columns | snake_case | `patient_id`, `start_time` |
| API JSON | snake_case on write; mixed on some responses | `customer_id`, `appliedSyncScope` |

`interface` is rare. The scanned source uses `type` aliases almost everywhere. That is an established convention.

### 8.2 Representative inconsistencies

- `CURSOR.md` asks for camelCase folders and PascalCase components. The tree follows that. It also says not to mass-rename existing folders.
- Event handlers mix `handle*` and `on*` prefixes. Both appear in current UI.
- Some constants files mix values and small functions (`appointmentSearch.ts`, `navigation.ts`).
- `DEMO_CUSTOMER_ID` is declared and re-exported; repository search found no other use.
- `PATIENT_FORM_VALIDATION_MESSAGES` is marked deprecated and still exported from `constants/index.ts`.
- Default exports are used for routes, Watermelon models, schema, migrations, i18n instance, and platform tab components. Other modules use named exports.

Public route paths, storage keys, table names, and serialized fields must remain unchanged during cleanup (EP-012).

## 9. TypeScript and React conventions

`strict` is enabled. WatermelonDB decorators require `experimentalDecorators` and `useDefineForClassFields: false`.

| Topic | Dominant usage | Competing usage |
| --- | --- | --- |
| Typing | Explicit props types; inferred locals | Occasional `as unknown as` at UI/library boundaries |
| `any` | Almost absent | Watermelon adapter callbacks in `SqlcipherAdapter.ts` use `any[]` / `any` to match library signatures |
| Assertions | Rare non-null assertions | `groups[index]!`, `parts[0]!`; persist storage `!` |
| Nullability | `T \| null` is common for optional domain fields | Optional props use `?` |
| Functions | Function declarations for components and helpers | Arrow functions for callbacks and some store selectors |
| Exports | Named exports for components | Default exports where the framework requires them |
| Async | `async`/`await` | Background work often uses `void promise` |
| Errors | `ApiError` for transport and sync guards | Many `catch` blocks swallow background failures |
| Comments | Sparse intent comments | Some module-level design notes in database and security |
| Formatting | 2-space indent in sampled files | No Prettier config file; `prettier-plugin-tailwindcss` is a runtime dependency |
| Components | Function components | `forwardRef` on inputs; `memo` on many list and calendar items |

`any` is not a widespread contributor habit. Type assertions are limited. The TypeScript baseline is currently clean for application sources.

React Compiler is enabled in `app.json`. Several lint rules from the compiler/hooks plugin already fire and are baselined.

## 10. UI components and design system assessment

### 10.1 Organization

Shared primitives include `Button`, `ThemedText`, `ThemedView`, `ThemedIcon`, `BottomSheet`, `Dropdown`, `InlineSelect`, `EmptyState`, `Snackbar`, `ActionMenu`, and details chrome. Feature screens compose those primitives. List screens for patients, payments, and recalls share `EntityListScreen`. Search screens share `EntitySearchScreen`.

`ThemedText` is both text and input, including optional React Hook Form binding. `ThemedView` owns screen padding, insets, and stack spacing.

### 10.2 Styling, tokens, and theme

Styling is predominantly NativeWind `className` usage. `StyleSheet.create` appears in a few files (`RouteErrorBoundary`, `ScheduleCalendarViews`, `AppTabs.web`). Tokens are layered:

- `tokens/primitives` and `tokens/semantic` for space, type, and opacity.
- `tokens/colors.js` for light and dark palettes.
- `tokens/nativewindTheme.js` maps tokens into Tailwind.
- `tokens/generated-colors.css` is generated by `npm run tokens:css`.
- `theme/themeHooks.ts` exposes `useNativeColors()` for native color props.

Light and dark palettes exist. Theme mode is `system` / `light` / `dark` in `themePreferencesStore`, applied through NativeWind `colorScheme` and React Native `Appearance`. `tailwind.config.js` sets `darkMode: "media"`. Theme switching uses `ThemeEffects` and `ThemeSwitchOverlay`.

### 10.3 States, accessibility, and duplication

Loading, empty, and error states are present on shared lists through `EntityListScreen` and `EmptyState`. Database open failure has a retry surface in `ClinicDatabaseBoundary`. Connectivity uses `ConnectivitySnackbar`.

Accessibility props are used on shared controls such as `Button`, search, and several list items, and `a11y.json` exists for all three locales. Coverage is uneven across calendar cells and dense schedule chrome. That is an observation, not a redesign request.

Duplicated or leftover UI:

- Deprecated form aliases `FormFieldSection` and `FormSectionErrorTrigger`.
- Patients, payments, and recalls tab routes repeat the same `ThemedView` wrapper.
- Appointment form reuses `InlineSelect` through a thin alias `AppointmentInlineSelect`.
- Add-appointment details define a local `FormDivider` rather than the patient form divider. Similar appearance is not necessarily duplicated knowledge (EP-004).

Visual behavior, copy, and layout must not change during structural cleanup (CL-001).

## 11. Navigation and routing assessment

### 11.1 Route map

```mermaid
flowchart TD
  Root["_layout.tsx"]
  Index["index.tsx splash / session restore"]
  Auth["(auth)"]
  Tabs["(tabs)"]
  Appointments["appointments"]
  Patients["patients"]
  Payments["payments"]
  Recalls["recalls"]

  Root --> Index
  Root --> Auth
  Root --> Tabs
  Root --> Appointments
  Root --> Patients
  Root --> Payments
  Root --> Recalls

  Auth --> Onboarding["onboarding"]
  Auth --> Login["login"]
  Auth --> Qr["qr-scanner"]

  Tabs --> Schedule["schedule drawer + index"]
  Tabs --> PatientsTab["patients"]
  Tabs --> PaymentsTab["payments"]
  Tabs --> RecallsTab["recalls"]
  Tabs --> SettingsTab["settings"]

  Appointments --> AppointmentId["[id]"]
  Appointments --> AppointmentSearch["search"]
  Patients --> PatientId["[id]"]
  Patients --> PatientSearch["search"]
  Payments --> PaymentSearch["search"]
  Recalls --> RecallId["[id]"]
  Recalls --> RecallSearch["search"]
```

Protected compatibility boundaries:

| Path | Params observed |
| --- | --- |
| `/` | none |
| `/(auth)/onboarding` | none |
| `/(auth)/login` | `intro`, `customerId` |
| `/(auth)/qr-scanner` | `from`, `mode` |
| `/(tabs)/schedule` | none |
| `/(tabs)/patients`, `/payments`, `/recalls`, `/settings` | none |
| `/patients/[id]`, `/appointments/[id]`, `/recalls/[id]` | `id` |
| `/patients/search`, `/appointments/search`, `/payments/search`, `/recalls/search` | none observed at the route file |

The URL scheme is `dentrooper360`. No dedicated deep-link handler beyond Expo Router defaults was found. `expo-linking` is used to open patient contact URLs.

### 11.2 Auth and protection

`index.tsx` restores the session, optionally unlocks with biometrics, runs startup sync, and replaces to schedule or auth routes. `(tabs)/_layout.tsx` and the detail stacks wrap children in `AuthGate` and `ClinicDatabaseBoundary`. Auth routes are not wrapped in `AuthGate`.

`AuthGate` redirects unpaired devices to onboarding and unauthenticated sessions to `/`. Unlock is handled on the splash route.

Root layout mounts periodic sync, connectivity sync, token refresh, app lock, global sheets, connectivity snackbar, clinic-switch overlay, privacy shield, and the route error boundary.

Route names, paths, params, and the scheme are protected. Structural cleanup may thin route files only when navigation behavior stays equivalent. Auth flow screens currently own more logic than detail routes; moving that logic is a later decision if behavior cannot be proven equivalent.

## 12. State management assessment

| Kind | Mechanism | Ownership |
| --- | --- | --- |
| Session | `authStore` plus SecureStore vault | Tokens in memory / SecureStore; persist blob excludes tokens |
| Auth flow animation | `authFlowStore` | Onboarding/login splash coordination |
| Preferences | Zustand persist stores for theme, locale, schedule, patient, privacy, app lock | Device-local |
| Sync status | `syncStatusStore` | UI mirror of active clinic; registry remains per-clinic source of truth |
| Calendar UI | `calendarSelectionStore`, `scheduleViewModeStore` | Screen session state |
| Sheet drafts | `addAppointmentStore`, `addPatientStore` | Presentation state |
| Clinic switch | `clinicSwitchStore` | Overlay and error state |
| Server/session queries | TanStack Query | Login, pair, clinics list, startup session check, startup sync |
| Clinical data | WatermelonDB observers | Lists, details, schedule windows |
| Shared patient list | `activePatientsStore` module store | One observer with refcount |
| Local component state | `useState` / Reanimated shared values | Ephemeral UI |
| Context | `ClinicSessionProvider`, two schedule contexts, form focus context | Database handle and local UI coordination |

Equivalent responsibilities are mostly consistent: preferences in Zustand, clinical reads through observers or window caches, auth mutations through React Query. Schedule appointment windows use custom caches rather than React Query. That is an existing difference tied to Watermelon observation, not a reason to introduce another cache library.

`QueryProvider` uses a process-wide client with `staleTime` 60 seconds and `retry: false`. Query keys are centralized in `constants/queryKeys.ts`.

Persistence uses Zustand `persist`. Several preference stores write through SecureStore. Auth persistence sanitizes tokens out of the stored blob.

## 13. Business logic and feature organization

Screens are generally composition layers over hooks. Larger exceptions:

- `src/app/index.tsx` owns startup, restore, offline entry, and navigation decisions.
- `qr-scanner.tsx` owns pairing, add-clinic selection, and login handoff.
- `useAddPatientForm.ts` (621 lines) owns patient form state, duplicate checks, and writes.
- `useAddAppointmentForm.ts` owns appointment form writes.
- `parseQuickAddAppointment.ts` (777 lines) owns month quick-add parsing.

Helpers already hold substantial domain logic: patient display and KPIs, duplicate detection, appointment subject/date helpers, recall KPIs, payment totals, and sync mapping. Writes use Watermelon `database.write` in helpers or form hooks, then `requestSync`.

Transport models live in `types/auth`, `types/sync`, and `types/api`. Wire types and mappers live beside auth and sync helpers (`WireAuthUser`, `toPullPayload`). Database models are Watermelon classes. UI models such as `PatientCardData` are mapped in helpers. That mapping split is established.

Validation for patient forms uses translation keys in `PATIENT_FORM_VALIDATION_KEYS`. React Hook Form is used for login and patient forms.

Opportunities for later structural separation, without behavior change: extract remaining write orchestration from the largest hooks into helpers that already exist nearby, and keep screens as composition. That extraction is optional cleanup and must preserve form behavior.

## 14. API integration and synchronization assessment

### 14.1 HTTP client

`src/api/httpClient.ts` creates one Axios instance with `API_BASE_URL`, 30s timeout, JSON headers, and an ngrok header when the base URL contains `ngrok`. Request interception attaches the bearer access token unless `skipAuth` is set. Response interception unwraps `{ success, data, errors, metaData }` and maps failures to `ApiError`. A 401 retries once after `recycleTokens()`.

`helpers/api/httpClient.ts` is a deprecated re-export of the interceptors. No application import of that deprecated module was found.

Endpoint functions live in `api/functions/auth.ts` and `api/functions/sync.ts`. Paths are constants:

| Operation | Path |
| --- | --- |
| Login | `/api/auth/login` |
| Refresh | `/api/auth/refresh` |
| Logout | `/api/auth/logout` |
| Pair | `/api/auth/pair` |
| Current user | `/api/auth/me` |
| Clinics | `/api/auth/clinics` |
| Switch clinic | `/api/auth/switch-clinic` |
| Unpair clinic | `/api/auth/unpair-clinic` |
| Mobile pull | `/api/sync/mobile/pull` |
| Mobile push | `/api/sync/mobile/push` |
| Patient photos | `/api/sync/mobile/patient-photos` |

Pull request mapping sends snake_case fields: `customer_id`, `last_pulled_at`, `schema_version`, `migration`, `limit`, `patient_after_id`, `include_profile_photos`. Pull responses currently read camelCase paging and scope fields (`appliedSyncScope`, `scopeVersion`, `hasMore`, `nextPatientId`). That mixed response shape is a compatibility boundary.

No `AbortController` usage was found. Cancellation is therefore absent at the HTTP layer.

Release API origin defaults to `https://mobile.dentrooper.com`. Development may use `EXPO_PUBLIC_API_URL` or the Expo host. Release builds ignore non-public HTTPS URLs.

### 14.2 Synchronization lifecycle

```mermaid
sequenceDiagram
  participant Trigger as Startup / periodic / reconnect / write debounce
  participant Sync as database/synchronize.ts
  participant Bind as assertClinicSyncBinding
  participant WM as Watermelon synchronize
  participant Pull as clinicalPull + pullChanges
  participant Push as pushChanges
  participant Photos as patient photo pages

  Trigger->>Sync: synchronize(customerId)
  Sync->>Bind: session, JWT clinic, registry
  Sync->>WM: pull then push
  WM->>Pull: paged clinical pull, photos stripped
  Pull-->>WM: merged changes + first-page timestamp
  WM->>Push: local created/updated/deleted
  Sync->>Photos: backfill without failing clinical sync
```

Triggers:

- Startup sync after session validation (`useStartupSync`).
- Periodic sync every 5 minutes while authenticated, plus resume when the interval has elapsed (`periodicSync`).
- Connectivity restore (`connectivitySync`).
- Debounced sync 2.5 seconds after local writes (`requestSync`).
- Manual sync from settings.

Clinical pull pages 200 patients at a time, keeps the first page timestamp, and merges table changes. Profile photos are stripped from clinical pages and fetched separately with a time budget.

Conflict handling: HTTP 409 retries the cycle once. Transient statuses 0, 408, 429, 502, 503, and 504 also retry once. The code comments state that conflict must not call `unsafeResetDatabase`.

`assertClinicSyncBinding` refuses sync when the target clinic, active session, access-token clinic claim, or registry identity disagree. Foreground sync requires the active clinic.

Sync metadata lives in Watermelon last-pulled state, the clinic registry (`lastSuccessfulSyncAt`, applied scope), and `syncStatusStore` for the active clinic. Photo cursors use Watermelon local storage.

Wi-Fi-only sync is a user preference. Cellular blocking throws `ApiError` 422 with an English message.

WatermelonDB protocol compatibility, table names, schema version 7, and payload field names are protected (EP-012, CL-005, CL-006).

## 15. Local database and persistence assessment

### 15.1 Architecture

`ClinicDatabaseManager` owns per-customer WatermelonDB instances. Database files are named `clinic_{canonicalCustomerId}`. The legacy name `watermelon` remains for upgrade from the pre-multi-clinic file. Native opens use SQLCipher through `SqlcipherAdapter` and `SqliteCipherDispatcher`. Web uses the unencrypted SQLite adapter.

Schema version is 7. Tables: `appointment_types`, `locations`, `provider_working_hours`, `patients`, `appointments`, `services`, `payments`, `recalls`. Models live in `database/models` and use default exports, matching Watermelon conventions.

Migrations are in `migrations.ts` from version 2 through 7, including unsafe SQL for dropped columns. `MIGRATIONS_ENABLED_AT_VERSION` is 1. Schema, migrations, table names, and column names are protected.

Relationships are declared on models. Patient has many appointments, services, payments, and recalls. Appointment belongs to patient, type, and location.

There is no repository layer. Hooks and helpers query collections directly. `useObservedQuery` standardizes observation, mapping, and stale-result guards.

Writes use `database.write` and `batch` / `prepareMarkAsDeleted` for patient deletion. Local performance indexes are created with `unsafeExecute` after open and do not change schema version.

### 15.2 Tenant handling, lifecycle, and recovery

Each clinic has its own file and registry row. Warm clinics are retained with an LRU budget: default 3, or 2 on low-memory devices. `warmLruDemote` defaults to false.

Open databases are released on sign-out and wiped through `clearApplicationData`. Pending SQLite deletes are flushed on launch. Plaintext files are exported into SQLCipher on upgrade; failed export does not open the file. Migration leftovers can be recovered by `recoverClinicSqliteMigration`.

The SQLCipher key is one device key in SecureStore. Removing one clinic does not delete the key. Full wipe does.

Clinic registry state is stored through the secure-storage helper under `clinic.registry.v1`.

Protected persistence boundaries: schema, migrations, model table names, database file names, registry shape, and SQLCipher key identity.

## 16. Security, native integration and cross-cutting concerns

### 16.1 Authentication and session

Pairing scans a QR payload, creates or reuses a device id, and stores clinic binding. Login requires a paired customer id and sends device id with credentials. Access tokens stay in memory. Refresh tokens are stored per clinic in SecureStore with device-only accessibility. Session restore can use biometrics when enabled.

Logout is crash-resilient through a pending marker. Clinic switch and clinic removal live in `session/`. App lock is a local biometric or device-passcode gate and does not clear the refresh token.

RBAC helpers in `security/rbac` are presentation-only. Server membership remains the authorization source.

Tenant scoping on the client is the active `customerId`, per-clinic database files, and sync binding checks. Canonical customer ids are lowercase GUIDs.

### 16.2 Security observations recorded, not resolved

- npm audit advisories (ISSUE-032).
- Android `RECORD_AUDIO` is declared; source search found no microphone usage (ISSUE-035). Camera permission is used by QR pairing.
- `__DEV__` HTTP logs include request and response bodies after redacting a fixed key set. Patient fields are not in that set (ISSUE-042).
- Preference and registry values use SecureStore, which protects them at rest but couples non-secret settings to the secret store (ISSUE-043).
- Non-native platforms fall back to `sessionStorage` for the secure-storage helper (ISSUE-044). Production secrets are documented as native-only.
- `NSAllowsLocalNetworking` is enabled in checked-in `app.json` and stripped for release EAS profiles by plugin.
- Hardcoded English `ApiError` messages can surface through login error display when the thrown message is shown (ISSUE-034).
- `DEMO_CUSTOMER_ID` is a committed identifier with no current caller.

No credentials, tokens, or patient records are included in this assessment.

### 16.3 Native integration

`modules/clinic-file-protection` exposes `excludeFromBackup`. iOS applies backup exclusion and file protection. Android implements the function as a no-op because backup exclusion is handled by manifest rules. The module `src/index.ts` currently exports an empty module; callers use `requireNativeModule("ClinicFileProtection")`.

Platform differences: native tabs on iOS/Android, a web tab implementation, SQLCipher on native only, and file protection on iOS only. These are intentional platform boundaries.

Permissions, native module names, and plugin behavior are protected compatibility boundaries.

### 16.4 Localization and cross-cutting utilities

Translations are split by locale and namespace: `common`, `auth`, `navigation`, `settings`, `schedule`, `patients`, `payments`, `recalls`, `sync`, `errors`, `validation`, `a11y`. Keys are checked for `fr`/`ar` coverage against `en`. Arabic enables RTL through `I18nManager`.

User-facing UI strings are generally translated. Remaining hardcoded English appears in internal errors, a Wi-Fi-only sync message, deprecated validation messages, and a clinic-removal fallback.

Dates use dayjs and `Intl`. Clock format follows the schedule preference. Currency formatting prefixes a symbol and defaults to `$` when none is provided.

Logging is `console` based, with prefixes such as `[api]`, `[ClinicSync]`, and `[ClinicDatabase]`. There is no remote diagnostics client in the assessed source.

Environment inputs include `EXPO_PUBLIC_API_URL` and `EXPO_PUBLIC_FLAG_*` multi-clinic flags.

## 17. Tests, engineering tooling and agent instructions

### 17.1 Tests

There is no Jest or React Native Testing Library setup. Tests are Node assertion scripts run by `tsx`. The hardening runner lists 29 files. Six additional `*.test.ts` files exist and passed when run individually. `scripts/test-quick-add-parser.ts` is a manual script and currently fails under `tsx` because it loads React Native.

Coverage is strongest for auth helpers, SQLCipher format checks, clinic registry/LRU policy, sync retry/pull merging, and a few schedule layout helpers. UI components have no automated rendering tests.

### 17.2 Tooling

- ESLint uses `eslint-config-expo` flat config and ignores `dist/*`.
- TypeScript extends `expo/tsconfig.base`.
- Babel uses `babel-preset-expo` with NativeWind JSX source and the NativeWind Babel preset. Decorator support is present through Watermelon usage; `@babel/plugin-proposal-decorators` is a declared dev dependency.
- Metro uses Expo defaults plus NativeWind, with `global.css` as input.
- No `.prettierrc` or EditorConfig was found.
- VS Code settings request explicit organize-imports and sort-members on save.
- `tokens:css` generates color CSS. `prestart` runs that generator.

### 17.3 Agent instructions and documentation

| File | Current role | Assessment |
| --- | --- | --- |
| `mobile-app/AGENTS.md` | Requires Expo SDK 57 versioned docs before writing code | Keep. It is the Expo-specific constraint. |
| `mobile-app/CLAUDE.md` | `@AGENTS.md` | Keep as a pointer. |
| `mobile-app/CURSOR.md` | Naming and placement conventions | Closest existing frontend convention source. Not yet approved as repository standards. |
| `mobile-app/README.md` | Expo starter instructions, including `reset-project` | Does not describe the clinic application. |
| `src/security/MODULE.md` | Security layout, token policy, transport, SQLCipher | Useful module documentation. Some implementation files live in `helpers/auth` and `session/` while the module describes `security/` as the canonical surface. |
| Root `AGENTS.md` | Repository-wide agent rules | Frontend instructions should extend this, not duplicate it. |

Frontend-specific instructions should later add only mobile conventions: Expo SDK 57 docs requirement, route thinness, folder placement from the actual tree, protected navigation/persistence/native boundaries, and the existing verification commands. They should not restate EP-001–EP-020.

## 18. Consolidated findings

| ID | Category | Module | Location | Description | Evidence | Impact | Principles | Confidence | Disposition |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| FE-001 | Documentation discrepancy | Tooling / CI | `package.json`; `.github/workflows/mobile-app.yml` | CI expects `engines`, `typecheck`, and `lint:ci`; those declarations are missing | `npm run typecheck` and `npm run lint:ci` fail as missing scripts | CI cannot run the documented mobile verification sequence | EP-017, EP-019 | Confirmed | Defer to future remediation; changing CI or scripts can alter build acceptance |
| FE-002 | Test gap | Lint baseline | `eslint-baseline.json`; `scripts/check-lint-baseline.mjs` | Current lint output does not match the tracked baseline | Two added diagnostics; 134 errors, 72 warnings, 6 suppressed | Cleanup verification cannot treat lint:ci as currently green | EP-017 | Confirmed | Defer to future remediation |
| FE-003 | Security concern | Dependencies | `package-lock.json` | npm audit reports 37 advisories, including critical and high | Section 6 | Known dependency risk; upgrades are out of cleanup scope | EP-013 | Confirmed | Defer to future remediation |
| FE-004 | Bug | UI | `src/components/ui/ThemedText.tsx` `ThemedText` | Lint reports `useNativeColors` called after an early return on the input path | Baseline comparison added `react-hooks/rules-of-hooks` | Conditional hook order can break input rendering | EP-014, EP-017 | Confirmed | Defer to future remediation |
| FE-005 | Technical debt | Localization | `constants/patientForm.ts`; `useRemoveClinicMutation.ts`; `synchronize.ts` | Some user-visible or fallback strings remain English | `PATIENT_FORM_VALIDATION_MESSAGES`; `"Unable to remove this clinic from the device."`; `SYNC_WIFI_ONLY_MESSAGE` | Locale switching may leave English fallbacks | EP-003 | Confirmed | Defer to future remediation; copy changes alter user-facing behavior |
| FE-006 | Security concern | Native config | `app.json` Android permissions | `RECORD_AUDIO` is declared; no source usage was found | Permission list versus source search | Unused permission remains on the native compatibility boundary | EP-013 | Suspected | Requires further investigation |
| FE-007 | Test gap | Tests | `scripts/run-hardening-tests.mts` | Six passing unit tests are omitted from the CI hardening list | File list versus `*.test.ts` inventory | CI does not execute the full local unit-test set | EP-017 | Confirmed | Defer; adding tests to CI changes the verification contract |
| FE-008 | Architectural boundary | Session / API / database | `api/functions/auth.ts`; `database/synchronize.ts`; `helpers/api/httpClientInterceptors.ts` | Auth, HTTP, session, stores, and database call across layers | Import graph in section 5 | Boundaries are real but currently cyclic around session refresh | EP-009 | Confirmed | Requires architectural decision |
| FE-009 | Structural inconsistency | UI barrels | `components/ui/index.ts`; `InlineSelect.tsx` | A shared component imports the barrel that exports it | Cycle detection | Barrel cycles make import ownership harder to follow | EP-009 | Confirmed | Include in structural cleanup |
| FE-010 | Structural inconsistency | Feature barrels | `addAppointment/index.ts`; `patients/index.ts` | Add-appointment and add-patient barrels participate in a cycle | Cycle detection | Feature entry points are harder to reason about | EP-007, EP-009 | Confirmed | Include in structural cleanup if import paths can change without behavior change |
| FE-011 | Structural inconsistency | Schedule helpers | `scheduleEvents.ts`; `useMonthAppointmentsCache.ts` | A helper imports types from a hook module, and the hook imports the helper | Cycle detection | Type ownership is inverted | EP-006, EP-009 | Confirmed | Include in structural cleanup |
| FE-012 | Potential dead code | Patient form | `FormFieldSection.tsx`; `FormSectionErrorTrigger.tsx` | Deprecated aliases remain and have no current importers | Search of `src` | Leftover files add noise | EP-005 | Confirmed | Include in structural cleanup after confirming no tooling use |
| FE-013 | Potential dead code | Constants | `constants/auth.ts` `DEMO_CUSTOMER_ID`; `PATIENT_FORM_VALIDATION_MESSAGES` | Declared and unused outside their own export path | Repository search | Unused surface remains | EP-005 | Confirmed | Requires further investigation before removal |
| FE-014 | Potential dead code | API helpers | `helpers/api/httpClient.ts` | Deprecated interceptor re-export has no importers | Import search | Leftover compatibility alias | EP-005 | Confirmed | Include in structural cleanup after confirming no external import |
| FE-015 | Structural inconsistency | Imports | `helpers/auth/sessionUser.ts`; `pairPayload.ts`; auth tests | Some modules use relative type imports while `@/` is dominant | Import search | Mixed import style | EP-003 | Confirmed | Include in structural cleanup |
| FE-016 | Structural inconsistency | Navigation | `(tabs)/patients.tsx`; `payments.tsx`; `recalls.tsx` | Three tab routes repeat the same screen wrapper | Route source | Duplicated route chrome | EP-004 | Confirmed | Include in structural cleanup only if wrapper extraction preserves layout |
| FE-017 | Structural inconsistency | Routes | `index.tsx`; `qr-scanner.tsx`; `login.tsx` | Auth routes contain flow logic, unlike thin detail routes | Route source | Route files mix navigation and orchestration | EP-006 | Confirmed | Intentional difference; retain unless a later decision extracts flows |
| FE-018 | Naming inconsistency | Schedule | `app/(tabs)/schedule/index.tsx`; `components/schedule/ScheduleScreen.tsx` | Route function and layout wrapper share the name `ScheduleScreen` | Symbol names | Search and ownership are less clear | EP-002 | Confirmed | Include in structural cleanup; do not change the route path |
| FE-019 | Documentation discrepancy | README | `mobile-app/README.md` | Starter Expo README does not describe the clinic app; `reset-project` points at a missing script | README text; `scripts/reset-project.js` is absent | Contributors can follow template instructions | EP-019 | Confirmed | Include in structural cleanup for documentation only |
| FE-020 | Documentation discrepancy | Agent instructions | `AGENTS.md`; `CURSOR.md`; `CLAUDE.md` | Mobile instructions do not yet extend repository governance or describe architecture | File contents | Agents lack approved frontend standards | EP-019 | Confirmed | Include in structural cleanup after standards approval |
| FE-021 | Documentation discrepancy | Security module | `src/security/MODULE.md` | Describes `security/` as canonical while device id, session refresh, and clinic switch implementations live in helpers/session | MODULE.md versus file locations | Ownership documentation is incomplete | EP-019 | Confirmed | Include in structural cleanup |
| FE-022 | Coding convention inconsistency | UI imports | `components/ui/*`; feature screens | Shared UI internals mix barrel imports and direct sibling imports | Import search | Equivalent imports are harder to scan | EP-003 | Confirmed | Include in structural cleanup |
| FE-023 | Structural inconsistency | Session surface | `security/index.ts`; `session/switchClinic.ts`; `security/clinicSwitch/switchClinic.ts` | Public security API re-exports session orchestrators | Re-export files | Callers can import the same operation from multiple surfaces | EP-003, EP-007 | Confirmed | Intentional difference; retain unless a later decision unifies import paths |
| FE-024 | Technical debt | HTTP | `api/httpClient.ts` | Requests are not cancelled on unmount or clinic switch | No `AbortController` usage | In-flight requests can complete after navigation or switch | EP-015 | Confirmed | Defer to future remediation |
| FE-025 | Technical debt | Sync | `requestSync.ts`; `periodicSync.ts`; `connectivitySync.ts` | Background sync failures are caught and ignored | Empty catch comments | Failures rely on the next trigger; diagnostics are limited | EP-015, EP-016 | Confirmed | Defer to future remediation |
| FE-026 | Security concern | Logging | `api/httpClient.ts` `logBody` | Development logs include bodies after redacting a limited key set | Redaction list | Clinical fields can appear in development logs | EP-013, EP-016 | Confirmed | Defer to future remediation |
| FE-027 | Technical debt | Persistence | Preference stores; `ClinicRegistry.ts` | Non-secret persisted state uses the SecureStore helper | Store persistence adapters | Couples settings storage to the secret store | EP-011 | Confirmed | Intentional difference; retain pending security review |
| FE-028 | Technical debt | Platform | `security/vault/secureStorage.ts` | Non-native platforms use `sessionStorage` | `isNativeSecureStorageAvailable` | Web fallback is weaker than native SecureStore | EP-013 | Confirmed | Intentional difference; retain for native-only production secrets |
| FE-029 | Test gap | Tooling | `scripts/test-quick-add-parser.ts` | Manual parser script fails under `tsx` because it loads React Native | Command output in section 6 | Parser checks are not part of the automated baseline | EP-017 | Confirmed | Defer to future remediation |
| FE-030 | Technical debt | Web target | `app.json` web config; `MonthPager.tsx` | Web export fails on native pager-view | Export log | Web is configured but not currently bundleable | EP-017 | Confirmed | Requires further investigation; web support may be unintentional |
| FE-031 | Structural inconsistency | File size | `parseQuickAddAppointment.ts`; `useAddPatientForm.ts`; `index.tsx` | Several modules concentrate parsing, form writes, or startup orchestration | Line counts in section 7 inventory | Later maintenance is harder; extraction must preserve behavior | EP-006, EP-007 | Confirmed | Requires architectural decision before extraction |
| FE-032 | Coding convention inconsistency | Formatting | Project root | No Prettier or EditorConfig file exists | File inventory | Formatting is conventional rather than enforced | EP-003 | Confirmed | Requires architectural decision before adding tooling |
| FE-033 | Documentation discrepancy | License | `LICENSE` | Starter Expo MIT license remains | File contents | Project licensing metadata is template residue | EP-019 | Confirmed | Requires further investigation |
| FE-034 | Structural inconsistency | Models | `database/models/ProviderWorkingHours.ts` | Uses `@text` for numeric-like hour fields while other models use `@field` for strings | Model source | Local mapping difference; schema types remain the contract | EP-003 | Confirmed | Intentional difference; retain unless model mapping is later standardized |
| FE-035 | Test gap | Typecheck | `tsconfig.json` | Test files are excluded from `tsc` | `exclude: ["example", "**/*.test.ts"]` | Test typing is not part of the type-check baseline | EP-017 | Confirmed | Intentional difference; retain unless test typing is later required |
| FE-036 | Technical debt | Validation copy | `constants/patientForm.ts` | Deprecated English country-code message says `Zip is required` | Constant value | Misleading leftover copy if any caller still reads it | EP-002 | Confirmed | Defer to future remediation |
| FE-037 | Structural inconsistency | Constants barrels | `constants/index.ts`; `constants/api.ts` | `API_BASE_URL` is re-exported from `api.ts`, while `apiBaseUrl.ts` owns resolution | File split | Two nearby modules share API origin responsibility | EP-007 | Confirmed | Intentional difference; retain |
| FE-038 | Performance concern | Database indexes | `performanceIndexes.ts` | Index creation failure is logged and ignored | Catch in `ensurePerformanceIndexes` | Queries can run without the composite indexes | EP-015 | Confirmed | Defer to future remediation |
| FE-039 | Naming inconsistency | Handlers | UI components | Event handlers mix `handle*` and `on*` | Component source | Minor naming inconsistency | EP-003 | Confirmed | Include in structural cleanup only for new alignment; do not rename props that are public to callers without review |
| FE-040 | Documentation discrepancy | CI comments | `.github/workflows/mobile-app.yml` | Workflow comments describe `lint:ci` and engine pins that the package does not declare | Workflow versus `package.json` | Operators may assume CI scripts exist | EP-019 | Confirmed | Defer with FE-001 |

## 19. Structural cleanup recommendations

Recommendations are proposals only. They are not authorized implementation work.

| ID | Current problem | Proposed structural direction | Affected | Benefit | Effort | Risk | Verification | Depends on | Approval |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| REC-001 | Starter README and missing reset script | Replace template README with current setup and verification commands; do not restore the destructive reset script unless asked | `README.md`, `package.json` | Accurate onboarding | Small | Low | Documentation review | FE-019 | No, if text-only |
| REC-002 | Agent instruction drift | After standards approval, extend mobile agent docs with placement, naming, and protected boundaries | `AGENTS.md`, `CURSOR.md` | Consistent agent behavior | Small | Low | Documentation review | Standards approval | Yes |
| REC-003 | Deprecated unused aliases | Remove confirmed-unused deprecated re-exports | Patient form aliases, `helpers/api/httpClient.ts` | Less noise | Small | Low | Typecheck, lint baseline, tests, search | Unused-code proof | Yes, because removal must prove lack of use |
| REC-004 | Relative imports in auth helpers | Convert remaining relative type imports to `@/` | `helpers/auth` | Consistent imports | Small | Low | Typecheck, tests | Import-style decision | No, if paths stay equivalent |
| REC-005 | UI barrel cycle | Import sibling UI modules directly inside `components/ui` | `InlineSelect.tsx` and similar | Clearer ownership | Small | Low | Typecheck, lint baseline, Android export | FE-009 | No, if public exports stay the same |
| REC-006 | Feature barrel cycle | Import concrete sheet modules instead of feature barrels where cycles exist | Add-appointment / add-patient | Fewer cycles | Medium | Medium | Typecheck, tests, Android export | FE-010 | Yes, if public barrel exports change |
| REC-007 | Helper/hook type cycle | Move shared month-cache types to `types/schedule` or the helper module | Schedule cache types | Clearer type ownership | Small | Low | Typecheck, schedule tests | FE-011 | No, if type names stay internal |
| REC-008 | Repeated tab wrappers | Leave layout as-is unless extraction is proven equivalent | Tab routes | Less duplication | Small | Medium | Visual comparison, Android export | FE-016 | Yes, because layout is observable |
| REC-009 | Route/screen name collision | Rename the layout wrapper symbol only | `ScheduleScreen.tsx` | Clearer names | Small | Low | Typecheck, search | Naming decision | Yes |
| REC-010 | Security module documentation | Align MODULE.md with current file locations without moving runtime modules | `security/MODULE.md` | Accurate ownership notes | Small | Low | Documentation review | FE-021 | No, if text-only |
| REC-011 | Large hook/helper files | Extract only with proven behavior equivalence; otherwise leave in place | Patient form, quick-add parser, startup route | Maintainability | Large | High | Hardening tests, manual form/startup checks | FE-031 decision | Yes |
| REC-012 | Missing format tooling | Do not add Prettier during cleanup unless maintainers approve a tooling change | Project root | Consistent formatting later | Small | Medium | Format diff review | FE-032 | Yes |
| REC-013 | CI script gap | Restore or realign CI scripts only in an authorized tooling task | `package.json`, workflow | Restores documented verification | Small | Medium | CI-equivalent local commands | FE-001 | Yes |
| REC-014 | Unused constants | Remove only after unused-code proof | `DEMO_CUSTOMER_ID`, deprecated validation messages | Less unused surface | Small | Low | Search, typecheck, tests | FE-013 | Yes |

Priority order: REC-001, REC-010, REC-004, REC-005, REC-007, REC-009, REC-003, REC-014, REC-006, REC-002, REC-008, REC-013, REC-012, REC-011.

## 20. Engineering standards candidates

These are candidates for a future frontend standards document. They are not approved standards.

| Topic | Competing conventions | Examples | Recommended candidate | Justification | Principles | Compatibility | Behavior-preserving |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Folder case | camelCase feature folders | `patientDetails`, `monthView` | Keep camelCase folders | Matches `CURSOR.md` and the tree | EP-003 | None | Yes |
| Component files | PascalCase named exports | `PatientCard.tsx` | Keep PascalCase named component exports | Dominant | EP-003 | None | Yes |
| Route files | Default exports required by Expo Router | `src/app/**` | Keep default exports on routes, models, schema, and migrations | Framework requirement | EP-012 | High if changed | Yes if unchanged |
| Hooks placement | Domain folders under `hooks/` | `hooks/patients` | Keep domain hook folders | Already consistent | EP-003 | None | Yes |
| Helpers placement | Domain folders under `helpers/` | `helpers/schedule/calendar` | Keep `helpers/`; do not add `utils/` | Matches current tree and `CURSOR.md` | EP-003 | None | Yes |
| Imports | `@/` versus relative | Most files versus a few auth helpers | Prefer `@/` except local sibling imports | Dominant | EP-003 | None | Yes |
| Types | `type` versus `interface` | Almost all modules use `type` | Prefer `type` aliases | Dominant | EP-003 | None | Yes |
| State | Zustand, React Query, Watermelon observers, local state | Stores versus query hooks versus observers | Keep the current split by responsibility | Existing libraries should not be replaced for preference | EP-020 | Runtime behavior | Yes if unchanged |
| Styling | NativeWind classes versus StyleSheet | Most UI versus a few layout files | Prefer NativeWind and tokens; keep StyleSheet where native style objects are required | Dominant | EP-003 | Visual behavior | Yes if unchanged |
| Shared UI | `components/ui` plus `list`/`search` | Design-system primitives | Keep shared UI in those folders | Existing ownership | EP-007 | None | Yes |
| Routes | Thin detail routes versus thicker auth routes | `[id].tsx` versus `index.tsx` | Keep thin detail/search routes; treat auth/startup routes as flow owners until a later decision | Avoids risky extraction | EP-006, EP-018 | Navigation contracts | Yes if unchanged |
| API paths and payloads | Central constants and mappers | `constants/auth.ts`, `helpers/sync/sync.ts` | Preserve paths and serialized names exactly | Clients and server depend on them | EP-012 | High if changed | Yes if unchanged |
| Database | Schema, migrations, model tables | `schema.ts`, `migrations.ts` | Leave schema and migrations unchanged | Persistence compatibility | EP-012, CL-006 | High if changed | Yes if unchanged |
| Localization | Namespace JSON files | `i18n/resources/{en,fr,ar}` | Keep namespace files and `i18n:check` | Already consistent | EP-003 | User-facing copy | Yes if unchanged |
| Tests | Colocated assertion scripts | `*.test.ts` | Keep colocated tests; document the hardening list as the CI subset | Existing tooling | EP-017 | CI contract | Yes if unchanged |
| Verification | Missing CI scripts versus existing commands | `tsc`, hardening tests, lint baseline | Document the actual commands until CI scripts are restored by approval | Current package scripts differ from CI | EP-017 | CI acceptance | Yes if unchanged |

## 21. Decisions requiring maintainer approval

1. Whether frontend standards should adopt the current technical-layer layout as the approved structure.
2. Whether unused deprecated files and constants may be removed after a usage proof.
3. Whether CI `typecheck`, `lint:ci`, and `engines` should be restored to match the workflow.
4. Whether the lint baseline may be refreshed after review of the two added diagnostics.
5. Whether auth and startup route logic may later move out of `src/app`.
6. Whether tab-route wrapper extraction is allowed, given layout observability.
7. Whether large form and parser modules may be split during cleanup.
8. Whether Prettier or EditorConfig should be introduced.
9. Whether web is a supported target, given the current export failure.
10. Whether unused `RECORD_AUDIO` permission may later be removed.
11. Whether npm audit findings should be remediated in a separate dependency task.
12. Whether SecureStore persistence of preferences is the intended long-term storage choice.
13. Whether `LICENSE` should remain the Expo starter license text.

## 22. Recommended cleanup execution sequence

1. Approve frontend standards candidates that affect file moves, imports, and naming.
2. Record the current baseline, including missing CI scripts, lint-baseline drift, audit results, and the Android export success.
3. Apply documentation-only corrections to README, security module notes, and later agent instructions.
4. Align `@/` imports in the few remaining relative-import files.
5. Break UI barrel cycles by using direct sibling imports inside `components/ui`.
6. Move shared schedule cache types to remove the helper/hook cycle.
7. Remove confirmed-unused deprecated aliases only after unused-code proof.
8. Stop and request approval before route extraction, wrapper consolidation, large-file splits, CI script changes, or tooling additions.
9. Re-run `npx tsc --noEmit`, `npm run test:hardening`, `npm run i18n:check`, the lint baseline command, and the Android export after each batch. Compare with this baseline.
10. Leave defects, dependency upgrades, schema, migrations, navigation contracts, and visual behavior unchanged.

## 23. Assessment limitations and unverified areas

- Runtime behavior was not exercised on a device, emulator, or Expo Go session.
- Native Android and iOS compilation was not run. A local `android/` directory exists and is gitignored.
- EAS build, submit, and update flows were not executed.
- iOS export was not run. Android JavaScript export succeeded; web export failed.
- `.env.local` exists and was not read.
- Circular-dependency detection used static `from "..."` imports and does not model `require()` or dynamic `import()`.
- Accessibility was sampled through prop usage, not audited on a device.
- Hardcoded-string detection was sampled; some user-facing literals may remain.
- Query-by-query tenant isolation was sampled through clinic file naming and sync binding, not exhaustively proven for every query.
- Coverage percentages were not measured.
- `backend-api` and `sync-service` were not assessed as projects.
- Concurrent edits to `docs/maintenance/known-issues.md` were checked immediately before the register update. Existing backend and sync-service entries were preserved.

## 24. Conclusion

The mobile application is organized well enough to support controlled structural cleanup. The implemented architecture should be treated as the baseline: Expo Router entries, feature UI folders, domain hooks and helpers, Zustand session and preference state, React Query for auth/session requests, WatermelonDB for clinic data, and a dedicated security and SQLCipher persistence surface. Standardization should capture the dominant existing patterns and leave compatibility boundaries, dependencies, and known defects unchanged until maintainers approve standards and any separate remediation work.
