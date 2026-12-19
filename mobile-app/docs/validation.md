# Automated validation specification (not implemented)
Use existing npm lockfile and SDK versions. Inventory existing CI and scripts before changes. Add pinned dev dependencies only with approval; prefer TypeScript compiler API for custom checks, ESLint for syntax/style, dependency graph checker for cycles. Do not use regex alone for imports or declaration counts.

| Proposed command | Required behavior |
|---|---|
| npm run typecheck | tsc --noEmit; fail on errors |
| npm run lint | existing expo lint plus project rules |
| npm run check:architecture | resolve TS aliases, relative imports, re-exports, literal dynamic imports, require and platform variants; enforce root/module matrix, public entry points, feature/core allowlists, route restrictions, cycles |
| npm run check:naming | AST and path checks for casing, filename/export agreement, hooks, banned generic filenames; framework exceptions explicit |
| npm run check:responsibilities | AST primary export count, barrel purity, line/complexity metrics; report semantic review candidates |
| npm run test:hardening | existing hardening suite, update paths |
| npm run i18n:check | existing translation key check, update paths |
| npm run check | run all required gates, fail nonzero on any failure |

Add architecture-policy.json containing allowed roots, directed feature/core edges, explicit exceptions (path, rule, rationale, approver, expiry), and migration baseline. Baseline generated from full graph and reviewed before adoption; fingerprint violation by rule + normalized path + target/symbol; no new violations or metric growth, remove resolved entries; path moves require reviewed baseline mapping. No blanket ignores. At final cutover baseline empty except approved permanent framework exceptions. Check both runtime and type-only dependency edges; nonliteral dynamic imports require review. Validate relative imports escaping module and alias bypasses. Tests for checker: allowed public import, forbidden deep import, relative bypass, re-export bypass, cycle, invalid filename, multi-export, barrel logic, platform suffix, legacy regression, expired exception. CI from mobile-app with npm ci, all gates, PR required status checks; do not claim branch protection configured until verified. Pin test runner instead of unpinned npx --yes tsx after approval. Existing scripts may hardcode old paths; update per migration. Add manual native smoke checklist for iOS/Android and web if supported. Semantic naming/cohesion and security behavior require human review; automated checks cannot prove them. Report command, exit code and failures; never suppress errors to pass.
