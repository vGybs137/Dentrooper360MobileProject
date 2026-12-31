# Data access
Status: active permanent policy.

Data flow follows `UI -> hook/service -> repository or endpoint adapter -> core database/API`:
- Feature hooks/services/repositories own feature-level clinical queries, writes, and domain workflows.
- `core/database` owns WatermelonDB models (`src/core/database/models/`), schema v7 and migrations v2–v7, SQLCipher encrypted adapters (`src/core/database/sqlcipher/`), clinic registry (`src/core/database/registry/`), `ClinicDatabaseManager`, lifecycle, and locks.
- `core/api` owns Axios transport (`httpClient.ts`), request/response interceptors, envelope types, retry helpers, release HTTPS URL enforcement (`assertReleaseApiUrl.ts`), and redacted logging.
- Feature `api/` modules own feature-specific HTTP endpoints (such as QR pairing payload helpers in `features/onboarding/` and clinic membership queries in `features/clinics/`), while `core/session/api/` and `core/sync/api/` own authentication and synchronization protocol endpoints.
- `core/sync` owns pull/push synchronization, connectivity scheduling, transient retry, unsynced-change inspection, and patient photo transfer; feature code requests sync only through `@/core/sync` (`requestSync`, `synchronize`).

Compatibility and isolation invariants:
- Do not invent remote endpoints for local-first clinical operations.
- Preserve request/response wire keys, endpoint paths, HTTP status handling, timestamp semantics, sync cursors, tombstones, and WatermelonDB `database.write` transaction boundaries (including atomic patient + optional appointment creation through `addPatientAppointmentBinding`).
- No direct SQL or HTTP calls from screens, components, or Expo Router routes; no raw token access from feature UI.
- Map DTOs only where wire and domain representations differ; avoid redundant pass-through layers.
- Enforce explicit clinic and operator context (`customerId`, `operatorId`) at persistence boundaries; reject mismatched active clinic/operator/token bindings and never reuse a database handle across asynchronous clinic or operator switches without `sessionEpoch`, provider `generation` and live-scope guards. Fail closed during logout, session invalidation and scope transitions. Pairing registry rows stay customer-level metadata; clinical registry operations require an explicit operator identity.
- WatermelonDB schema versions, migrations, database filenames, SQLCipher configuration, and SecureStore keys are compatibility contracts. P1-05 adds operator-scoped filenames `clinic_<customer>_<operator>` and leaves legacy `watermelon` and `clinic_<customer>` files inaccessible. P1-06 stores a per-operator SQLCipher key as `clinic.sqliteKey.v2.<customerId>.<operatorId>`, persists encryption-version metadata as `clinic.sqliteEncryption.v1.<customerId>.<operatorId>`, and retains `clinic.sqliteKey.v1` for known legacy v1 files and inaccessible legacy databases. A v2 store with a missing or invalid key does not fall back to v1. Missing keys fail closed. Database open, inspection, demotion, deletion and key lifecycle serialize on a per-store lock. Any further filename or key change requires explicit maintainer authorization and migration verification.
