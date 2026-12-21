# File responsibilities
Status: active permanent policy.

Every implementation file has one primary responsibility and one primary runtime export. Permitted structural patterns enforced by `analyze-responsibilities.mts`:
- Cohesive class with its methods (`1` primary class export).
- Store module `<domain>Store.ts` exporting `use<Domain>Store` together with its tightly coupled selector hooks and store actions.
- Context or provider module `*Context.tsx` / `*Provider.tsx` exporting the named context/provider component plus its single accessor hook.
- Constants module `<domain>.constants.ts` exporting cohesive `UPPER_SNAKE_CASE` policy values only.
- Framework platform adapters and explicit public barrels (`index.ts` containing named/type re-exports only, with zero implementation logic and zero `export *`).

Keep private helpers local only when trivial and inseparable from the primary operation; independently testable algorithms, validators, mappers, queries, and side effects belong in separate named files. Component-local `Props` and small private types/constants may stay colocated; reusable contracts belong in descriptive `<domain>.types.ts` files and shared policy constants in `<domain>.constants.ts`. Never create generic `types.ts`, `constants.ts`, `utils.ts`, or `helpers.ts` dumping grounds. Tests may contain multiple cases and fixtures. Do not create pointless one-line wrappers solely to game a metric.

Enforced review thresholds (`architecture-policy.json` `responsibilities`):
- `250` non-blank, non-comment lines (`RESP-NCLOC-WARN`) warning / semantic-review threshold.
- `400` non-blank, non-comment lines (`RESP-NCLOC-HARD`) hard ceiling for implementation files (`0` files exceed `400` NCLOC).
- `60` NCLOC per function (`RESP-FUNCTION-LENGTH`) review threshold.
- `15` cyclomatic complexity per function (`RESP-COMPLEXITY`) review threshold.

Active structural responsibility violations are permanently retired (`architecture-baseline.json` `violations: []`). Reviewed function length, cyclomatic complexity, and `251–400` NCLOC ceilings are enforced through a non-growing ratchet in `architecture-baseline.json` `metrics`: metric increases fail `check:responsibilities` and `check:baseline-integrity`, while reductions tighten the ceiling when recorded. Individually reviewed single-file `RESP-MULTI-EXPORT` (tightly coupled shared mutable module state or design-token catalogs) and `RESP-SEMANTIC-REVIEW` records in `architecture-policy.json` carry explicit `removalCondition`s, `reassessmentTrigger`s, and `contentSha256` locks so any edit forces maintainer reassessment.

Workflow separation:
- Quick-add example: `quick-add/parseQuickAddAppointment.ts` orchestrates; `extractAppointmentDate.ts`, `extractAppointmentTime.ts`, `matchAppointmentPatient.ts`, `matchAppointmentLocation.ts`, `matchAppointmentType.ts`, and `quickAdd.types.ts` own independent concerns; `availability/findFirstFreeSlotMinutes.ts` owns free-slot search.
- Components render; hooks coordinate presentation and subscriptions; services perform business workflows; repositories/queries persist and observe records. Avoid business logic in JSX, effects, or Expo Router route modules.
