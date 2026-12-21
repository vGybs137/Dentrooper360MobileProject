# Phase 2 migration results

> **Historical migration record (archived after Phase 8 completion).** Active architecture and validation policies live in [architecture.md](architecture.md) and [validation.md](validation.md); paths below reflect the repository state at the close of Phase 2.

Status: shared foundations relocated. Phase 3 results are in [phase-3-migration-results.md](phase-3-migration-results.md).

Phase 2 moved eligible design-system, localization, and domain-independent shared modules into the feature-first roots. Translation keys, token values, routes, persisted keys, and runtime behavior were preserved. Locale preference state remains in `src/stores/localePreferencesStore.ts` because it persists through `secureStorage`. `src/helpers/i18n/navBackChevron.ts` remains in place because it is design-system owned and still depends on the locale store.

## Relocated roots

| Previous location | Current location | Public entry |
|---|---|---|
| `src/tokens/` | `src/design-system/tokens/` | `src/design-system/index.ts` |
| `src/theme/` | `src/design-system/theme/` | `src/design-system/index.ts` |
| Eligible UI primitives, list primitives, SearchBar, icons, accents, motion, and sheet hooks | `src/design-system/components/`, `src/design-system/hooks/`, `src/design-system/icons.ts`, `src/design-system/accents.ts`, `src/design-system/motion.ts` | `src/design-system/index.ts` |
| `src/i18n/`, `src/helpers/i18n/applyRtl.ts`, `src/helpers/i18n/pickLocalizedName.ts`, `src/helpers/ui/display.ts` | `src/localization/` | `src/localization/index.ts` |
| `src/helpers/ui/cn.ts`, `color.ts`, `guid.ts`, `safeAreaInsets.ts`, `searchHighlight.ts` | `src/shared/utils/` | `src/shared/index.ts` |

`scripts/check-i18n-keys.mts` now reads `src/localization/resources`. `scripts/generate-theme-css.mjs` writes `src/design-system/tokens/generated-colors.css`.

## Left in legacy roots

These files were not eligible for this phase:

- `src/components/ui/DetailsHero.tsx`, `EventRail.tsx`, `Snackbar.tsx`
- `src/components/search/EntitySearchScreen.tsx`
- `src/helpers/ui/dayGroups.ts`, `routeParams.ts`, `searchBarLayout.ts`, `timeFormat.ts`
- `src/helpers/i18n/navBackChevron.ts`
- `src/stores/localePreferencesStore.ts`

## Baseline handling

`architecture-baseline.json` path mappings record each relocation. Resolved public-entry and self-barrel findings were moved to resolved history. The baseline was not expanded. `eslint-baseline.json` was not rewritten.

## Verification

Commands were run from `mobile-app/` after the shared-module commit.

| Command | Result |
|---|---|
| `npm run typecheck` | Passed |
| `npm run check:architecture` | Passed: 1036 current / 1036 accepted / 0 new / 0 stale |
| `npm run check:naming` | Passed: 63/63 accepted |
| `npm run check:responsibilities` | Passed: 442/442 accepted |
| `npm run check:baseline-integrity` | Passed against HEAD |
| `npm run test:validation` | Passed: 28/28 |
| `npm run test:hardening` | Passed |
| `npm run i18n:check` | Passed |
| `npm run tokens:css` | Passed; generated CSS was unchanged after restore of line endings |
| `npm run lint:ci` | Failed: `eslint: 134 errors, 70 warnings, 6 suppressed`. Relocated unbaselined diagnostics remain, including design-system paths and `src/shared/utils/safeAreaInsets.ts`. The ESLint baseline was not expanded. |
| Native iOS/Android smoke | Not run. No device was attached. |
| GitHub Actions | Not verified in this workspace. |

`npm run check` still fails while `lint:ci` fails. Phase 3 must not start until a maintainer accepts that remaining lint baseline failure or separately authorizes lint remediation.
