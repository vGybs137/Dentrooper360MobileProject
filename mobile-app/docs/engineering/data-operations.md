# Mobile data operations register

Status: Current owners after P04 clinic execution context — 2026-12-19. Scope: `mobile-app` on `refactor/mobile-data-layer`, branched from local `main` at `19c522804d5554a3f18cd97ba2708975675dddb5`. Clinical write and read rows still describe the pre-command layout. HTTP and session rows describe the P03 owners. Clinical writes now capture and assert clinic execution context. This register is not a claim that the full target architecture in [architecture](architecture.md) is already implemented.

`feature/calendar-reconstruction` is a separate branch. That branch replaces month/week/day calendar presentation. This register follows `main`.

## Clinical writes

| File | Symbol | Operation | Current owner | Target owner |
|---|---|---|---|---|
| `src/hooks/patients/useAddPatientForm.ts` | `submit` | Create or update a patient; optionally create an appointment in the same `database.write` | Form hook; captures clinic context and writes on the captured database | `helpers/patients` commands plus `database/access` |
| `src/hooks/schedule/useAddAppointmentForm.ts` | `submit` | Create or update an appointment | Form hook; captures clinic context and writes on the captured database | `helpers/schedule` appointment commands |
| `src/helpers/schedule/createMonthQuickAddAppointment.ts` | month quick-add writer | Parse text and create an appointment | Schedule helper; captures clinic context and writes on the captured database | Appointment command; keep parser in helpers |
| `src/helpers/patients/deletePatient.ts` | `deletePatientAndRelated` | Balance check, then mark patient and related rows deleted | Patient helper; captures clinic context. Balance check remains outside the writer | Patient delete command; re-check balance inside the writer |
| `src/components/schedule/appointmentDetails/AppointmentDetailsScreen.tsx` | `handleConfirmDelete` | `markAsDeleted` on the loaded appointment | Screen; captures clinic context and writes on the captured database | Appointment delete command |
| `src/helpers/sync/patientPhotoSync.ts` | `applyPatientPhotoPage` | Write `profile_photo` without dirtying `_status` | Sync helper | Remain sync-specific persistence |

After successful clinical writes, callers invoke `requestSync()` except photo apply, which must not dirty sync status.

Clinical writes and `findDuplicatePatient` capture `{ customerId, userId, providerId, database, sessionEpoch }` at the start of the operation through `src/session/clinicExecutionContext.ts`. Later asserts fail with `ClinicContextChangedError` if logout is in progress, the session epoch changed, the clinic or user changed, or the active database instance changed. Photo apply remains sync-specific and does not use this capture.

## Clinical reads and observations

| File | Symbol | Data | Current owner |
|---|---|---|---|
| `src/hooks/patients/activePatientsStore.ts` | shared session | Active patients and upcoming provider appointments | Patient list hook/store |
| `src/hooks/patients/useActivePatients.ts` | `useActivePatients` | In-memory search/sort of the shared snapshot | Patient hook |
| `src/hooks/patients/usePatientDetails.ts` | `usePatientDetails` | `findAndObserve` patient | Patient hook |
| `src/hooks/patients/usePatientAppointments.ts` | `usePatientAppointments` | Provider-scoped patient appointments | Patient hook |
| `src/hooks/patients/usePatientPayments.ts` | `usePatientPayments` | Provider-scoped patient payments | Patient hook |
| `src/hooks/patients/usePatientServices.ts` | `usePatientServices` | Provider-scoped patient services | Patient hook |
| `src/hooks/patients/usePatientSuggestions.ts` | `usePatientSuggestions` | Bounded LIKE fetch | Patient hook |
| `src/helpers/patients/patientDuplicate.ts` | `findDuplicatePatient` | Full active-patient fetch, in-memory match | Patient helper; uses a passed or newly captured clinic context |
| `src/hooks/schedule/useAppointmentDetails.ts` | `useAppointmentDetails` | Provider-scoped appointment plus relations | Schedule/appointment hook |
| `src/hooks/schedule/useAppointmentFormOptions.ts` | `useAppointmentFormOptions` | Types, locations, patients | Schedule hook |
| `src/hooks/schedule/useUserScheduleHours.ts` | `useUserScheduleHours` | Provider working hours via `observe()` | Schedule hook |
| `src/hooks/schedule/useDayFreeHours.ts` | `useDayFreeHours` | Provider appointments starting on a civil day | Schedule hook |
| `src/hooks/schedule/useMonthAppointmentsCache.ts` | month cache | Provider appointments by month; types via `observe()` | Schedule cache hook |
| `src/hooks/schedule/useWeekAppointmentsCache.ts` | week cache | Provider appointments by week; types via `observe()` | Schedule cache hook |
| `src/hooks/schedule/useAppointmentSearch.ts` | appointment search | Provider appointments and types | Schedule hook |
| `src/helpers/schedule/prefetchScheduleAppointments.ts` | prefetch | One-shot month/week/type fetches into a module snapshot | Schedule helper |
| `src/hooks/payments/useProviderPayments.ts` | `useProviderPayments` | Provider active payments | Payments hook |
| `src/hooks/recalls/useProviderRecalls.ts` | `useProviderRecalls` | Provider active recalls | Recalls hook |
| `src/hooks/recalls/useRecallDetails.ts` | `useRecallDetails` | Recall by id | Recalls hook |
| `src/hooks/data/useObservedQuery.ts` | `useObservedQuery`, `useObservedRecord` | Shared observation helper | Data hook |
| `src/hooks/data/fetchRecordsByIds.ts` | `fetchRecordsByIds` | Chunked id lookup | Data hook |

Target: query construction and observation sources move to `database/access/`. Hooks keep React lifecycle and view-model mapping. Schedule caches stay justified derived caches with clinic/provider lifetime.

## HTTP and React Query

| File | Symbol | Operation | Current owner | Target owner |
|---|---|---|---|---|
| `src/api/httpClient.ts` | `httpClient` | Axios instance, dev logging | api | api |
| `src/api/interceptors.ts` | token attach, unwrap, 401 retry | Transport plus captured-session retry | api | api |
| `src/helpers/api/httpClientInterceptors.ts` | re-export | Compatibility re-export of `api/interceptors` | helpers/api | Remove in P11 |
| `src/api/functions/auth.ts` | login, refresh, pair, clinics, switch, unpair, revoke | HTTP and transport mapping | api | api |
| `src/session/login.ts` | `login` | Restore, login HTTP, persist user | session | session |
| `src/session/pairDevice.ts` | `pairDevice` | Pair HTTP, persist session or stored refresh, open DB | session | session |
| `src/session/logout.ts` | `logout` | Device logout orchestration | session | session |
| `src/api/functions/sync.ts` | `pullChanges`, `pushChanges`, `fetchPatientPhotoPage` | Sync and photo HTTP | api | api |
| `src/helpers/sync/patientPhotoSync.ts` | `applyPatientPhotoPage` | Local photo apply | Sync helper | Remain sync-specific persistence |
| `src/security/session/revokeRefreshToken.ts` | `revokeRefreshTokenBestEffort` | Calls api revoke | security | security calling api |
| `src/session/clinicExecutionContext.ts` | `captureClinicExecutionContext`, `assertClinicExecutionContext` | Snapshot and re-check the active clinic session before clinical work | session | session |
| `src/session/switchClinic.ts` | stored-refresh handoff | Uses `refreshStoredClinicSession` under the refresh lock | session | session |
| `src/helpers/auth/sessionRefresh.ts` | `recycleTokens`, `restoreSavedSession` | Active-session refresh HTTP plus persist | session helper | session refresh orchestration |
| `src/hooks/auth/useClinicsList.ts` | `useClinicsList` | Remote clinic list | Auth hook | Keep React Query |
| `src/hooks/auth/useStartupSessionCheck.ts` | `useStartupSessionCheck` | Session refresh query | Auth hook | Keep React Query |
| `src/hooks/auth/useStartupSync.ts` | `useStartupSync` | Startup `synchronize` query | Auth hook | Keep React Query |
| Auth mutation hooks and Settings mutations | login, pair, switch, remove, logout, manual sync | Remote or session mutations | Hooks/screens | Keep React Query for remote lifecycle |

Clinical lists are not stored in TanStack Query. Query keys live in `src/constants/queryKeys.ts`.

## Synchronization and session

| File | Symbol | Role |
|---|---|---|
| `src/database/synchronize.ts` | `synchronize` | Per-clinic Watermelon pull/push, binding, retry, in-flight join |
| `src/database/clinicSyncLock.ts` | in-flight map | Per-clinic sync lock |
| `src/helpers/sync/requestSync.ts` | `requestSync` | 2.5s debounce after local writes |
| `src/services/periodicSync.ts` | periodic tick | Foreground interval sync |
| `src/services/connectivitySync.ts` | reconnect sync | Offline-to-online sync |
| `src/components/settings/SettingsSyncSection.tsx` | manual sync | Direct `synchronize` |
| `src/session/switchClinic.ts` | `switchClinic` | Drain unsynced changes, hand off clinic |
| `src/session/removeClinic.ts` | `removeClinic` | Refuse unsynced removal, delete clinic files |
| `src/session/deviceLogout.ts` | `completeDeviceLogout` | Best-effort sync, close DBs, wipe credentials |
| `src/database/ClinicDatabaseManager.ts` | manager | Per-clinic open/close/active database |

Target: keep this engine. Add follow-up execution when a caller joins an in-flight cycle. Clinical writes already capture clinic context so they cannot silently move to another clinic database.

## Schema tables

`appointment_types`, `locations`, `provider_working_hours`, `patients`, `appointments`, `services`, `payments`, `recalls`. Schema version 7. No schema change is authorized by this register.
