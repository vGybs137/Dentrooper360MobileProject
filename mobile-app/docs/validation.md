# Automated validation
Status: implemented in Phase 1. Phase 2 relocated shared foundations and recorded the results in [phase-2-migration-results.md](phase-2-migration-results.md). Uses the existing npm lockfile, TypeScript compiler API, ESLint, and Node.js 24.22.1. No new npm dependencies were added.

| Command | Required behavior |
|---|---|
| `npm run typecheck` | `tsc --noEmit`; fail on errors. Existing `tsconfig.json` strictness is unchanged. Test files remain excluded by the current compiler config. |
| `npm run lint` | Existing `expo lint` plus the project `export *` restriction. Architecture, naming, and responsibility ratchets are not duplicated in ESLint because they require owner maps, module resolution, and the migration baseline. |
| `npm run lint:ci` | Existing ESLint baseline comparator. |
| `npm run check:architecture` | Resolves TypeScript aliases, relative imports, re-exports, literal dynamic imports, `require`, and platform variants. Enforces roots, layer matrix, feature allowlists, public entry points, route infrastructure restrictions, barrel purity, and cycles. |
| `npm run check:naming` | AST and path checks for directory casing, filename/export agreement, hooks, stores, banned generic filenames, interface prefixes, default exports, and `import type`. |
| `npm run check:responsibilities` | Primary runtime export count, barrel purity, wildcard exports, NCLOC / function length / complexity ratchets, and semantic review candidates. |
| `npm run test:validation` | Isolated fixture tests for the validators. |
| `npm run test:hardening` | Existing hardening suite. Hardening test file paths remain under the Phase 1 locations. |
| `npm run i18n:check` | Existing translation key check. Reads `src/localization/resources`. |
| `npm run check:baseline-integrity` | Compares the working architecture and ESLint baselines with Git `HEAD`, allowing reviewed path mappings and resolved-history updates. |
| `npm run check` | Runs typecheck, lint:ci, architecture, naming, responsibilities, baseline integrity, validator tests, hardening, and i18n. Returns nonzero if any gate fails. |

## Policy and baseline

- `architecture-policy.json` defines approved roots, legacy migration roots, dependency allowlists, public entry points, framework exceptions, and approved name exceptions.
- `architecture-owner-map.json` maps current Phase 0 paths to target owners while legacy roots remain.
- `architecture-baseline.json` records individual fingerprints (`rule|normalizedPath|targetOrSymbol`) and metric ceilings from commit `239e4bac79959ff7fdc9e994d94e4faabe65211f`.
- New violations fail. Metric growth fails. Resolved baseline entries fail until they are removed. Reintroduced resolved fingerprints fail.
- Path mappings record Phase 2 relocations for tokens, theme, design-system components, localization, and shared utilities.
- Do not regenerate or expand the baseline to accept new violations.
- Security and data-integrity failures are not accepted through this baseline.

### Validator alignment (Phase 7)

The maintainer approved these interpretations of the existing [file responsibility](file-responsibilities.md) and [naming](naming-conventions.md) rules. `test:validation` covers each one.

- A `fooStore.ts` file that exports `useFooStore` may also export its selector hooks and actions. It counts as one primary export, and its selector hooks do not raise `RESP-MULTI-HOOK` or `NAME-HOOK-FILE`.
- A file named `*Context` or `*Provider` may export the component named after the file plus exactly one accessor hook.
- UPPER_SNAKE_CASE exports are values, not components.
- A `name.constants.ts` file that exports only UPPER_SNAKE_CASE values counts as one primary export. In `name.constants.ts` and `name.types.ts`, naming checks apply to `name`.

`RESP-NCLOC-HARD` (over 400 lines) and `RESP-NCLOC-WARN` (251–400 lines) have different fingerprints. A file under the hard limit that shrinks into the warning band is reported as a new finding, so size reductions only pass when the file reaches 250 lines or fewer (`ISSUE-057`).

Feature allowlists follow `docs/architecture.md`. Unapproved Phase 0 cross-feature edges are baseline violations, not policy permissions. The directed core graph from Phase 0 decision D2 is not adopted until a maintainer approves it.

## CI and branch protection

`.github/workflows/mobile-app.yml` runs from `mobile-app/` with `npm ci --engine-strict` and executes the Phase 1 gates, including baseline integrity. Maintainers should configure the GitHub required status check to the mobile-app workflow job. Branch protection has not been verified as enabled.

## Manual review

Automated checks cannot prove semantic naming quality, file cohesion, or runtime security behavior. Those remain mandatory code-review requirements.

## Manual native smoke checklist

Use development builds on iOS and Android before closing later migration phases that move runtime code:

1. Cold start, pairing, login, biometric lock, logout, and offline entry.
2. Clinic switch, pending removal, encrypted database open, and cross-clinic isolation.
3. Schedule, patients, payments, recalls, settings, and RTL locales.
4. Web rendering only if web support is separately authorized. Web export currently fails (`ISSUE-038`).
