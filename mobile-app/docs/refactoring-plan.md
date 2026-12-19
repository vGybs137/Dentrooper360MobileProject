# Incremental migration
Target combined repository mobile-app only. No source changes in this package. Use separate reviewable PRs; move-only changes separate from logic extraction. Record old path, target path, owner, imports, tests, status and exceptions in migration inventory. Establish baseline from exact commit before implementation.

| Phase | Scope | Exit criteria |
|---|---|---|
| 0 | inventory full tree, import graph, routes, tests, persisted keys, native config; confirm core edges | baseline approved, existing failures recorded, rollback point |
| 1 | install agent rules and validation tooling | checker fixtures pass; CI blocks new violations |
| 2 | move tokens/theme, UI primitives, localization and domain-neutral utilities | theme generation, Tailwind paths, RTL, native/web rendering verified |
| 3 | move API, database, security, session, sync; preserve adapters and injection boundaries | hardening tests, encrypted DB, clinic switching and offline smoke pass |
| 4 | move auth/onboarding/clinics and bootstrap; thin startup route | cold start, pairing, login, biometric, logout and offline flows pass |
| 5 | move patients and appointments together as coordinated subphases; resolve reverse dependency via composition | create/edit/delete, optional appointment, calendar views, parser and performance tests pass |
| 6 | move payments, recalls, settings | lists, search, details, preferences and navigation pass |
| 7 | extract oversized files by responsibility | characterization tests unchanged; review complexity and public exports |
| 8 | remove legacy roots and temporary bridges, update README/docs/scripts | no legacy imports, baseline retired, full CI/native smoke passes |

Mapping: components/ui -> design-system/components; components/list/search -> shared or design-system depending on theme dependency; components/schedule and hooks/helpers/schedule -> features/appointments; components/patients and matching hooks/helpers/stores -> features/patients; payment/recall/settings equivalents -> matching features; components/app -> bootstrap or owning feature; api -> core/api transport plus endpoint owners; database -> core/database; security -> core/security; session -> core/session; sync helpers/services/hooks -> core/sync; providers -> bootstrap or owning module; types/constants -> actual owner; i18n -> localization; theme/tokens -> design-system. Keep src/app routes and URLs. Review each file rather than bulk moving by prefix.

Priority extraction: app/index.tsx -> bootstrap startup screen/controller and recovery operations; parseQuickAddAppointment.ts -> parser suboperations and separate availability; useAddPatientForm.ts -> form orchestration, validation, persistence service; SettingsProfileCard.tsx -> clinic list presentation and clinic workflow hooks; ClinicDatabaseManager.ts -> review cohesive lifecycle class before extraction; httpClient.ts -> transport and logging/redaction. Preserve platform variants, native module paths, config plugins, schema and migration numbers, storage keys, route groups, query keys and translation keys. Update tsconfig aliases, Metro/Babel/Tailwind config, scripts and tests only as needed. No duplicate permanent compatibility exports. Temporary bridges tracked with removal phase. Rollback via reverting phase commits, never by deleting user data. Stop on failed security/data invariants; do not proceed to next phase until gates pass or maintainer explicitly accepts documented nonsecurity baseline failure.
