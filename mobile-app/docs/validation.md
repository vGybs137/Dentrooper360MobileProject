# Automated validation
Status: active permanent enforcement (Phase 8 complete). Uses the repository npm lockfile, TypeScript compiler API, ESLint, and Node.js 24.22.1 with zero additional validation dependencies.

| Command | Enforced behavior |
|---|---|
| `npm run typecheck` | Runs `tsc --noEmit` and fails on any compiler error. |
| `npm run lint` | Runs `expo lint` including `no-restricted-syntax` blocking `ExportAllDeclaration` (`export *`). |
| `npm run lint:ci` | Runs `node scripts/check-lint-baseline.mjs`. Fails on **any** ESLint error or warning (`0` active lint debt allowed) and verifies tracked `eslint-disable` suppressions match `eslint-baseline.json`. |
| `npm run check:architecture` | Resolves TypeScript aliases, relative imports, re-exports, literal dynamic imports, `require`, and platform variants. Unresolved internal references fail (`ARCH-UNRESOLVED`); external packages, assets, and platform-specific modules remain permitted. Enforces the 7 approved `src/` roots (`legacyRoots: []`), layer matrix, feature and core allowlists, public entry points, route infrastructure restrictions, barrel purity, and zero unauthorized cycles (including `import type`). |
| `npm run check:naming` | AST and path checks for `kebab-case` directories, PascalCase/camelCase filenames, export agreement, PascalCase class exports requiring matching PascalCase filenames, custom hooks, stores, `.constants.ts`/`.types.ts` stems, banned generic filenames/tokens, `I`-prefixed interfaces, default exports, and `import type`. |
| `npm run check:responsibilities` | Enforces single primary runtime export, barrel purity, no wildcard exports, `<= 400` NCLOC hard ceiling, non-growing NCLOC / function length / cyclomatic complexity ratchets, and semantic cohesion review locks. |
| `npm run check:baseline-integrity` | Compares working `architecture-baseline.json` and `eslint-baseline.json` against `BASELINE_COMPARE_REF` (or `HEAD`), rejecting any active violation addition, metric ceiling increase, resolved-history deletion, or unsuppressed ESLint baseline entry (`forbidUnsuppressed: true`). |
| `npm run audit:ci` | Runs `npm audit --json` and `npm audit --omit=dev --json`, writes raw audit JSON artifacts (`artifacts/npm-audit.json`, `artifacts/npm-audit-prod.json`), enforces execution/report consistency and strict `via`/metadata schema validation across **both** reports, and validates all findings against `npm-audit-exceptions.json` and the actual `package-lock.json` dependency graph. Fails closed on new or production-only advisories, cross-report discrepancies, unapproved/proposed exceptions, obsolete resolved exceptions, future-dated or chronologically invalid review/approval dates, expired `<= 30`-day windows, root or wrapper version drift, unexpected installation paths, transitive-to-direct shifts, new consumers, unreviewed dependency chains, or production exposure changes requiring reassessment of manual bundle/reachability evidence. |
| `npm run test:validation` | Runs isolated fixture and regression tests covering permanent architecture, naming, responsibility, exception-lock, retired-accommodation, unresolved-module, class-filename, baseline-integrity, and npm-audit exception policy rules. |
| `npm run test:hardening` | Runs all `72` hardening and domain unit test suites (SQLCipher header/dispatcher/cache, session lock/vault/logout/refresh, provider session restore/logout, authentication failure classification, request-scoped refresh and retry, registration recovery, biometric unlock, clinic switch credentials, clinic registry/LRU, quick-add parser, calendar characterization including timed-event layout, month/week maps, query predicates, snap, DST, Sunday skip, working hours, create-path validation, appointment schema contracts, synthetic CAL-T-003 fixtures, Watermelon sync isolation, and subscription-probe helpers, recalls, patient age/contact/display). |
| `npm run i18n:check` | Verifies parity and placeholder consistency across `src/localization/resources/{ar,en,fr}`. |
| `npm run check` | Deterministic local verification gate (offline, network-independent): runs `typecheck`, `lint:ci`, `check:architecture`, `check:naming`, `check:responsibilities`, `check:baseline-integrity`, `test:validation`, `test:hardening`, and `i18n:check`. Exits nonzero if any gate fails. |
| `npm run check:ci` | Complete CI acceptance gate: executes all 9 deterministic gates in `npm run check` plus the network-dependent `npm run audit:ci` dependency security gate. Exits nonzero if any deterministic gate or the security audit fails. |

## Policy, ratchets, and permanent exceptions

- **`architecture-policy.json`** is the single machine-readable policy source:
  - `legacyRoots: []` and `legacyGlobalBarrels: []` (`loadPolicy` throws immediately if populated).
  - Exact `layerAllowlist`, `featureAllowlist`, `coreAllowlist`, and `publicEntryPoints`.
  - `frameworkExceptions` for Expo Router route defaults (`src/app/**`) and WatermelonDB model/migration/schema files.
  - `44` maintainer-approved code/naming exception records across `42` files (`7` exact-edge `type-only` WatermelonDB model relation `ARCH-CYCLE` records, `2` `ClinicDatabaseManager` naming records [`NAME-GENERIC-TOKEN` and `NAME-EXPORT-AGREEMENT`], `13` shared-state/token-catalog `RESP-MULTI-EXPORT` records, and `22` single-export `RESP-SEMANTIC-REVIEW` records). Every record requires an exact file path, `symbol` (or `allowedTypeOnlyEdges`), `removalCondition`, `reassessmentTrigger`, and normalized LF `contentSha256` hash. Modifying any exempted file fails `loadPolicy` until reassessed by a maintainer.
- **`architecture-owner-map.json`** is permanently retired (`"owners": {}`; `loadPolicy` rejects any non-empty owner map).
- **`architecture-baseline.json`** has `"violations": []` (`runValidator` fails immediately with `BASELINE-ACTIVE-VIOLATION` if any entry is added). It retains `176` non-growing `metrics` ceilings (`RESP-FUNCTION-LENGTH`, `RESP-COMPLEXITY`, `RESP-NCLOC-WARN`), `pathMappings`, and `1951` `resolved` historical fingerprints so retired violations cannot return silently.
- **`eslint-baseline.json`** contains `0` unsuppressed diagnostics and tracks only the `4` pre-existing `eslint-disable` directives (`useObservedQuery.ts`, `warmClinicPolicy.ts`, `AppointmentSearchScreen.tsx`, `LoginScreen.tsx`).

### Structural validator rules

- A `<domain>Store.ts` file exporting `use<Domain>Store` may export its tightly coupled selector hooks and store actions as a single primary responsibility.
- A `*Context` or `*Provider` file may export the named context/provider component plus its single accessor hook.
- `UPPER_SNAKE_CASE` exports are classified as constant values, not components; a `<domain>.constants.ts` file exporting only `UPPER_SNAKE_CASE` values counts as one primary export.
- In `<domain>.constants.ts` and `<domain>.types.ts`, naming checks validate `<domain>`.
- Security and data-integrity invariants are never eligible for baseline or policy exceptions.

## CI and branch protection

`.github/workflows/mobile-app.yml` runs on pushes and pull requests affecting `mobile-app/**` or the workflow file using Node.js from `mobile-app/.nvmrc` and `npm ci --engine-strict`, executing typecheck, hardening tests, i18n check, architecture/naming/responsibility gates, baseline integrity against PR base SHA, validator tests, zero-debt `lint:ci`, and `npm audit`. Configure GitHub branch protection to require the `Typecheck, test, lint, and audit` status check before merging (repository settings are managed outside source control).

## Manual review and native smoke checklist

Automated gates do not replace semantic code review or on-device native verification. Run native development-build smoke checks on iOS and Android whenever runtime, native, persistence, sync, or security behavior changes:

1. Cold start, QR pairing, password login, biometric login/lock, provider logout followed by login without pairing, logout recovery, provider session expiry, registration recovery after device session expiry, and offline entry.
2. Multi-clinic switch, pending clinic removal, SQLCipher encrypted database open, and cross-clinic isolation.
3. Schedule (month/week/day, quick-add, search), patients, payments, recalls, settings, and Arabic/English/French (including RTL).
4. Web rendering only if separately authorized (web is not a production target; `ISSUE-038` tracks `react-native-pager-view` web export).
