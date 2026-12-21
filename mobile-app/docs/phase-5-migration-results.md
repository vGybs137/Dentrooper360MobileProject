# Phase 5 migration results

> **Historical migration record (archived after Phase 8 completion).** Active architecture and validation policies live in [architecture.md](architecture.md) and [validation.md](validation.md); paths below reflect the repository state at the close of Phase 5.

Status: patients and appointments relocated and committed through `b19151f`. Phase 6 results: `phase-6-migration-results.md`.

Starting commit: `bf08d05` (last Phase 4 commit).

Phase 5 moved patient UI, state, and operations into `src/features/patients/`, and the schedule, calendar, appointment search, details, quick-add, and add-appointment code into `src/features/appointments/`. Schedule belongs to appointments. The `schedule` route names, translation namespaces, route URLs, params, store names, persisted storage keys, WatermelonDB queries and models, validation, availability rules, the quick-add parser, transaction boundaries, sync behavior, and API contracts were not changed. No dependency was added.

## Relocated roots

| Previous location | Current location | Public entry |
|---|---|---|
| `src/components/patients/` (except the six `addPatient/PatientForm*` files), `src/helpers/patients/` (except `patientInitials`), `src/hooks/patients/`, `src/constants/patientForm.ts`, `src/stores/{addPatientStore,patientPreferencesStore}.ts` | `src/features/patients/{screens,components,components/add-patient,components/patient-details,constants,hooks,services,state,utils}` | `src/features/patients/index.ts` |
| `src/components/schedule/`, `src/helpers/schedule/`, `src/hooks/schedule/`, `src/contexts/`, `src/types/schedule/`, `src/constants/{appointmentSearch,schedule}.ts`, `src/stores/{addAppointmentStore,calendarSelectionStore,schedulePreferencesStore,scheduleViewModeStore}.ts` | `src/features/appointments/{screens,components/*,constants,hooks,quick-add,services,state,types,utils,utils/calendar}` | `src/features/appointments/index.ts` |

170 files moved; the three patients legacy barrels were deleted. Component sub-folders use kebab-case (`add-appointment`, `appointment-search`, `day-events-sheet`, `day-view`, `month-view`, `timed-grid`, `week-view`, `add-patient`, `patient-details`, `utils/calendar/timed-event-layout`). The file-level register is the `pathMappings` block of `architecture-baseline.json`.

Not moved:

- `src/components/patients/addPatient/PatientForm*` (six files): form primitives also used by authentication and add-appointment. They stay with their legacy owner until a design-system decision.
- `src/helpers/patients/patientInitials.ts`: used by `components/ui` and settings.
- `parseQuickAddAppointment.ts` moved unchanged into `quick-add/`. Decomposition is deferred to Phase 7.

## Boundary corrections

Appointments may depend on patients. Patients must not depend on appointments. Phase 5 removed all 16 patients → appointments edges and the hidden edges through `@/stores`.

| Removed edge | Replacement |
|---|---|
| Add-patient sheet creating an appointment (`useAddPatientForm`, `AddPatientAppointmentStep`) | `addPatientAppointmentBinding` (`src/features/patients/services/`). Bootstrap binds appointment defaults, form options, `combineDateAndTime`, subject building, `createAppointmentRecord`, and `AddAppointmentDetailsStep`. |
| Patient details and patient cards opening add-appointment, grouping by day, and rendering appointment rows | `patientScheduleBinding` (`src/features/patients/services/`). Bootstrap binds `openAddAppointment`, `toDayKey`, `DayGroup`, and `AppointmentListItem`. |
| `patientDisplay.formatNextVisitLabel` reading the schedule hour-format store | Uses the `timeFormat` fallback, which reads the same store. Output is unchanged. |

Both ports follow the Phase 4 pattern: `bind()` and `require()`, `require()` throws when unbound, and `initializeApplication()` binds them in `src/bootstrap/bindFeatureServices.ts`. There is no workflow engine and no dependency-injection framework.

### Combined patient and appointment transaction

The add-patient flow still runs one `database.write`. Inside it the flow creates or updates the patient, then, when "add appointment" is on, calls the port's `createAppointment`. That function is `createAppointmentRecord`, which calls `database.get("appointments").create(...)` with `applyNewAppointmentFields` and does not open its own writer. The patient and the appointment commit or fail together, as before. The fields, subject, status, and the following `requestSync()` call are unchanged.

### Deep imports kept to avoid a cycle

Both add-sheets import `ClinicSheetDatabaseProvider` from `@/bootstrap/providers/ClinicDatabaseBoundary`. This is a baselined Phase 4 edge. When `ClinicDatabaseBoundary`, `ClinicSessionProvider`, and `addAppointmentStore` imported whole feature entries, a new file cycle joined bootstrap, core, `@/stores`, and both features. Those three imports therefore keep their previous deep-import shape, and their existing baselined `ARCH-DEEP-FEATURE` entries relocate with path mappings. ISSUE-051 tracks the underlying edge.

## Responsibility extractions

- `createAppointmentRecord.ts` (appointments services): creates the record inside the caller's writer.
- `addPatientAppointmentBinding.ts` and `patientScheduleBinding.ts` (patients services): port types and bindings.
- `PatientAppointmentsTab`: the day-group render function moved to module scope. It was a `useCallback` with no dependencies; it is still a stable reference. The function now falls below the review threshold.
- Two duplicate imports were merged (`MonthQuickAddField`, `createMonthQuickAddAppointment`), which resolves one baselined `import/no-duplicates` pair.

No other function was split. File and function metrics are within their recorded ceilings.

## Baseline handling

- `architecture-baseline.json`: 170 path mappings added (280 → 450). 190 stale entries moved to resolved history (637 → 827). No violation added, no ceiling raised, metrics unchanged (215).
- `architecture-owner-map.json`: 173 moved or deleted files removed from legacy owners.
- `architecture-policy.json`: unchanged by Phase 5. The feature allowlist stays `appointments: ["patients"]`, `patients: []`.
- `eslint-baseline.json`: 132 entries relocated with path mappings. The two `createMonthQuickAddAppointment` `import/no-duplicates` entries were removed as resolved.
- No baseline was regenerated. The cycle fingerprints are identical to `bf08d05`.

## Verification

Commands were run from `mobile-app/` on the uncommitted working tree.

| Command | Result |
|---|---|
| `npm run check` | Exit 1, failing only on `lint:ci`; the starting commit has the same result. |
| `npm run typecheck` | Passed |
| `npm run check:architecture` | Passed: 678 current / 678 accepted / 0 new (856 at start) |
| `npm run check:naming` | Passed: 51 current / 51 accepted / 0 new (61 at start) |
| `npm run check:responsibilities` | Passed: 434 current / 0 new / 0 metric regressions (435 at start) |
| `npm run check:baseline-integrity` | Passed: 0 findings |
| `npm run test:validation` | Passed: 30/30 |
| `npm run test:hardening` | Passed, including the two new binding tests and the three relocated tests |
| `npm run i18n:check` | Passed |
| `npm run lint:ci` | Failed: `eslint: 133 errors, 66 warnings, 6 suppressed` (68 warnings at start). The same 21 groups fail at `bf08d05` (ISSUE-031). Phase 5 adds none. |
| `scripts/test-quick-add-parser.ts` | Fails while loading React Native, as at the start (ISSUE-037). Its import paths were updated. |
| Native iOS/Android smoke | Not run. No device was attached. |

`createAppointmentRecord` has no automated test: it imports `generateGuid` through `@/shared`, which loads React Native under `tsx` (ISSUE-052).

## Deferred

- Manual device verification: patient list, search, details tabs, add/edit patient with and without an appointment, a failed combined save, schedule month/week/day views, quick-add, add-appointment, appointment search and details, and the schedule prefetch on login and clinic switch.
- Appointments and patients files that still import their own stores through `@/stores` (baselined legacy barrel use).
- Phase 7 decompositions: `parseQuickAddAppointment`, `useAddPatientForm`, `MonthQuickAddField`, and other files above their warning limits.
- ISSUE-031, ISSUE-037, ISSUE-051, ISSUE-052.
