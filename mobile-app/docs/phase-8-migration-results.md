# Phase 8 Migration Results — Legacy Removal, Permanent Enforcement and Final Architecture Acceptance

- Rollback SHA (start of Phase 8): `35af3f35cb799f6db7e00d3c2ac3afef25a3987d`
- Scope: `mobile-app/` and `.github/workflows/mobile-app.yml` only. `backend-api/`, `sync-service/` and the root `docs/` are unchanged.
- Status: the migration is complete and the validators enforce the architecture permanently.

## Outcome

- All legacy source roots (`components`, `constants`, `helpers`, `hooks`, `stores`, `assets`, and legacy `core` files) are removed. `src/` contains only the seven approved roots: `app`, `bootstrap`, `features`, `core`, `shared`, `design-system`, `localization`.
- Legacy global barrels are removed. Every cross-module import uses a public entry.
- `architecture-policy.json` has `legacyRoots: []` and `legacyGlobalBarrels: []`.
- `architecture-baseline.json` has `violations: []`. It keeps only non-growing metric ceilings.
- `architecture-owner-map.json` is retired (`owners: {}`).
- `eslint-baseline.json` has no unsuppressed diagnostics. It tracks the four `eslint-disable` suppression groups.
- Brand SVGs moved to `assets/brand/`. Obsolete scripts (`reset-project`, `test-quick-add-parser`) are removed.

## Headline metrics

- Violations: 1993 at Phase 0 (ARCH 1488, NAME 63, RESP 442), 943 at Phase 7, 0 at Phase 8.
- Non-growing metric ceilings (function length, complexity, NCLOC warning): 215 at Phase 0, 176 now.
- Source files in the seven roots: 975 (app 24, bootstrap 48, core 290, design-system 83, features 481, localization 22, shared 27).
- Features: authentication 17, onboarding 10, clinics 8, appointments 290, patients 92, payments 8, recalls 21, settings 35.
- Core: api 19, database 92, security 64, session 67, sync 48.

## Permanent exceptions

- 44 maintainer-approved code/naming exception records, all with an exact path, `symbol` (or `allowedTypeOnlyEdges`), `removalCondition`, `reassessmentTrigger` and a normalized-LF `contentSha256` lock:
  - 7 `ARCH-CYCLE` exact-edge type-only WatermelonDB model relations
  - 13 `RESP-MULTI-EXPORT`
  - 22 `RESP-SEMANTIC-REVIEW`
  - 1 `NAME-EXPORT-AGREEMENT`
  - 1 `NAME-GENERIC-TOKEN`
- 9 framework exceptions (Expo Router and platform conventions).
- Editing an exempted file invalidates its hash, and `loadPolicy` fails until a maintainer reassesses the record.

## Decisions taken

- Dependency inversion at bootstrap (`bindCoreServices`, `bindFeatureServices`) replaces cross-layer imports from `core` to features.
- The settings to authentication edge is rejected. The shared contract moved to `core/session`.
- Responsibility exceptions were limited to cohesive records the maintainer approved individually.
- A shared `useLatestRef` hook satisfies the `react-hooks/refs` lint rules.

## Validator and tooling changes

- Baseline reconciliation follows multi-hop path mappings (with a cycle guard) and matches line-shifted anonymous metrics by nearest line.
- Baseline-integrity compares against git `HEAD`. It rejects active violations, wildcard or legacy accommodations, and any metric ceiling growth.
- The validation test suite has 47 tests covering legacy roots, edge rejection, exact-edge exceptions, filename/export agreement, wildcard exports, hash reassessment locks and baseline reconciliation.
- CI (`.github/workflows/mobile-app.yml`) runs the permanent gates: typecheck, lint with zero errors and warnings, architecture, naming, responsibilities, baseline integrity, validation tests, hardening tests and i18n.

## Verification

- `npm run check` exits 0:
  - typecheck passes
  - `lint:ci` reports 0 errors, 0 warnings, 4 suppressed
  - architecture 0 findings
  - naming 0 findings
  - responsibilities 176 ceilings, 0 regressions
  - baseline-integrity 0 findings
  - `test:validation` 47/47
  - `test:hardening` all suites
  - `i18n:check` passes
- Android and iOS `expo export` JavaScript bundles succeed. The artifacts were deleted afterwards.
- Not run: device or simulator runtime testing, and the native EAS build.

## Preserved invariants

- WatermelonDB schema v7, SQLCipher encryption and the SecureStore key/session epoch invariants are unchanged.
- No public API contract, dependency or deployment configuration changed.

## Archive

Phase 2 to Phase 7 result records are retained as historical migration records, labelled as archived. The canonical rules live in `architecture.md`, `naming-conventions.md`, `file-responsibilities.md`, `state-management.md`, `data-access.md`, `security-boundaries.md` and `validation.md`.
