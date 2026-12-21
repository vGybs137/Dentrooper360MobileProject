# Dentrooper 360 Mobile

Mobile clinic application for Android and iOS built with Expo SDK 57 and React Native 0.86.2. A provider signs in on a paired clinic device; each clinic maintains its own SQLCipher-encrypted WatermelonDB SQLite database on the device and synchronizes clinical records with the API.

Android and iOS are the production targets. Existing web shims and configuration are retained for local convenience, but web is not a production target (`npx expo export --platform web` is tracked under pre-existing `ISSUE-038` due to `react-native-pager-view` importing native-only `react-native/Libraries/Utilities/codegenNativeCommands`).

Toolchain pins: Node.js `24.22.1` (`.nvmrc`), npm `11.19.1`, Expo `57.0.15`, React Native `0.86.2`.

## Source architecture

`src/` is permanently organized into seven enforced top-level roots (`architecture-policy.json`):

- `src/app/` — Expo Router layouts and thin route entry points only
- `src/bootstrap/` — startup recovery, root provider tree, and cross-layer service bindings
- `src/features/{authentication,onboarding,clinics,appointments,patients,payments,recalls,settings}/` — vertical domain features exposing explicit public `index.ts` APIs
- `src/core/{api,database,security,session,sync}/` — transport, encrypted WatermelonDB/SQLCipher storage, credential vaults/biometrics, session lifecycle, and synchronization engine
- `src/shared/` — domain-neutral, theme-independent hooks, utilities, stores, and contracts
- `src/design-system/` — semantic tokens, theme generation, icons, motion, and reusable UI primitives
- `src/localization/` — `ar`/`en`/`fr` translation catalogs, i18n configuration, RTL handling, and locale preference state

Static brand and image assets live outside `src/` under `assets/brand/` and `assets/images/`. Native modules live in `modules/` and Expo config plugins in `plugins/`.

Authoritative engineering policies:
- [AGENTS.md](AGENTS.md)
- [docs/architecture.md](docs/architecture.md)
- [docs/naming-conventions.md](docs/naming-conventions.md)
- [docs/file-responsibilities.md](docs/file-responsibilities.md)
- [docs/state-management.md](docs/state-management.md)
- [docs/data-access.md](docs/data-access.md)
- [docs/security-boundaries.md](docs/security-boundaries.md) and [src/core/security/MODULE.md](src/core/security/MODULE.md)
- [docs/validation.md](docs/validation.md)

## Setup

From `mobile-app/`:

```bash
npm ci
npm start
```

`npm start` generates theme CSS (`npm run generate:theme`) and launches the Expo development server.

## Verification

Run the complete local verification suite from `mobile-app/`:

```bash
npm run check
```

Individual gates executed by `npm run check`:

| Command | Purpose |
| --- | --- |
| `npm run typecheck` | TypeScript compiler check (`tsc --noEmit`) |
| `npm run lint:ci` | Zero-debt ESLint gate (`0` errors, `0` warnings; verifies tracked `eslint-disable` suppressions in `eslint-baseline.json`) |
| `npm run check:architecture` | Enforces `src/` roots, layer/feature/core dependency matrix, public entry points, barrel purity, route boundaries, and cycles |
| `npm run check:naming` | Enforces directory, filename, symbol, hook, store, contract, and export naming rules |
| `npm run check:responsibilities` | Enforces single primary export, `<= 400` NCLOC hard ceiling, non-growing metric ratchets, and `contentSha256`-locked cohesion reviews |
| `npm run check:baseline-integrity` | Verifies `architecture-baseline.json` and `eslint-baseline.json` against Git `HEAD` / PR base SHA |
| `npm run test:validation` | Runs `47` isolated validator and baseline-integrity fixture tests |
| `npm run test:hardening` | Runs `37` hardening and domain unit test suites |
| `npm run i18n:check` | Verifies translation key and placeholder parity across `ar`, `en`, and `fr` |

Bundle export checks (JavaScript bundle compilation, not native binary builds):

- `npx expo export --platform android --output-dir artifacts/android-export`
- `npx expo export --platform ios --output-dir artifacts/ios-export`

Known deferred repository-level items outside structural enforcement: `npm audit --json` advisories (`ISSUE-032`) and `npx expo export --platform web` (`ISSUE-038`) are tracked in `../docs/maintenance/known-issues.md`.
