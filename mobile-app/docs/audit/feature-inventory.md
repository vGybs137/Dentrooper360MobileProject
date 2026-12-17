# Mobile feature inventory

Baseline: `1c77f210efce67a46ec084567cdc450c8c580f3a`. Discovery date: 2026-12-17.

Routes are under `mobile-app/src/app`. Groups `(auth)` and `(tabs)` are omitted from the URL. Cross-project flows are canonical in [ecosystem inventory](../../../docs/audit/ecosystem-inventory.md).

The working tree is dirty for `src/security/MODULE.md`, `src/helpers/auth/pairPayload.ts`, `src/helpers/auth/sessionUser.ts`, nearby tests, several `src/components/ui/*` files, `README.md`, and `docs/maintenance/implementation-plan.md`. Entry points below were checked against the tree. Re-read those dirty paths against the commit before A02.

`npm` tests, typecheck, and export were not run.

## 1. Routes

| File | URL |
| --- | --- |
| `src/app/index.tsx` | `/` startup |
| `src/app/_layout.tsx` | Root stack: index, `(auth)`, `(tabs)`, and stacks `appointments`, `patients`, `payments`, `recalls` |
| `src/app/(auth)/onboarding.tsx` | `/onboarding` |
| `src/app/(auth)/login.tsx` | `/login` |
| `src/app/(auth)/qr-scanner.tsx` | `/qr-scanner` |
| `src/app/(tabs)/schedule/index.tsx` | `/schedule` |
| `src/app/(tabs)/patients.tsx` | `/patients` |
| `src/app/(tabs)/payments.tsx` | `/payments` |
| `src/app/(tabs)/recalls.tsx` | `/recalls` |
| `src/app/(tabs)/settings.tsx` | `/settings` |
| `src/app/patients/search.tsx`, `patients/[id].tsx` | `/patients/search`, `/patients/:id` |
| `src/app/appointments/search.tsx`, `appointments/[id].tsx` | `/appointments/search`, `/appointments/:id` |
| `src/app/payments/search.tsx` | `/payments/search` |
| `src/app/recalls/search.tsx`, `recalls/[id].tsx` | `/recalls/search`, `/recalls/:id` |

There is no `+not-found` route. Appointments are a stack, not a tab. That split is intentional in `docs/engineering/project-structure.md`.

## 2. Features

| ID | Feature | Status | Entry | Local data | API | Cross-project |
| --- | --- | --- | --- | --- | --- | --- |
| FEAT-MA-001 | Startup restore | implemented | `src/app/index.tsx`, `hooks/auth` startup session | SecureStore, auth store | refresh | XFEAT-002 |
| FEAT-MA-002 | Onboarding, QR pair | implemented | `onboarding.tsx`, `qr-scanner.tsx`, `pairDevice` | pairing vault | `POST /api/auth/pair` | XFEAT-001. Screens were not extracted to `components/auth` (FE-DEC-005). |
| FEAT-MA-003 | Login and logout | implemented | `login.tsx`, `api/functions/auth.ts` `login` | memory access token | `POST /api/auth/login`, logout path | XFEAT-002. Client restores a session before login. Server action is `[Authorize]`. |
| FEAT-MA-004 | App lock and biometrics | implemented | `security/biometric/`, `AppLockOverlay` | local gate | none for the gate itself | Cancelling is documented as not clearing the refresh token. Confirm against the committed `MODULE.md` because the working copy is dirty. |
| FEAT-MA-005 | Multi-clinic device | implemented | `ClinicDatabaseManager`, `ClinicRegistry`, `session/switchClinic.ts`, `session/removeClinic.ts` | one SQLCipher database per clinic | clinics, switch, unpair | XFEAT-003 |
| FEAT-MA-006 | Schedule | implemented | `ScheduleCalendarViews`, add/edit sheet, `appointments/[id].tsx` | `appointments`, `appointment_types`, `locations`, `provider_working_hours` | via sync, not a dedicated REST module | Month, week, and day. Create, edit, delete, search. |
| FEAT-MA-007 | Patients | implemented | `PatientsListScreen`, `PatientDetailsScreen`, add/edit sheet, `deletePatient.ts` | `patients` | via sync | List, search, details, add, edit, delete. Details tabs include appointments, services, and payments. |
| FEAT-MA-008 | Payments | partial | `PaymentsListScreen`, search, patient tab, trend chart | `payments` | via sync | No create/edit screen found. REQ-Q-002. |
| FEAT-MA-009 | Recalls | partial | `RecallsListScreen`, `RecallDetailsScreen` | `recalls` | via sync | Details action bar is back only. No create/edit/delete UI found. |
| FEAT-MA-010 | Services | partial | `PatientServicesTab` | `services` | via sync | No standalone route and no create UI found. |
| FEAT-MA-011 | Settings | implemented | `SettingsScreen.tsx` | Zustand preference stores | sync trigger | Appearance, locale, schedule, patients, security, privacy, sync, account, about. |
| FEAT-MA-012 | Clinical sync | implemented | `database/synchronize.ts`, `services/periodicSync.ts`, `services/connectivitySync.ts` | WatermelonDB schema version 7 | `POST /api/sync/mobile/pull`, `POST /api/sync/mobile/push` | XFEAT-004. Background failures are swallowed (ISSUE-040). |
| FEAT-MA-013 | Patient photo sync | implemented | `helpers/sync/patientPhotoSync.ts` | local photo fields on the patient flow | `POST /api/sync/mobile/patient-photos` | XFEAT-005. Not an `api/functions` export. |
| FEAT-MA-014 | Localization | implemented | `src/i18n/locales.ts` | JSON resources | none | `en`, `fr`, `ar` with Arabic RTL. Twelve namespaces each. Some English fallbacks remain (ISSUE-034). REQ-Q-009. |
| FEAT-MA-015 | Encrypted clinic files | implemented | `database/sqlcipher/`, `plugins/withClinicBackupRules.js` | SQLCipher key in SecureStore | none | Web open path is unencrypted. FE-DEC-009. |
| FEAT-MA-016 | Release transport and backup rules | implemented | `plugins/withReleaseTransport.js`, `app.json` | n/a | production origin | Cleartext off for release. EAS development may allow cleartext. Android `allowBackup` false. |
| FEAT-MA-017 | Web target | partial | `app.json` web output static, Metro | n/a | same client | Not a production target. Web export failure is historical (ISSUE-038) and was not re-run. |
| FEAT-MA-018 | UI role labels | partial | `security/rbac/authRole.ts` | none authoritative | JWT role claims when present | Presentation only. Server `IsPermissionAllowed` does not enforce a catalog. |

HTTP client: `src/api/httpClient.ts`, timeout 30s, base URL from `src/constants/apiBaseUrl.ts`. Release default `https://mobile.dentrooper.com`. There is no `AbortController` usage (ISSUE-041). Development logs redact a fixed key set and can still log other body fields (ISSUE-042).

## 3. State and security map

| Mechanism | Owner | Used for |
| --- | --- | --- |
| WatermelonDB | `src/database` | Clinic clinical rows |
| TanStack Query | `src/providers/QueryProvider.tsx`, auth hooks | Remote auth and settings sync actions |
| Zustand | `src/stores` | Session, preferences, sheet flags, sync status |
| SecureStore | `src/security/vault` | Refresh tokens, pairing, database key. Also some non-secret preferences (ISSUE-043). |
| Session module | `src/session` | Switch, remove, logout orchestration |

`src/security/index.ts` also re-exports auth HTTP functions. Architecture says transport stays in `api` and orchestration stays in `session`. Both exist. FE-DEC-015 defers moves that would change startup behavior.

Schema steps are in `src/database/migrations.ts` (`toVersion` 2 through 7), not a migrations directory. `MIGRATIONS_ENABLED_AT_VERSION` is 1 in `src/constants/sync.ts`.

Models: `Appointment`, `AppointmentType`, `Location`, `Patient`, `Payment`, `ProviderWorkingHours`, `Recall`, `Service`.

## 4. Native and permissions

| Item | Evidence | Status |
| --- | --- | --- |
| Camera / barcode | `expo-camera` plugin, QR route | used |
| Face ID copy | secure-store and local-authentication plugins | used for biometrics |
| `RECORD_AUDIO` | Android permissions in `app.json` | no microphone usage found under `src`. FE-DEC-010. REQ-Q-011. |
| SQLCipher | `expo-sqlite` plugin `useSQLCipher: true` | used on native |
| Clinic file protection | `modules/clinic-file-protection` | local Expo module. JS entry is an empty export. |
| Screen capture shield | `expo-screen-capture` | privacy shield. Confirm details against committed security docs if the module text moves. |
| iOS bundle id | not in `app.json` | absent. Android package `com.gabielchabab.Dentrooper360`. |
| EAS project | `app.json` / `eas.json` | profiles only. Project id is an identifier and is not copied here. |

## 5. Decisions that are future work, not screens

| ID | Item | Status | Source |
| --- | --- | --- | --- |
| FEAT-MA-019 | Move auth screens into `components/auth` | not done | FE-DEC-005 |
| FEAT-MA-020 | Shared patients/payments/recalls wrapper | not done | FE-DEC-006 |
| FEAT-MA-021 | Split SecureStore secrets from preferences | deferred | FE-DEC-012 |
| FEAT-MA-022 | npm advisory upgrades | deferred | FE-DEC-011. ISSUE-032. |
| FEAT-MA-023 | CI script restoration | recorded as remediated in known issues | ISSUE-030 says `typecheck` and `lint:ci` now exist. Lint baseline still does not match (ISSUE-031). Not re-run in A01. |

No separate product roadmap file was found. `implementation-plan.md` is a cleanup tracker and is dirty.

## 6. Verification surface present in the repo

CI (`.github/workflows/mobile-app.yml`) expects `npm ci --engine-strict`, `typecheck`, `test:hardening`, `i18n:check`, `lint:ci`, and `npm audit`. Hardening runner omits some unit tests that exist on disk (ISSUE-036). `scripts/test-quick-add-parser.ts` is not in that runner.

Locales and key parity are checked by `scripts/check-i18n-keys.mts`. That script was not executed for A01.

## 7. Doc mismatches that affect this inventory

- `docs/engineering/architecture.md` places auth screens in `components/auth`. The directory is absent.
- `docs/maintenance/codebase-assessment.md` (2026-12-13) predates the current `package.json` scripts, `engines`, and `.editorconfig`.
- `README.md` still describes the Expo starter and a missing reset script. The file is dirty.
- `docs/engineering/project-structure.md` still mentions removing `CLAUDE.md`, which is not tracked.
