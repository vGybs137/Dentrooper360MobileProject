# Dentrooper 360

Mobile clinic application for Android and iOS. A provider signs in on a paired device. Each clinic keeps its own WatermelonDB database on the device, and the app synchronizes that clinic's data with the API.

Android and iOS are the production targets. Existing web code and configuration are retained. Web is not a production target, and web export currently fails because `react-native-pager-view` imports native-only `react-native/Libraries/Utilities/codegenNativeCommands`.

Recorded toolchain: Node.js 24.22.1, npm 11.19.1, Expo 57.0.15, React Native 0.86.2. `npm run typecheck` runs `tsc --noEmit`. `npm run lint:ci` runs `node scripts/check-lint-baseline.mjs`.

## Setup

From `mobile-app`:

```bash
npm ci
npm start
```

`npm start` generates theme CSS, then starts the Expo development server.

The `reset-project` package script runs `node ./scripts/reset-project.js`. That file is missing. Do not run `npm run reset-project`.

## Verification

FE-B00 baseline, recorded 2026-12-17. Lint and npm audit are expected to fail on existing debt. Android and iOS exports below are JavaScript bundles, not native builds.

| Command | Result |
| --- | --- |
| `npm run typecheck` | Exit 0 |
| `npm run test:hardening` | Exit 0 |
| `npm run i18n:check` | Exit 0 |
| `npm run lint:ci` | Exit 1. ESLint: 134 errors, 72 warnings, 6 suppressed. Pre-existing added groups: `ThemedText` `react-hooks/rules-of-hooks` and `ClinicSessionProvider` `react-hooks/exhaustive-deps`. |
| `npm audit --json` | Exit 1. 38 advisories (2 critical, 15 high, 21 moderate). |
| `npx expo export --platform android --output-dir artifacts/android-export` | Exit 0. JavaScript export, not a native build. |

An iOS JavaScript export (`npx expo export --platform ios --output-dir artifacts/ios-export`) also exited 0. It is not a native iOS build. Web export (`npx expo export --platform web`) exited 1 with the `react-native-pager-view` failure described above.
