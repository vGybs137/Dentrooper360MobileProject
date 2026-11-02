# Dentrooper 360 Synchronization Service

A .NET 10 Windows background service (version 1.0.0) that coordinates one clinic. It asks the mobile side for changes, writes them into the core clinic database, and tells the mobile side which rows landed.

It does not open the mobile database, and it does not publish HTTP APIs of its own.

The sync service was reviewed from this repository on 29 Oct 2026. The mobile app, the Clinic API, and the gaps between the three were added on 30 Oct 2026. The later sections are the cross-system report.

## Where it sits

The mobile application keeps its own database. That database is reached through the Clinic API. This service is the coordinator in the middle: every 30 seconds it pulls a batch, applies it with SQL stored procedures, then acknowledges the batch. The core database never talks to the phones directly.

```text
Mobile database  →  Clinic API  →  Sync service  →  Core database
                   pull, then ack   (this process)   Clinic SQL Server
```

Direction today is mobile to core only. There is no push from the core database back to the mobile database.

## What it does

On a clinic PC it runs in the background as `Dentrooper360SyncService`. After installation it reads `C:\ProgramData\Dentrooper360\SyncService`. If the license in the core database is valid, it starts a loop for that one customer.

1. Read and decrypt the license rows from `TB_DTData` through `SP_GetLicenseData`.
2. Stop if the license is invalid. Wait until the service is restarted if the license database cannot be read.
3. Every 30 seconds, take a lock so the same customer cannot sync twice.
4. `POST api/sync/core/pull` for persons, patients, and appointments, 250 rows max.
5. Persons go in as one table-valued batch. Patients and appointments go row by row.
6. `POST api/sync/core/ack` with the new core ids and any row errors.
7. Release the lock and wait 30 seconds.

The API key is sent in the `X-Api-Key` header. An empty pull is not acknowledged.

On-premise is the only mode that syncs. If the config says cloud, the process starts, logs a line, and waits until Windows stops it. It does not load tenants and it does not call the Clinic API.

## How the solution is split

Most files are the installer, not the sync loop. The runtime is two projects. The wizard is what a clinic runs once, before the service starts.

| Project | Role |
| --- | --- |
| Sync library | Tenant context, 30-second scheduler, per-customer lock, and the coordinator that keeps a failed run from stopping the process. |
| Worker | Windows service, license decryption, Clinic API client, and the SQL applicator. This is the coordinator. |
| Wizard | WiX setup UI: prerequisites, folder, on-prem or cloud, SQL browse, connection test, procedure deploy, and a generated SQL login. |
| Installer and bundle | The MSI and bootstrapper. Silent install, repair, upgrade, and uninstall live here and in the wizard tests. |

The generated SQL login can `EXECUTE` the packaged procedures and cannot read or write tables directly. The SQL password and the clinic API key are stored with Windows DPAPI under the ProgramData folder above.

## How many APIs and concepts are done

**Clinic endpoints this service calls: 2 of 2.**

| Endpoint | Status |
| --- | --- |
| `POST api/sync/core/pull` | Done. Sends customer id, tables `persons`, `patients`, `appointments`, and a limit of 250. |
| `POST api/sync/core/ack` | Done. Sends the batch id, new core ids for created rows, and per-row errors. |

**HTTP APIs hosted by this service: 0.** Phones do not call this service. There is no status endpoint and no management channel for a local GUI.

**Sync entities: 1 of 3 finished.**

| Entity | Pulled | Written into core | What exists today |
| --- | --- | --- | --- |
| Persons | Yes | Yes | Create, update, and soft-delete into `TB_Person` through `SP_ApplyPersonSync`. Delete sets `Active` to 0. |
| Patients | Yes | No | The worker calls `SP_ApplySyncChange`, which is not in the installer package. `SP_ApplyPatientSync` is packaged, but it only echoes success and the worker never calls it. |
| Appointments | Yes | No | Same gap as patients. `SP_ApplyAppointmentSync` is a success echo and is not called. |

## Person, the finished concept

A person row from the clinic payload is mapped onto `TB_Person`. Create uses `Mobile_ID`. Update and delete find the row by the core person id. Operations inside the procedure are 0 create, 1 update, 2 delete. Update keeps the old column value when the new one is empty. A delete is reported successful even when that person id is missing.

| Payload field | Core column | Notes |
| --- | --- | --- |
| `mobile_id` | `Mobile_ID` | Required. Duplicate mobile ids in one batch are rejected. |
| `core_id` | `Person_ID` | Required for update and delete. |
| `first_name`, `father_name`, `last_name` | `First_Name`, `Father_Name`, `Last_Name` | |
| `gender_id`, `title_id`, `blood_type_id` | `Gender`, `Title`, `BloodType` | Stored as the ids sent by the clinic. |
| `birth_date` | `Birth_Date` | Date only. |
| `address` | `Street` | |
| `country_code` | `Zip` | Country code is written into Zip. |
| `phone_number`, `email_address` | `Mobile`, `E_mail` | |
| `profile_photo` | `Photo` | |
| `is_active` | `Active` | Delete forces `Active` to 0. |

## Architecture, piece by piece

The design document in this folder describes a multi-tenant agent. The code has the skeleton of that agent and a working on-premise person sync.

| Piece | Role | In the code |
| --- | --- | --- |
| Windows service | Runs without a GUI | Hosted as `Dentrooper360SyncService`. |
| License gate | Sync only when the clinic license is valid | On-premise startup only. No retry and no grace period. |
| Scheduler | Decides when a tenant runs | One tenant, fixed 30 second interval. |
| Coordinator | Owns the run, catches failures, releases the lock | Done for that single tenant. |
| Tenant lock | One run per customer at a time | In memory only. Lost on restart. |
| Pull engine | Fetch a batch and apply it | `ClinicPullSyncEngine`. Limit 250, one batch per cycle. |
| SQL boundary | Least privilege, procedures only | Installer creates a sync login with `EXECUTE` on the four packaged procedures. |
| Recovery | Resume after a crash | Not stored. A restarted service just pulls again. |
| Cloud tenants | Many clinics, one process | Mode flag only. The worker does not schedule. |
| Management GUI | Status, history, manual sync | Not built. No IPC. |
| Monitoring store | History of runs, counts, errors | Written to the Windows log. The result object is not saved. |

## SQL the installer deploys

Package version 3 lists four procedures. The runtime login may execute these and nothing else.

| Object | Called by the worker | Effect |
| --- | --- | --- |
| `SP_GetLicenseData` | Yes | Reads the encrypted license columns from `TB_DTData`. |
| `SP_ApplyPersonSync` | Yes | Inserts, updates, or deactivates `TB_Person` in one transaction. |
| `dbo.PersonSyncRow` | Yes | Table type passed into the person procedure. |
| `SP_ApplyPatientSync` | No | Returns every input row as successful. Does not write a patient table. |
| `dbo.PatientSyncRow` | No | Table type is defined. The worker does not fill it. |
| `SP_ApplyAppointmentSync` | No | Same echo as patients. Does not write an appointment table. |
| `dbo.AppointmentSyncRow` | No | Table type is defined. The worker does not fill it. |
| `SP_ApplySyncChange` | Yes, for patients and appointments | Referenced in C#. Not part of this SQL package, so those applies fail against a database provisioned by this installer. |

## The practical gap

Persons can move from the mobile clinic API into `TB_Person`, and the clinic is told the new person id. Patients and appointments are requested on every pull, then sent to a stored procedure the installer does not create. The procedures that were prepared for those two entities do not write core tables and are not wired up.

## How the three systems connect

Three separate codebases share one clinic. The phone never talks to the sync service. The sync service never opens the phone database or the Clinic API database. The Clinic API is the only shared door.

```text
Phone (WatermelonDB)                Clinic API                         Sync service                    Core SQL Server
SQLite per clinic                   SQL Server, one customer id        Windows service, one clinic     TB_Person today
        │                                  │                                  │                              │
        │  JWT  POST api/Sync/mobile/pull  │                                  │                              │
        │  JWT  POST api/Sync/mobile/push  │                                  │                              │
        ├─────────────────────────────────►│                                  │                              │
        │                                  │  X-Api-Key  POST api/Sync/core/pull                           │
        │                                  │◄─────────────────────────────────┤                              │
        │                                  │  X-Api-Key  POST api/Sync/core/ack                            │
        │                                  ├─────────────────────────────────►│  SP_ApplyPersonSync          │
        │                                  │                                  ├─────────────────────────────►│
        │                                  │                                  │                              │
        │                                  │  X-Api-Key  POST api/Sync/core/push   (API is built)           │
        │                                  │◄ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─ ─│  (service never calls it)   │
```

| Hop | Who starts it | Auth | What moves |
| --- | --- | --- | --- |
| Phone → Clinic API | The app, every 5 minutes, on reconnect, 2.5 seconds after a local write, at startup, and from Settings | Bearer access token | Eight Watermelon tables. Pull is changes since `last_pulled_at`. Push is the phone's unsynced rows. |
| Clinic API → sync service | The service, every 30 seconds | `X-Api-Key`, the device key from pairing | Pending outbox rows for persons, patients, and appointments, 250 at a time. |
| Sync service → core | The same cycle | SQL login that may only `EXECUTE` packaged procedures | Persons are written to `TB_Person`. Patients and appointments are handed to `SP_ApplySyncChange`. |
| Sync service → Clinic API | The same cycle, after a non-empty pull | Same API key | Ack: new core ids for creates, and per-row errors. |
| Core → Clinic API → phone | Nobody in these three codebases | The push endpoint expects the same API key | The API can accept 18 tables. Nothing in the sync service reads core changes or calls `core/push`. |

A clinic is a customer GUID. The Clinic API has no customer master table. Every business row carries `customer_id`. The phone keeps one SQLite file per customer, named from that GUID. The sync service is configured for one customer.

## What the mobile app does

Dentrooper360 is an Expo app (SDK 57, React Native 0.86) for a clinician who already has a clinic account. It is offline-first. Schedule, patients, payments, and recalls are read from the local database. The only clinical HTTP calls are mobile pull and mobile push. Login, refresh, pair, clinic switch, and unpair are the other calls.

A clinician can:

- Pair the phone by scanning a QR code (`registration_key` is `customerId|productId`). A phone may be paired to two clinics. A clinic may have three paired devices.
- Sign in with username and password for that clinic, then optionally with biometrics. The app can lock itself on resume (immediate, 5 minutes, or 15 minutes).
- Switch clinics, add a second clinic, remove a clinic, and log out.
- See the schedule as month, week, or day, search appointments, and create, edit, or delete appointments. A new appointment is stored with status `New`. Edit does not change status. Slots outside synced working hours are blocked.
- List, search, create, edit, and delete patients. The form writes name, birth date, gender, phone, email, address, referral source, and VIP. Title, blood type, currency, and profile photo exist on the local row and are left alone by the form. Delete is refused when `balance` is greater than 0. A successful delete also marks that patient's appointments, payments, services, and recalls deleted.
- Read payments (list, search, trend chart) and recalls (list, search, detail). Recall detail can open the patient, open WhatsApp, or start an appointment. That new appointment is not written back onto the recall.
- Change language (English, French, Arabic), theme, schedule defaults, and a Wi-Fi-only sync switch. Settings shows online state, pending local changes, last success, and a manual sync button.

Roles exist on the token (`reception`, `admit`, `admin`, `provider`) and map to a sync scope (`full_clinic` or `provider_panel`). No screen checks that role. The server still filters the pull.

Local tables, schema version 7:

| Local table | What the clinician does with it |
| --- | --- |
| `appointment_types` | Read-only labels and colors. |
| `locations` | Read-only. Used as the appointment location and the default location in Settings. |
| `provider_working_hours` | Read-only. Drives the schedule grid for the signed-in provider. |
| `patients` | Create, edit, soft-delete. |
| `appointments` | Create, edit, soft-delete. Also created from the patient form and from month quick-add. |
| `services` | Shown on the patient. Removed only when the patient is deleted. |
| `payments` | Shown in the payments tab and on the patient. Removed only when the patient is deleted. |
| `recalls` | Shown in the recalls tab. Removed only when the patient is deleted. |

There is no charting, prescription, imaging, inventory, or invoice screen. `persons` is not a local table. Name, gender, title, blood type, and contact fields travel on the patient row. The Clinic API splits them into `persons` and `patients` when the push arrives.

The phone drops `device_api_key` as soon as pairing returns. Later calls use the bearer token only. The sync service cannot learn that key from the app.

## What the Clinic API contains

The mobile backend is a .NET 10 solution: `Clinic.Api`, `Clinic.Application`, `Clinic.Contracts`, `Clinic.Domain`, `Clinic.Infrastructure`, `Clinic.Sync`, and `Clinic.Tests`. It hosts two controllers. There is no patient or appointment REST API. Clinical rows move only through `/api/Sync`.

### Auth, `api/auth`

| Method | Route | Who can call it | Effect |
| --- | --- | --- | --- |
| POST | `api/auth/pair` | Anonymous | Checks the QR registration key. Stores a new device API key hash. Returns `device_api_key` once. Three failures lock the device for 10 minutes. |
| POST | `api/auth/login` | Anonymous | Username and password for one `customer_id`. Optional `device_id` must already be paired. Five failures lock the account for 15 minutes. |
| POST | `api/auth/refresh` | Anonymous | Rotates the refresh token. |
| POST | `api/auth/logout` | Anonymous | Revokes the refresh token in the body. |
| GET | `api/auth/me` | JWT | Current provider. |
| GET | `api/auth/clinics` | JWT | Clinics for this account, optionally limited to clinics this device is paired to. |
| POST | `api/auth/switch-clinic` | JWT | New session for another paired clinic the provider belongs to. |
| POST | `api/auth/unpair-clinic` | JWT | Removes that device pairing. |

The access token carries `customer_id`, provider id, person id, role, `sync_scope`, and `scope_version`. `reception`, `admit`, and `admin` are full-clinic. `provider` is provider-panel. Provider-panel pulls still return every patient, appointment type, and location, and limit working hours, appointments, services, payments, and recalls to that provider.

### Sync, `api/Sync`

| Method | Route | Auth | Direction |
| --- | --- | --- | --- |
| GET | `api/Sync` | Anonymous | Empty 200. No health body. |
| POST | `api/Sync/mobile/pull` | JWT | Clinic database → phone. |
| POST | `api/Sync/mobile/push` | JWT | Phone → clinic database, then an outbox row. |
| POST | `api/Sync/core/push` | `X-Api-Key` | Core → clinic database. Implemented for 18 tables. |
| POST | `api/Sync/core/pull` | `X-Api-Key` | Clinic outbox → caller. Persons, patients, appointments only. |
| POST | `api/Sync/core/ack` | `X-Api-Key` | Caller confirms the pull batch. |

The API key is the device key from `POST api/auth/pair`, sent as `X-Api-Key`. It must match `device_pairings` for the body's `customer_id`. A key for another customer is rejected. Mobile routes require the JWT `customer_id` to match the body.

Responses use `{ success, data, errors }`. Outer property names are camelCase (`customerId`, `batchId`, `changes`). Row fields inside a core payload are snake_case (`mobile_id`, `first_name`). Mobile record fields are snake_case, and mobile dates are Unix milliseconds. Core timestamps are ISO-8601.

### Mobile pull and push

Mobile pull body: `customer_id`, `last_pulled_at`, `schema_version`, optional `migration`, optional `sync_scope`. The server ignores the scope hint and uses clinic membership. `schema_version` is stored and does not select rows. A `migration` block forces a full resend of the named tables or columns.

The server always returns all eight phone tables, chosen by `LastModifiedAt` after `last_pulled_at` for that customer. There is no page size. A row with `deleted_at` is a delete id. A row created after an epoch cursor is a create. Everything else is an update, including a row the same phone just created.

Mobile push writes the live tables, then inserts or merges `mobile_sync_outbox` rows at status `Pending`. Client ids are kept. Patients and appointments are GUIDs. The other six phone tables use string ids. A create of an existing id is applied as an update, and an update of a missing id is applied as a create. Delete sets `deleted_at`. If the live row was modified after `last_pulled_at`, the whole push returns 409 and the batch is rolled back.

A patient push also creates or updates a `persons` row and enqueues both `Patient` and `Person`. Gender, blood type, title, and currency are resolved from the display text the phone sent. An unknown label is stored as null.

Outbox entity types the push actually records: `AppointmentType`, `Location`, `ProviderWorkingHours`, `Patient`, `Person`, `Appointment`, `Service`, `Payment`, `Recall`.

### Core pull, ack, and push

Core pull claims `Pending` outbox rows whose entity type is person, patient, or appointment. If a batch is already `Processing`, that batch is returned again and the limit is not reapplied. Otherwise up to `limit` rows are claimed (default 250, maximum 1000) and marked `Processing`. An empty claim returns an empty batch id.

Ack loads the `Processing` rows for that batch. `created` writes `core_id` and `last_synced_at` on the live person, patient, or appointment, then marks the outbox row `Completed`. Other rows in the batch, usually updates and deletes, get `last_synced_at` and `Completed`. `errors` mark the outbox `Error`. `conflicts` mark it `Conflict` and leave the live row unchanged. Ack does not bump `LastModifiedAt`, so the phone is not told about the new core id until some later edit.

Core push upserts in dependency order, 250 rows per flush inside a table. String-keyed rows use `{customerGuid}@{coreId}` as the primary key. Persons, patients, and appointments keep the mobile GUID and store `core_id` beside it. Soft delete sets `deleted_at`. `LastModifiedAt` is touched so the next phone pull sees the row.

Core push tables, in apply order: `blood_types`, `genders`, `locations`, `currencies`, `customer_default_currencies`, `titles`, `appointment_types`, `service_statuses`, `payment_methods`, `payment_types`, `persons`, `providers`, `provider_working_hours`, `patients`, `appointments`, `services`, `payments`, `recalls`.

`providers` on that push includes `username` and `password`. The phone never syncs a providers table. The account arrives through login.

### Clinic database tables

Almost every business table has `customer_id`, `created_at`, `updated_at`, `deleted_at`, `last_synced_at`, and `last_modified_at`.

| Group | Tables | How they are reached |
| --- | --- | --- |
| Lookups used by core push | `blood_types`, `genders`, `titles`, `currencies`, `customer_default_currencies`, `payment_methods`, `payment_types`, `service_statuses` | Core push only. The phone sees some of them as text on a patient, payment, or service. |
| Shared reference | `appointment_types`, `locations`, `provider_working_hours` | Core push and mobile pull/push. Core pull does not claim their outbox rows. |
| Accounts | `providers`, `roles`, `provider_clinic_memberships`, `provider_refresh_tokens`, `device_pairings`, `auth_audit_logs` | Auth and core push of providers. `roles` is global and has no customer id. |
| Clinical | `persons`, `patients`, `appointments` | Mobile push (person is derived), core pull, core ack, core push. |
| Clinical, phone-visible, not core-pulled | `services`, `payments`, `recalls` | Mobile pull/push and core push. Outbox rows stay `Pending`. |
| Sync bookkeeping | `mobile_sync_outbox` | Status is `Pending`, `Processing`, `Completed`, `Conflict`, or `Error`. |

## How the sync service speaks to the Clinic API

`ClinicApiClient` has two methods. Base URL comes from `clinicApiUrl` in `C:\ProgramData\Dentrooper360\SyncService\service-config.json`, otherwise `Clinic:BaseUrl`. The key comes from DPAPI file `clinic-api-secret.bin`, otherwise `Clinic:ApiKey`. Customer id comes from `clinicCustomerId`, otherwise the license customer id when that value is a GUID.

| Call | Body the service sends | What it does with the answer |
| --- | --- | --- |
| `POST api/sync/core/pull` | `customer_id`, `tables: ["persons","patients","appointments"]`, `limit: 250` | Persons are mapped and sent to `SP_ApplyPersonSync` as one table-valued batch. Every other key, including patients and appointments, is one `SP_ApplySyncChange` call per row. The raw JSON is `@Payload`. |
| `POST api/sync/core/ack` | `customer_id`, `batch_id`, `created[]` (`table`, `mobile_id`, `core_id`), `errors[]` | The response body is ignored. `conflicts` is omitted. |

Pull request names match the API (`customer_id`, `tables`, `limit`). The response envelope matches too: `success` and `data` bind because the client reads JSON case-insensitively, and `batchId` binds to `BatchId`. An empty batch id skips apply and skips ack. That matches the API's empty-claim behavior.

Person rows accept snake_case or Pascal names and become operations 0, 1, and 2. Patient and appointment rows are not mapped onto `PatientSyncRow` or `AppointmentSyncRow`. The worker reads `mobile_id` and `core_id` and forwards the JSON. `@Operation` on that path is the text `created`, `updated`, or `deleted`.

The installer wizard writes deployment mode, SQL server, database, and the runtime SQL login. It does not write `clinicApiUrl`, `clinicCustomerId`, or `clinic-api-secret.bin`. Until those three are placed by hand, every cycle stops with "Clinic API is not configured." and no HTTP call is made.

## Where each concept stands

| Concept | On the phone | Clinic API | Sync service → core | Core → phone |
| --- | --- | --- | --- | --- |
| Person | Fields live on the patient | Table, outbox, core pull, core push, ack | Written to `TB_Person` | Push endpoint exists. Service never calls it. |
| Patient | Create, edit, delete | Table, outbox, core pull, core push, ack | Requested. Apply procedure is missing from the installer. | Same gap. |
| Appointment | Create, edit, delete. Status stays `New`. | Table, outbox, core pull, core push, ack | Same gap as patients. | Same gap. |
| Appointment type, location, working hours | Read-only, required for a usable schedule | Mobile pull/push and core push. Outbox rows are never claimed. | Not requested. | No reader and no `core/push` call. |
| Service, payment, recall | Read-only, except deletion with the patient | Mobile pull/push and core push. Outbox rows are never claimed. | Not requested. | No reader and no `core/push` call. |
| Gender, title, blood type, currency, payment method, payment type, service status | Text on a patient, payment, or service, when present | Core push only | Not requested. | No reader and no `core/push` call. |
| Provider account | Login and token | Auth tables, plus core push of `providers` | Not a sync entity here | Password and username would travel on `core/push` if a caller sent them. |
| License, SQL login, installer | None | None | Done for on-prem install and for the person procedure | None |

Patient and appointment payloads the API already returns, which the worker does not map:

| Patient field | Appointment field |
| --- | --- |
| `mobile_id`, `core_id`, `created_at`, `updated_at`, `deleted_at` | `mobile_id`, `core_id`, `created_at`, `updated_at`, `deleted_at` |
| `person_id`, `currency_id`, `is_vip`, `file_date`, `referral_source`, `balance` | `provider_id`, `patient_id`, `type_id`, `location_id`, `subject`, `status`, `description`, `start_time`, `end_time` |

Those names already match `dbo.PatientSyncRow` and `dbo.AppointmentSyncRow`. The packaged procedures that accept those types return success and write nothing. The worker never calls them.

## What is left

The phone can be used as a local schedule and patient list. A person created on the phone can reach `TB_Person` once the Clinic API URL, customer id, and device API key are supplied to the service. Everything past that person row is unfinished. The work below is the path from a paired phone to a core database that stays in step with it.

### 1. Provision the Clinic API on the service

The wizard stores SQL access and does not store the Clinic API. The phone discards the only copy of `device_api_key` after pairing. Someone has to put `clinicApiUrl`, `clinicCustomerId`, and the DPAPI secret in `C:\ProgramData\Dentrooper360\SyncService` before the 30-second loop can call pull. That key is the same credential `core/push` will need.

### 2. Finish patients and appointments into the core database

Each cycle already asks for both tables. `ApplyRows` then calls `SP_ApplySyncChange`, which the installer does not create, so a database provisioned by this wizard fails those rows and the ack reports `APPLY_FAILED`.

`SP_ApplyPatientSync` and `SP_ApplyAppointmentSync` are deployed and unused. They echo the input with `Succeeded = 1` and do not insert, update, or delete. The TVPs already have the columns the Clinic API sends.

Left to do:

- Map each patient and appointment JSON object onto the TVP (operation 0, 1, 2, same as persons).
- Replace the echo procedures with real writes against the core patient and appointment tables, including the foreign keys the payload already carries: person, provider, type, and location.
- Return the new core id on create so ack can store it on the clinic row.
- Call those procedures from `SqlSyncChangeApplicator` in batches, the way persons already work.
- Decide what a delete means in core. For persons, delete sets `Active` to 0 and still reports success when the id is missing.

Until lookup and provider rows exist in both databases, an appointment's `provider_id`, `type_id`, and `location_id` have nothing valid to point at. That is item 3.

### 3. Send core changes to the Clinic API

`POST api/Sync/core/push` already upserts 18 tables and stamps `LastModifiedAt`, which is what makes the phone pull see them. The sync service has no query against core, no change cursor, and no push method on `IClinicApiClient`.

Without that hop, the phone's appointment-type list, locations, and working hours stay empty unless some other process fills the Clinic API. Gender, title, and blood type on a new patient resolve only when those lookup rows are already in the clinic database. An unknown label is stored as null.

A complete core-to-phone pass has to follow the API's order: lookups, locations, currencies, titles, appointment types, statuses, payment methods and types, persons, providers, working hours, patients, appointments, services, payments, recalls. Reference rows use `{customerGuid}@{coreId}`. Persons, patients, and appointments use the mobile GUID plus `core_id`.

This is also the only way services, payments, and recalls that were entered in core can appear on the phone. The phone does not create them.

### 4. Decide the fate of the other outbox rows

Mobile push enqueues locations, appointment types, working hours, services, payments, and recalls. Core pull's claimant filters to person, patient, and appointment, so the rest stay `Pending` forever. Deleting a patient on the phone tombstones the linked payments, services, and recalls, and those tombstones sit in the same queue.

Either core pull and the sync service grow those entity types, with core procedures and ack support, or mobile push stops enqueueing rows the core path will never claim. The phone UI treats the extra tables as server-owned, so the second choice matches how the app behaves today, except for the patient-delete cascade.

### 5. Make ack and retry safe past persons

Ack already replays a `Processing` batch, which covers a crash before ack. Persons are safe to replay because create checks `Mobile_ID`. Patient and appointment writes need the same guard once they exist.

The worker reports row failures as `errors` and never sends `conflicts`. The API can mark an outbox row `Conflict` and attach a `core_payload`. The phone, on 409, pulls once and pushes the same local rows again. There is no screen for choosing a side. A core row that changed after the phone's last pull needs a defined winner before appointments are writable in both places.

Ack does not change `LastModifiedAt`. The phone therefore does not learn the new `core_id`. That is fine while the phone keeps using its own GUID. It becomes a problem if a later core push expects the phone to echo `core_id`.

### 6. Service behavior the architecture describes and the process does not run

From `docs/Synchronization-Service-Architecture.md`, still absent in this repository:

| Described | In the process today |
| --- | --- |
| Cloud, many tenants, one process, isolated connections and locks | Cloud logs one line and waits until Windows stops the service. |
| License grace period when the license store is down | On-prem checks once at startup. Failure to read the license waits for a restart. Cloud does not check. |
| Persistent sync run, cursor, and resume | The run id is a memory GUID. Restart pulls again. |
| Several batches per cycle until the queue is drained | One pull of 250, then a 30-second wait. |
| Stored run history and a local management GUI over IPC | Windows event log only. No pipe, no status API. |
| Push and pull inside the sync engine | Pull and ack only. `NoOpSyncEngine` exists and is not registered. |

The in-memory customer lock is enough for one on-prem process. It does not survive a second instance or a restart mid-batch. The API's `Processing` replay is what actually protects the batch.

### 7. Phone work that changes the sync contract

These are product gaps. Each one changes what the outbox will contain once it is built.

- Payments, services, and recalls have no create or edit screen. A recall booked from the detail sheet does not set `appointment_id`.
- Appointment status cannot be changed. There is no check-in, complete, or cancel short of delete.
- The UI does not apply `full_clinic` versus `provider_panel`. The server does.
- Sync of a clinic that is not on screen is unimplemented. Unpair wipes the local file after a best-effort sync and does not push a second wave of tombstones.
- Conflict handling is one automatic retry. The user is not asked.
- Warm-clinic eviction is off unless `EXPO_PUBLIC_FLAG_WARM_LRU_DEMOTE` is set. Evicting a clinic under the active token would push the wrong customer's rows, so that flag has to stay tied to a clinic-scoped token.

### Practical order

1. Put the Clinic API URL, customer id, and device API key on the installed service, and confirm a person created on the phone lands in `TB_Person` and comes back acked.
2. Implement real patient and appointment procedures, map the payloads, and return core ids.
3. Add core-to-clinic push, starting with lookups, locations, appointment types, providers, and working hours, so the phone's schedule and patient form have data to attach.
4. Push patients, appointments, services, payments, and recalls from core, then pull the phone and confirm the four tabs fill.
5. Either extend core pull to the outbox types the phone already writes, or stop writing outbox rows core will never read. Include the patient-delete cascade in that choice.
6. Add conflict rules, a stored run record, and the cloud/tenant and GUI work from the architecture document when more than one clinic must run in one process.
