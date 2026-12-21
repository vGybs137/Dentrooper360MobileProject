# Phase 6 migration results

> **Historical migration record (archived after Phase 8 completion).** Active architecture and validation policies live in [architecture.md](architecture.md) and [validation.md](validation.md); paths below reflect the repository state at the close of Phase 6.

Status: payments, recalls and settings relocated; uncommitted on top of `b19151f`.

Starting commit: `b19151f8e9c40dc2605e86c7a50d8a8b037c595e` (last Phase 5 commit, the rollback point).

Phase 6 moved payment, recall and settings UI and logic into `src/features/payments/`, `src/features/recalls/` and `src/features/settings/`. Payment totals, currency formatting, recall dates, intervals, due and overdue calculations, ordering, WatermelonDB queries and subscriptions, clinic scoping, preference keys and defaults, route URLs, params, translations, store identities and persisted keys were not changed. No dependency was added.

## Relocated roots

| Previous location | Current location | Public entry |
|---|---|---|
| `src/components/payments/`, `src/hooks/payments/`, `src/helpers/payments/paymentDailyTotals.ts` | `src/features/payments/{screens,components,hooks,utils}` | `src/features/payments/index.ts` |
| `src/helpers/payments/currency.ts` | `src/localization/currency.ts` | `@/localization` |
| `src/components/recalls/`, `src/hooks/recalls/`, `src/helpers/recalls/` | `src/features/recalls/{screens,components,hooks,utils}` | `src/features/recalls/index.ts` |
| `src/components/settings/` | `src/features/settings/{screens,components}` | `src/features/settings/index.ts` |

30 files moved and three legacy barrels (`components/{payments,recalls,settings}/index.ts`) were deleted. Folder file counts: payments 7, recalls 12, settings 13 (including each `index.ts`). The file-level register is the `pathMappings` block of `architecture-baseline.json` (31 Phase 6 entries).

Routes (`(tabs)/payments`, `(tabs)/recalls`, `(tabs)/settings`, `payments/search`, `recalls/search`, `recalls/[id]`) keep their URLs and params and render one public-entry screen each.

## Ownership decisions

- Payments owns the list, search, trend chart, list item, provider-payments hook and daily totals. Currency formatting is owned by localization, because payments and patients both use it and neither may own it without an edge between them.
- Recalls owns the list, search, details, KPIs, display helpers and the two hooks.
- Settings is a composition and presentation boundary. The theme, locale and privacy stores stay in legacy `src/stores` (ISSUE-053); no second store was created.

## Boundary corrections

| Change | Reason |
|---|---|
| `payments` may depend on `patients`; `recalls` may depend on `patients` and `appointments` (policy allowlist) | Payment and recall rows link to patients and the add-appointment handoff. Maintainer-approved. Public entries only. `docs/architecture.md` updated. |
| `currency.ts` moved to `@/localization` (code unchanged) | Avoids a payments to patients and patients to payments cycle. |
| `rememberActiveClinicSession` (new, `src/core/session/`) | The clinic-session workflow was an effect in `SettingsProfileCard`. Settings no longer touches the auth store token or the clinic registry vault. |
| Exports added to `@/core/security` (`persistClinicRefreshToken`), `@/core/session`, `@/features/patients`, `@/features/appointments`, `@/localization` | Consumers use public entries instead of deep imports. |

`rememberActiveClinicSession` reads the refresh token and session epoch before its first `await`, persists the token with that epoch, then remembers the user profile, exactly as the original effect did. Nothing sensitive is logged.

## Responsibility extractions

- `SettingsProfileCard`: the persist-token-and-profile workflow moved to `core/session`. The effect now calls it and invalidates the `clinicRegistry` query. Complexity 40 to 39, function length 454 to 444, ncloc 544 to 517.
- No other function was split. `recallKpis`, `recallDisplay`, `paymentDailyTotals` and `currency` match `HEAD` apart from import specifiers.

## Baseline handling

- `architecture-baseline.json`: 31 path mappings added (450 to 481); 71 stale entries moved to resolved history (827 to 898); violations 1094; no ceiling raised; 5 ceilings lowered (`SettingsProfileCard` complexity, function length and ncloc; `RecallDetailsScreen` and `RecallListItem` ncloc). Metrics 215. The anonymous `<anonymous@367>` fingerprint was relocated to `<anonymous@352>` by a path mapping.
- `architecture-owner-map.json`: 33 moved or deleted files removed from legacy owners.
- `architecture-policy.json`: `payments: ["patients"]`, `recalls: ["patients", "appointments"]`.
- `eslint-baseline.json`: 2 entries relocated. Not regenerated.
- No baseline was regenerated, no accepted violation added, and no rule weakened.

## Tests added

- `src/core/session/rememberActiveClinicSession.test.ts`: persist-then-profile order with epoch 7, and no persist when no refresh token.
- `src/localization/currency.test.ts`: golden values for the four currency helpers.

Both are registered in `scripts/run-hardening-tests.mts`.

## Verification

Commands were run from `mobile-app/` on the uncommitted working tree.

| Command | Result |
|---|---|
| `npm run check` | Exit 1, failing only on `lint:ci`; the starting commit has the same result. |
| `npm run typecheck` | Passed |
| `npm run check:architecture` | Passed: 609 current / 609 accepted / 0 new (678 at start) |
| `npm run check:naming` | Passed: 51 / 51 / 0 |
| `npm run check:responsibilities` | Passed: 434 / 434 / 0 |
| `npm run check:baseline-integrity` | Passed: 0 findings (71 moved out of the active baseline, 5 ceiling reductions, 2 ESLint relocations) |
| `npm run test:validation` | Passed: 30/30 |
| `npm run test:hardening` | Passed, including the two new tests |
| `npm run i18n:check` | Passed |
| `npm run lint:ci` | Failed: `eslint: 133 errors, 66 warnings, 6 suppressed`. The same 21 groups fail at `b19151f` (ISSUE-031). Phase 6 adds none. |
| Native iOS/Android smoke | Not run. No device was attached. |

## Deferred

- Manual device verification (synthetic clinics only): payments list, search and trend chart; recalls list, search, details and the add-appointment handoff; settings profile card clinic switch, remove and add account, appearance, language, security (biometric and app lock), sync, privacy, schedule and patients preferences, logout.
- ISSUE-053: theme, locale and privacy stores remain in legacy `src/stores`; settings still has deep core and sync imports.
- ISSUE-054: no tests for payment totals and recall KPI logic.
- Phase 7 decompositions: `SettingsProfileCard` (517 ncloc), `RecallDetailsScreen`, `RecallListItem`, `SettingsAccountSection`, `SettingsSyncSection`, `SettingsSecuritySection`, `SettingsSection`.
- ISSUE-031, ISSUE-051.

## Residual legacy implementations (for Phases 7 and 8)

| Area | Files | Note |
|---|---|---|
| Assets | `src/assets/{no-text-logo,text-logo,with-text-logo}.svg` | Design-system asset decision |
| Patient form primitives | `components/patients/addPatient/PatientForm{Field,FieldSection,FocusContext,InlineSelect,Section,SectionErrorTrigger}` | Shared with authentication and add-appointment |
| Search and ui | `components/search/{EntitySearchScreen,index}`, `components/ui/{DetailsHero,EventRail,index,Snackbar}` | Design-system candidates |
| Constants | `constants/{index,multiClinicFlags(.test),navigation,queryKeys,storage}` | Shared constants and barrel |
| Helpers | `helpers/auth/customerId(.test)`, `helpers/i18n/navBackChevron`, `helpers/patients/patientInitials`, `helpers/sync/formatLastSyncedAt`, `helpers/ui/{dayGroups,routeParams,searchBarLayout,timeFormat}` | Shared helpers |
| Hooks and stores | `hooks/ui/useScrollToClosestDay`, `stores/{index,localePreferencesStore,privacyPreferencesStore,themePreferencesStore}` | Preference stores need an owner (ISSUE-053) |

35 files in total. No compatibility bridge was created.
