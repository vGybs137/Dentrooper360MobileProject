# Repository assessment

Baseline: `main` @ `6df877c74003718097d11a46319521c45e18cf98`. Analysis only. No functional code was changed.

## System topology (verified)

| Component | Role |
| --- | --- |
| `mobile-app/` | Expo SDK 57 / React Native. WatermelonDB schema v7. Per-clinic SQLCipher files. |
| `backend-api/` | .NET 9. Shared hosted clinical replica. Device + clinical session auth. |
| `sync-service/` | .NET 10 Windows service. Per-clinic Core SQL via wizard package version 10. |

Core desktop source is not in this repository. Sync reads and writes Core only through packaged procedures (REQ-038).

## Authentication (verified)

Current dual-session model is working and must be preserved (D-01.1):

- Device JWT: 10 minutes, `Clinic.Device`, bound to `device_sessions` and `device_pairings`.
- Clinical session: opaque `X-Provider-Session`, 7-day idle / 30-day absolute, bound to `(ProviderId, CustomerId, DevicePairingId, DeviceId)`.
- Login: `AuthService.LoginAsync` looks up `AuthProviderRepository.GetIncludingDeactivatedByUsernameAsync` on `Provider`.
- Logout without refresh token revokes only the clinical session. Pending logout and deferred revocation already exist on mobile.
- Clinic switch uses the target clinic's device refresh token. This is customer switching, not branch switching.
- Provider deactivation is detected from `Provider.DeletedAt`, `Person.DeletedAt`, `Person.IsActive`, and membership.

There is no `Operator` entity. `Provider` currently stores username, password, role and lockout.

## Authorization (verified)

- Tenant isolation is per-query `CustomerId`. No EF global filter.
- Clinical pull/push require device JWT + clinical session (`SyncController` + `MobileSyncAuthorizeAttribute`).
- `MobileSyncService.ResolveScope` always returns `FullClinic`.
- `MobileSyncAuthorizationService.IsPermissionAllowed` returns authenticated-only (ISSUE-013).
- Roles are four global rows with unique `NormalizedName`. Desktop `ROL_ID` values are mapped onto those generic ids in `CorePushSyncProviderRepository.DesktopRoleFallbacks`.
- Mobile UI role helpers exist and are unused by screens.
- Mobile locally filters appointments, payments, recalls and services by signed-in provider id. Patient list is clinic-wide.

## Persistence and local storage (verified)

Backend clinical models include patients, appointments, payments, recalls, services, locations (names only) and working hours (`provider_id`, day, start, end). No object-permission, operator, branch hierarchy, `TB_Provider_Location`, clinic hours, `SyncCode`, manage flags, PAY/FUND split, or recall cancel flags.

Mobile databases are `clinic_<customerId>` (first clinic may claim `watermelon`). One SQLCipher key `clinic.sqliteKey.v1` encrypts all clinics. Payments are stored in that database. Pending writes are unsynced Watermelon rows in the same file. Form drafts are in-memory only.

## Synchronization and Core apply (verified)

Mobile pull tables: appointment types, locations, provider working hours, patients, appointments, services, payments, recalls.

Core pull of mobile writes: persons, patients, appointments only (`CorePullTableMap`).

Apply procedures in the wizard package: `SP_ApplyPersonSync`, `SP_ApplyPatientSync`, `SP_ApplyAppointmentSync`. Writes stamp `User_Created` / `User_Modified` as `-1`.

`SP_FirstSyncProviders` and payment/recall first-sync require a matching `TB_Operateur` with login, role and password. Disabled operators can still be chosen for credentials. There is no `TB_Operateur` outbox trigger.

Locations sync only `Location_ID` and names. Working hours sync is not branch-specific.

Payments first-sync requires `PAY_AMOUNT >= 0` and does not include `AC_TB_FUND`.

Appointment delete in `SP_ApplyAppointmentSync` sets `Deleted`, deletes `TB_AppointmentServices`, and calls `sp_CancelRecall` on first transition. The script header states desktop conflict warnings are not implemented. `sp_CancelRecall` is not shipped in this package.

Recall create-from-appointment does not write `RC_AppointmentID` in the appointment apply procedure.

## Mobile features (verified)

| Feature | Current behavior |
| --- | --- |
| Patients | Clinic-wide active list. CRUD. Local delete checks `balance > 0`. Pull includes full demographics, balance, contacts, photo. |
| Appointments | CRUD. Local hours block. Provider-scoped queries. No cancel-with-reason. Patient picker uses patient feature APIs. |
| Payments | Read-only UI over local cache. Not online-only. |
| Recalls | Read-only list. Opening add-appointment from a recall does not update `appointment_id`. |
| Services | Patient-details tab only. Read-only except patient-delete cascade. |

## Outdated document findings

| Document claim | Current source |
| --- | --- |
| Paired device can request clinical data before login | False. Provider session is required. |
| Logout does not stop clinical sync | Partially outdated. Provider logout revokes the clinical session; leftover unsynced rows can still be pushed later under the next provider (ISSUE-064). |
| Four generic roles | Still true. |
| Provider-based login | Still true. |
| Payments cached on phone | Still true. |
| Writes stamped user `-1` | Still true in apply SQL. |

## Safeguards to preserve

- Distinct Core and Device JWT keys, persisted session validation, refresh rotation and reuse detection.
- Registration recovery, pairing caps, rate limits, constant-time password compare.
- Mobile SecureStore credential vaults, memory-only access tokens, `sessionEpoch` and provider `generation` guards.
- Pending logout marker and revocation-only offline logout obligation.
- SQLCipher with no plaintext fallback; iOS complete protection; Android backup exclusion.
- Tenant-scoped sync, outbox claim/ack, apply idempotency on `SourceID`, mobile push transaction and 409 conflict rollback.
- Customer-id binding on device and clinical sessions.

## Documentation discrepancies

- `Clinic.Application.Security.MODULE.md` correctly records deferred ProviderPanel filtering.
- Backend feature inventory and some security comments still describe pre-refactor JWT claims.
- Mobile `validation.md` hardening count (45) disagrees with the runner (47 files).
- Sync-service audit inventory still names `ClinicPullSyncEngine`; current engine is `ClinicSyncEngine`.
