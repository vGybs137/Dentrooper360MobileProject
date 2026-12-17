# System Architecture Assessment

Status: A02 provisionally accepted, pending the section 20 reconciliation. No implementation authorization. Standardization of the frontend and sync service is committed and is not formally accepted.

| Field | Value |
| --- | --- |
| Earlier product read | `4a0e7d3a8a49087fafd01791fc3cc04519b993b4` |
| Revalidation commits | Frontend `3497d55bd159ac95921a51ee137f35d44e20ed5c`. Sync service `e93c9e659d5be5d7cd9882c9b323a52b9681e920`. |
| Combined evidence tree | `68744ca37f1e3bac847ba84758dd8faec91fdaf5`, which contains both product commits and the A02 documents. |
| Assessment date | 2026-12-17 |
| Authority | A00 adopted and A01 accepted. A02 is provisionally accepted subject to section 20. |
| Requirements used | [requirements-register.md](requirements-register.md) REQ-024 through REQ-076, including the sub-identifiers. Section 20 corrects pairing, rejection feedback, photo storage, and compliance labels. It does not replace unaffected sections. |
| Not done | Source-file review (A05–A07), dependency assessment (A03), standards review (A04), builds, tests, installs, SQL execution. |

Conclusions are `verified` when read from this baseline, `inferred` when the code strongly implies them, `provisional` when concurrent standardization can change them, and `blocked` when a REQ-Q item decides the outcome. Recommendations are not approved work.

## 1. Disposition summary

The three-application shape is a defensible fit for a permanent Core companion: Core stays the clinical system, a cloud API serves phones, and a Windows agent is the only component that touches Core. That topology should stay.

The sync and security design is wider than the confirmed clinical write scope. Mobile can push eight tables, including entities the product says are view-only. Patient deletion is enforced only on the device. Pairing today asks CRM to validate a customer and product, then applies device caps the product has not decided. Core remains the authority for whether a device may pair. That does not, by itself, bar CRM from an entitlement or verification role. Cloud and Core do not share one delete representation. The API first-sync receipt is process-local. Whether a lost receipt can double-apply a batch is unverified.

| ID | Disposition | Confidence | Blocker |
| --- | --- | --- | --- |
| [REC-AUD-0001](#rec-aud-0001) | Retain the three runtimes and the cloud replica. | high | Hosting permanence is still REQ-Q-003. The topology does not depend on IIS. |
| [REC-AUD-0002](#rec-aud-0002) | Standardize ownership: Core is the clinical system of record and wins conflicts. The cloud database is a replica and an outbox. The device is an offline cache that shows its own edit until Core accepts or rejects it. | high | Dependent rollback is still REQ-Q-031. |
| [REC-AUD-0003](#rec-aud-0003) | Redesign the mobile write set to appointments and patients. | medium | Person-row ownership and the exact delete rule are open (REQ-Q-020). |
| [REC-AUD-0004](#rec-aud-0004) | Remediate deletion so the server enforces non-destructive, conditional patient delete. | high | Exact eligibility conditions are unconfirmed (REQ-033, REQ-Q-020). |
| [REC-AUD-0005](#rec-aud-0005) | Keep Core as the pairing authority and a Core-generated QR as the pairing input. Do not remove CRM until its job is known. REC-AUD-0015 is the same recommendation and is not a second change. | high | QR format, lifetime, and replay protection stay open (REQ-Q-027). Device caps stay undecided (REQ-030). |
| [REC-AUD-0006](#rec-aud-0006) | Remediate the shared Clinic API key fallback on a multi-customer sync host only if the maintainer rejects that fallback. | medium | Revalidated at `e93c9e6`. The resolver still falls back. REQ-Q-006 remains the policy question. |
| [REC-AUD-0007](#rec-aud-0007) | Redesign ambient tenant context to an explicit context after cleanup. | medium | Revalidated. The committed engine is `ClinicSyncEngine`. Ambient context is unchanged. Standardization is not formally accepted. |
| [REC-AUD-0008](#rec-aud-0008) | Retain the SQL package as the Core boundary until Core offers a supported API. | medium | A06 must still read every handwritten script. Protection is not an exemption. |
| [REC-AUD-0009](#rec-aud-0009) | Standardize on the API wire contract as the compatibility source. Keep the cleanup ban on a shared assembly. | medium | None for the direction. Timing is after cleanup. |
| [REC-AUD-0010](#rec-aud-0010) | History. REC-AUD-0013 now states the checkpoint property without requiring one storage mechanism. Replay safety is unverified. | — | Kept as history. |
| [REC-AUD-0011](#rec-aud-0011) | Defer general notifications, reminders, and dashboards. Do not defer Core-rejection feedback. That obligation is REC-AUD-0014 and REQ-044. | high | Channel and sender for the future feature stay REQ-Q-022. |
| [REC-AUD-0012](#rec-aud-0012) | Retain exclusion of documents, charting, prescriptions, treatment planning, and patient communication. | high | None. |

## 2. Context the assessment uses

```mermaid
flowchart TB
  subgraph clinic [Clinic]
    Core[(Core SQL Server)]
    Agent[Sync service]
    Agent --> Core
  end
  subgraph publicnet [Reachable by phones]
    Api[Clinic.Api]
    Cloud[(Cloud SQL Server)]
    Api --> Cloud
  end
  Phone[Mobile app]
  Crm[CRM]
  Phone -->|HTTPS| Api
  Agent -->|HTTPS| Api
  Api -->|customer validate| Crm
```

REQ-024 and REQ-025 say Dentrooper 360 is a permanent companion. It gives mobile access to clinical information and selected operations. It does not replace Core. REQ-031 fixes the write set: appointments and patients are editable; payments, recalls, photos, services, and provider schedules are view-only. REQ-028 requires multi-clinic switching. REQ-032 forbids permanent clinical deletes. REQ-027 says there is no separate mobile subscription. REQ-029 puts commercial entitlement and pairing authorization on Core.

Original rationale for the current layering is unknown before the 2026-12-13 cleanup decisions (ARC-001, DEC-001, SS-DEC-001). Those decisions say to keep the shape. They are not a product requirement. R01 is the product requirement, and it agrees with keeping Core and a separate companion.

## 3. Containers and deployment

Verified from project files and `backend-api/deploy/windows-server-2022.md`.

| Container | Where it runs | Talks to |
| --- | --- | --- |
| Core | Clinic SQL Server. Source is not in this repo. | Sync service only, through installed procedures. |
| Sync service | Windows Service on the clinic host, or one cloud host for many tenants. | Core SQL, Clinic API, local Manager over a named pipe. |
| Clinic.Api | IIS, .NET 9, SQL Server on the same documented machine. | Cloud SQL, CRM, mobile and sync clients. |
| Mobile app | Android and iOS. | Clinic API only. |
| Manager and Wizard | Windows UI beside the service. | Service control, ProgramData, SQL provisioning. Not on the clinical data path after install. |

The public name in the deploy guide is `https://mobile.dentrooper.com`. CI does not deploy.

**Why this is justified.** Phones are not on the clinic LAN for the whole day, and Core is a SQL database with no HTTP API in this repo. A cloud replica plus a site agent is the smallest split that gives off-site, offline-capable access without opening SQL to the internet. A phone that talked only to Core would fail REQ-019 and the offline cache. Folding the API into the sync service would put a public endpoint on the clinic network or force every clinic to host its own API. That is more operational surface, not less.

**What is not justified by the product.** The .NET 9 versus .NET 10 split, IIS specifically, and co-located SQL are current decisions (REQ-006, REQ-I-010). They are not required by R01–R03. A03 can challenge the host. A02 does not recommend moving off IIS while REQ-Q-003 is open.

**Failure modes.** The agent is a single bridge. If it stops, the cloud copy goes stale and mobile edits of appointments and patients sit in the outbox. If the API stops, neither phones nor the agent can sync. CRM downtime currently fails customer validation closed (REQ-I-011), which also blocks pairing.

**Alternative considered and not recommended now.** One database shared by Core and the API. It would remove the replica and the SQL package. It conflicts with clinic-hosted Core, offline phones, and the public API. Migration cost is a rewrite of ownership. Rejected for the confirmed requirements.

### REC-AUD-0001

Retain the three runtimes and the cloud replica. Confidence: high. Hard gates: pass for security and correctness of not exposing Core SQL to devices. Migration: none. Reversibility: not relevant. Host technology remains provisional.

## 4. Data ownership

```mermaid
flowchart LR
  Core[(Core clinical rows)]
  Cloud[(Cloud replica and outbox)]
  Device[(Device cache)]
  Core -->|first sync and incremental push| Cloud
  Cloud -->|pull and ack for persons patients appointments| Core
  Cloud -->|mobile pull| Device
  Device -->|mobile push| Cloud
```

| Data | Authoritative system | Replica | Verified gap |
| --- | --- | --- | --- |
| Clinical rows that exist in Core | Core, by REQ-024 | Cloud SQL, then the device | Cloud-to-Core apply exists only for persons, patients, and appointments (`02`–`04` SQL, `CorePullTableMap`). |
| Appointment and patient edits made on the phone | Core, after a successful apply. Until then the device holds the unsynced edit. | Cloud outbox `mobile_sync_outbox` | Apply uses Core deactivate semantics, not the cloud `DeletedAt` column directly. |
| Payments, recalls, services, photos, working hours | Core for the clinical record. Mobile is view-only (REQ-031). | Cloud and device | The mobile push API still accepts writes for all eight tables. |
| Pairing and refresh tokens | Cloud API | Device SecureStore | Core is not consulted. See section 8. |
| Entitlement | Required to be Core (REQ-029) | CRM is what the API calls | Unresolved whether CRM speaks for Core (REQ-Q-019). |
| Sync checkpoints and tenant files | Sync service ProgramData | None | Run history for Manager is in process memory. |

REQ-Q-001 is partly answered. Core is the system of record for clinical data. The device is authoritative only for edits that have not yet been accepted. The rule when Core and the device both change the same row is still unknown.

Conflict detection that does exist is local to one hop:

- Mobile push rejects an update when `LastModifiedAt` is newer than `lastPulledSince` (`MobilePushConflictHelper`, lines 8–16). That is last-write rejection against the cloud row, not a merge, and not a comparison with Core.
- Core ack stores conflict and error issues on the outbox (`CoreAckSyncOrchestrator.ApplyIssue`). The worker sends those issues. This covers only the pull tables.
- A later Core push can overwrite the cloud row. Nothing in the assessed path stops that push from restoring a payment or service the device tombstoned, because those tombstones are not applied to Core.

### REC-AUD-0002

Standardize this ownership in the architecture documents and in later sync work. Do not add a second clinical store. Confidence: high for the ownership statement. The conflict policy is blocked. Simplest alternative, rejected: treat the cloud database as the system of record. That would make 360 a replacement, which REQ-024 forbids. Operational cost of the replica is the sync agent and the lag. That cost is the price of the companion model.

## 5. Synchronization

Baseline engine type is `ClinicPullSyncEngine`. The working tree deletes that file and adds `ClinicSyncEngine`. Order below is the committed engine and is provisional.

One tenant run: establish a Clinic session, enter the ambient tenant scope, first sync if the checkpoint is incomplete, start person photos without waiting, pull, ack when pull has changes, then push unless pull or ack stopped the run. A failed first sync does not skip the incremental pass. The license check is in the scheduler, before the engine.

```mermaid
sequenceDiagram
  participant Phone
  participant Api as Clinic.Api
  participant Agent as Sync service
  participant Core
  Phone->>Phone: Create appointment offline
  Phone->>Api: Mobile push
  Api->>Api: Outbox row, conflict check
  Agent->>Api: Core pull
  Api-->>Agent: Appointment change
  Agent->>Core: Apply procedure
  Agent->>Api: Core ack
  Agent->>Api: Core push of other Core changes
  Api-->>Phone: Later mobile pull
```

| Stage | What is durable | Failure |
| --- | --- | --- |
| First sync | Cloud rows if the transaction commits. Receipt of the batch id is a static `ConcurrentDictionary` (`FirstSyncBatchReceipts`, `CoreSyncService` lines 118–145). | Process recycle after commit and before `Remember` loses the receipt. Whether the bulk upsert makes the replay safe was not proven in A02. |
| Incremental Core push | Core outbox table and triggers in the SQL package, then cloud rows. | `customer_default_currencies` is named and not claimed (ISSUE-028). |
| Cloud to Core | `mobile_sync_outbox`, then Core procedures, then ack. | Ack failure stops the run. A missing batch returns `ACK_BATCH_NOT_FOUND`. |
| Photos | File checkpoint. HTTP batch to `persons` bytes. | Background task does not hold the tenant lock (ISSUE-029). Provisional. |
| Mobile pull/push | WatermelonDB local sync, then cloud. | Background sync swallows errors (ISSUE-040). |

Retries are not one policy. EF enables SQL retry for the API. The first-sync transaction is called with `retryOnFailure: false`. The worker has its own run loop. Mobile background sync retries on a later trigger and hides the failure.

Idempotency is partial. First sync has a process-local receipt. Mobile push uses client ids and conflict checks. Core apply procedures are written as mapped upserts and deactivations, which is the right direction for a replay, but A02 did not execute them.

Recovery text in the committed sync architecture says the service keeps state needed to resume interrupted work. The code resumes first sync and photos from files, and does not resume a half-acked pull from a durable run log. Manager history is `InMemorySyncStatusStore`.

### REC-AUD-0010

Superseded for durability by REC-AUD-0013 and REQ-049. The following paragraph is the earlier conclusion and is no longer the recommendation.

Do not add a durable receipt store as an architecture change until A05 shows that replaying a committed first-sync batch double-applies or corrupts rows. The in-memory receipt is a convenience for a client timeout inside one process. It is not, by itself, evidence that retries are unsafe. Confidence: medium. If replay is unsafe, the disposition becomes remediate, and the store must survive an IIS recycle. REQ-Q-012 remains open for Manager history. That history is operational, not clinical, so losing it does not fail the hard gate.

## 6. Mobile write scope

`synchronize.ts` pushes the whole Watermelon change set. The API mobile push registry includes appointment types, locations, working hours, patients, appointments, services, payments, and recalls. REQ-031 allows device writes for appointments and patients only.

`deletePatientAndRelated` (`mobile-app/src/helpers/patients/deletePatient.ts`) blocks a positive `balance`, then `prepareMarkAsDeleted` on the patient and on linked appointments, payments, services, and recalls. It does not consult services, payments, or recalls as separate eligibility rules. Those tombstones are pushed. Only patient, person, and appointment deletes have a Core apply path. Payment, service, and recall tombstones stop in the cloud. The next Core push of those tables can put the desktop rows back.

View screens for payments, recalls, and services match REQ-031. The protocol and the delete helper do not.

Appointment create, update, and delete exist on the device and have a Core apply path. That part matches the required scope. Provider working hours and photos are inbound from Core and are displayed. The API still has mobile push handlers for working hours.

### REC-AUD-0003

Redesign the mobile write contract so the device and the API accept mutations only for appointments and patients, plus the person fields those patient writes require. Pull the other entities. Do not push them. Confidence: medium, because REQ-Q-020 may require the device to send a delete intent that mentions related rows without tombstoning them as independent edits. Simplest alternative, rejected: leave the eight-table push and rely on the UI. A sync client can still upload a tombstone, and the UI delete already does. Migration: contract change for the push payload, conditional under EP-012. Reversibility: the extra handlers can remain unused, which is safer than deleting them before consumers are proven absent.

## 7. Deletion lifecycle

REQ-032: clinical deletion must not permanently delete database records. REQ-033: patient eligibility depends on balances, services, payments, and recalls. The exact conditions are unconfirmed.

Three representations exist:

| Boundary | Delete behavior | Evidence |
| --- | --- | --- |
| Device | Watermelon tombstone. Hidden from queries. Row remains until sync compaction. | `prepareMarkAsDeleted` |
| Cloud | `DeletedAt` / `DeletedByProviderId` on the auditable entity. `MobilePushAudit.StampDelete` sets them. `StampUpdate` clears them. | `MobilePushAudit` |
| Core patient apply | Does not `DELETE` the patient. Calls `sp_Deactivate_Patient` and requires both Patient and Person `Active = 0`. Refuses if another active patient shares the person. | `02_SP_ApplyPatientSync.sql` lines 330–374 |

The Core procedure matches the non-destructive requirement for patients better than a SQL `DELETE` would. The cloud column and the device tombstone are also non-destructive. They are not the same state machine. A cloud `DeletedAt` becomes a Core deactivation only if pull and apply succeed. Person deactivation is a Core rule the device does not show.

Eligibility is only on the client, and only `balance > 0`. The API patient push repository does not apply that rule. A modified client, or a delete that races a new payment, can mark the patient deleted in the cloud. Core may then reject deactivation (`53214` shared person, or a failed `sp_Deactivate_Patient`). The ack path records the conflict. The device policy and the Core policy can disagree.

### REC-AUD-0004

Remediate so the API enforces non-destructive delete and the eligibility rule, and so Core remains the last acceptance of a patient deactivation. Do not implement a rule until REQ-Q-020 names the conditions. Confidence: high that client-only enforcement fails the correctness gate. The current positive-balance check can stay as a UX hint. It is not the control. Alternative, rejected: trust the device because the UI already checks balance. That misses services, payments, and recalls, and it misses any client that does not use that helper.

## 8. Pairing, entitlement, and trust

```mermaid
flowchart TB
  Phone[Device]
  Api[Clinic.Api]
  Crm[CRM]
  Core[(Core license and clinical data)]
  Agent[Sync service]
  Phone -->|pair with customer and product id| Api
  Api -->|GET validate| Crm
  Api -->|device JWT if CRM accepts| Phone
  Agent -->|SP_GetLicenseData| Core
  Agent -->|sync only if license allows| Api
  Phone -.->|no path| Core
```

Verified pairing path (`DevicePairingService.PairAsync`):

1. Reject a locked device and a missing customer id.
2. Call CRM `GET /api/customers/validate` with customer id and product id.
3. If CRM is not valid, return 403. Transport failures in the CRM client become an invalid result (ISSUE-015).
4. Enforce `MaxCustomersPerDevice = 2` and `MaxDevicesPerCustomer = 3` (`DevicePairingDefaults`).
5. Store a hashed device API key and issue a device session.

There is no call to Core, to the sync service, or to `SP_GetLicenseData` on this path. The sync service later refuses to run a tenant when the Core license cannot be validated. A device can therefore pair and read the cloud replica while the agent will not refresh that replica.

REQ-029 says unauthorized devices must not pair, and that Core makes that decision. REQ-030 says device and provider limits are undecided. The constants 2 and 3 are an implementation decision, not a confirmed limit. REQ-027 says there is no separate mobile subscription. The agent license check matches that, if it is the Core license. The pairing check does not use it.

Login remains `[Authorize]`. The client restores a session before posting login. That is compatible with "no anonymous sync" (REQ-004). It is a separate question from who may pair.

`IsPermissionAllowed` still returns true for any authenticated principal. REQ-Q-017 is open. R01–R03 do not require a permission catalog. Provider-panel scope exists in code. Whether a provider may see only their own appointments is not a confirmed requirement.

### REC-AUD-0005

Redesign pairing so the entitlement decision REQ-029 assigns to Core is the one that issues a device session. Confidence: low, because the channel is blocked.

Credible options, none selected:

| Option | Fit | Cost |
| --- | --- | --- |
| Treat CRM as Core's commercial authority, and document that. | Fits if the maintainer confirms REQ-Q-019. Smallest change. | Remove or stop treating 2 and 3 as product limits until REQ-030 is decided. |
| Require a Core license or an explicit device grant before pairing. | Fits the words of REQ-029 if CRM is not Core. | The API does not have a Core connection. The agent would have to attest, or Core would need an API. High migration cost. |
| Keep CRM plus the hardcoded caps. | Fails REQ-030 and may fail REQ-029. | None. Rejected as the target. |

Do not remove the caps in cleanup. They are behavior. Do not add a second license product. That would violate REQ-027.

### REC-AUD-0006

On a sync host that serves more than one customer, a fallback to the host `Clinic:ApiKey` lets a tenant without its own secret authenticate as the host. That fails tenant isolation if those tenants are different customers. Committed `Tenant-Registry.md` already forbids the fallback. `TenantClinicSettingsResolver` implements it. SS-DEC-011 keeps it until policy is verified. The resolver file is dirty, so this finding is provisional.

Recommendation: remediate cloud multi-customer hosts to require the tenant secret. Keep a host key only for a single-tenant on-prem install if that install has no per-tenant secret. Confidence: medium. Blocked on REQ-Q-006 and on REQ-Q-021 (whether several clinics are one tenant or many). Hard gate: security. Do not weaken the check to make configuration easier.

## 9. Tenancy and clinic isolation

Two different "multi" ideas are both present.

| Idea | Mechanism | Matches |
| --- | --- | --- |
| One customer, several clinics on one phone | Pairing rows per customer, one SQLCipher database per clinic, switch and unpair APIs. | REQ-028, if each clinic is a customer id. |
| One sync process, many Core databases | `tenants.json`, per-tenant lock, max 4 concurrent runs. | A deployment choice. REQ-Q-021 does not say this is required. |

Cloud rows are filtered by customer id on the sync and auth paths that were sampled in A01. This assessment did not re-audit every query. ISSUE-006 still notes some provider updates by id only. That remains a defect record, not an A02 fix.

Tenant execution on the agent is `TenantRuntimeAccessor` (`AsyncLocal`). SS-DEC-002 keeps it for cleanup and prefers an explicit context later. Photo sync starts work that later reads SQL through that ambient scope. If the scope is gone when the background read runs, that tenant's photos fail. That is suspected (ISSUE-029), and the engine type is being renamed, so it is provisional.

### REC-AUD-0007

After cleanup, replace ambient tenant flow with an explicit context argument on work that can outlive the run, including photos. Do not do it inside the active standardization rename. Confidence: medium. Alternative, retain ambient: acceptable only if a test shows the background read still sees the right tenant under concurrent runs. That test was not run. Migration risk is a tenant mix-up, which is a hard-gate failure, so the change needs a characterization test before it ships. Reversibility: high if the behavior is preserved.

## 10. Contracts

The API owns `Clinic.Contracts`. The sync worker owns a second copy of the Clinic HTTP models and must not reference the API project (SS-DEC-013, REQ-009). The mobile app owns a third copy in TypeScript. Paths are duplicated (`api/sync/...` versus the controller route `api/Sync`). Conventional routing is case-insensitive. That was not executed against IIS.

This duplication is how the companion integrates today. It is also how the three copies drift. EP-004 wants one definition of a shared contract. EP-012 wants that contract stable. A shared assembly would couple a `net10.0` Windows service to a `net9.0` API project and is forbidden during cleanup.

### REC-AUD-0009

Make `Clinic.Contracts` and the published HTTP behavior the compatibility source. Keep consumer models in the sync service and the app, and lock them with contract tests that already exist in direction. Do not add a shared project or a code generator during cleanup. Confidence: medium. A generator is a credible later simplification. It is not justified until the write set in REC-AUD-0003 is stable, or the generator would freeze the wrong payload. Migration cost of a generator is moderate and reversible. Copy-paste drift is the ongoing cost of doing nothing.

## 11. Persistence

| Store | Role under the confirmed scope | Disposition |
| --- | --- | --- |
| Core SQL | System of record. | Untouchable except through the SQL package. |
| Cloud SQL via EF Core | Replica, outbox, pairing, tokens, audit. | Retain. Thin domain (DEC-001) is compatible with a replica. A rich domain model is not required for this scope. |
| WatermelonDB schema 7, SQLCipher on device | Offline cache and the outbox for allowed edits. | Retain the local database. The table set can stay for view-only entities. |
| Person photo bytes | View-only images (REQ-031). | Retain in SQL until volume says otherwise (REQ-Q-004). An object store is extra infrastructure. |
| ProgramData, DPAPI | Tenant configuration and secrets. | Retain. It is the agent's configuration store, not a clinical store. |

Schema migrations and the 52 handwritten SQL scripts are protected so cleanup does not edit them. That protection is not an assessment exemption. A02 judged the package's role. A06 must read each script for behavior, grants, and mismatch with REQ-031 and REQ-032. `02_SP_ApplyPatientSync.sql` was read for the delete branch only.

### REC-AUD-0008

Retain the SQL package as the Core integration boundary. A Core HTTP API would be simpler for the agent only if Core actually offers one. No such API is in this repo, and inventing one inside 360 would not change Core. Confidence: medium. A06 may still recommend splitting or repairing individual scripts. Those recommendations must not be implemented under the audit alone.

## 12. Reliability and operations

The install path is a Burn bundle, an MSI, a Windows Service, and a Wizard that applies the SQL package in filename order at version 10. That is a large installer for what is, in product terms, a bridge. It is justified while Core integration is SQL executed on the clinic instance with a restricted login. Manager is a local admin console over a named pipe. It does not sync. That split is sound.

Operational gaps that matter to the companion, without repeating known-issue text:

- Stale cloud data is not visible as a single health signal. `GET api/Sync` returns an empty success and has no documented caller (REQ-Q-016).
- License denial stops the agent and does not, by itself, stop paired phones from using the last cloud copy.
- First-sync and photo checkpoints are files. Run history is not.
- Rate limits default to 30, 600, and 30 per minute in `ClinicRateLimiter`. They are not confirmed capacity targets.

Scale, offline duration, lag, availability, support capacity, and budget are still REQ-Q-004, REQ-Q-005, and REQ-Q-015. No numerical score is assigned. Qualitatively, one API plus one agent process with a concurrency cap of 4 is a small deployment. It is enough until a real clinic count exists. It is not evidence that the design will hold for a large hosted fleet. The in-memory receipt and the in-memory run history are the first pieces that break when the process recycles, not the SQL replica.

Windows-only packaging matches a clinic-installed agent. It is a poor fit if the agent must later run beside a non-Windows Core. REQ-Q-014 is open. A02 does not recommend a cross-platform rewrite.

## 13. Future and excluded scope

REQ-034 names notifications, reminders, dashboards, and statistics as future. Nothing in the current API is a notification service. Dashboards can be queries over the cloud replica once lag is acceptable. Push notifications need a sender, a device channel, and a decision about whether Core or the API owns the event. Building that channel now would violate EP-005.

REQ-035 excludes documents, dental charting, treatment planning, prescriptions, and patient communication. The assessed routes and tables do not implement those products. No speculative module for them was found in the controller surface. That is the right amount of architecture.

### REC-AUD-0011

Defer notifications and dashboards. The replica is a sufficient place for later statistics. Do not add a message bus or a notification port in advance. Confidence: high.

### REC-AUD-0012

Retain the exclusion. Do not reserve extension points for charting, documents, prescriptions, or messaging. Confidence: high.

## 14. Decision notes

These rows are the evaluation-framework record. Evidence is in the sections above. Original rationale is unknown unless a 2026-12-13 decision or `CUTOVER.md` states it.

| Decision | Current approach | Requirement | Complexity | Recommendation |
| --- | --- | --- | --- | --- |
| ARC-001 three apps, duplicated contracts | Separate deployables, three contract copies. | REQ-024, REQ-009 | Justified as deployables. The third contract copy is only justified as a cleanup constraint. | REC-AUD-0001, REC-AUD-0009 |
| ARC-004 photos in SQL | `persons` byte column. | REQ-031 view-only | Justified until volume is known. | Retain. Revisit in A03 only if storage cost is challenged. |
| ARC-005 SQL package | Procedures installed into Core. | REQ-024, Core has no API here | Justified. | REC-AUD-0008 |
| ARC-006 asymmetric sync sets | 18-table Core push, 3-table pull, 8-table mobile sync. | REQ-031 | The extra mobile write tables are not justified. | REC-AUD-0003 |
| ARC-007 local database | WatermelonDB per clinic. | Offline companion, REQ-028 | Justified. Library choice is an A03 question. | Retain the local replica. |
| ARC-008 CRM validate | Pairing and verify-customer. | REQ-029 if CRM is not Core | Not justified as the final entitlement design until REQ-Q-019. | REC-AUD-0005 |
| ARC-011 in-memory receipts and history | Process dictionaries. | Correctness of retries, REQ-Q-012 | Receipt is a narrow timeout aid. History is not clinical. | REC-AUD-0010 |
| ARC-012 login requires a principal | `[Authorize]` on login. | REQ-004 | Justified for no anonymous sync. | Retain. |
| DEC-001 thin domain | EF entities in Infrastructure. | Replica, not a second domain. | Justified. A domain model would duplicate Core. | Retain. |
| SS-DEC-001 role split | Sync, Worker, Management, Manager, Wizard, Installer. | Install and operate the agent. | Justified. Do not reshape it into the API's layers. | Retain. |
| SS-DEC-002 ambient tenant | `AsyncLocal`. | Isolation under concurrency. | Weak for work that outlives the scope. | REC-AUD-0007 |
| SS-DEC-011 API key fallback | Host key if tenant secret is missing. | Tenant isolation, REQ-001 | Not justified for multi-customer cloud. | REC-AUD-0006 |
| FE-DEC-016 state libraries | Local DB, Query, Zustand. | Offline plus server session. | Justified as responsibilities. Packages are A03. | Retain the split. |

## 15. Revalidation after standardization

The working tree had on the order of 300 status lines during this assessment, including the sync engine rename and mobile UI and auth edits. Re-read these before treating the related conclusions as stable:

- `ClinicPullSyncEngine` versus `ClinicSyncEngine`, first-sync type names, and photo `Start` versus `StartAsync`.
- `TenantClinicSettingsResolver` and `Program.cs`.
- `Synchronization-Service-Architecture.md` and `Tenant-Registry.md`, which are dirty and were not used as the behavior source.
- `mobile-app/src/security/MODULE.md` and the dirty auth helpers. Pairing and delete citations above are from files that were not in that dirty set at assessment time. Confirm they were not edited later.

Protected handwritten SQL remains obligatory review material for A06. A02 read the patient-apply delete branch only.

## 17. Reassessment after R04–R15

Confirmed the same day, after the first A02 draft. Evidence is still the committed tree at `4a0e7d3` unless a path is marked provisional. No benchmark was run. No Core database was contacted. R04.02 forbids that, and it is recorded as REQ-042.

### 17.1 What changed in the conclusions

| Topic | Earlier A02 position | Position after R04–R15 |
| --- | --- | --- |
| Conflict | Open. | Core wins (REQ-043). Rejected mobile edits revert and the user is told (REQ-044). Delivery failure is retried, not reverted. |
| Pairing | Maybe CRM. | Core decides whether a device may pair, using a Core-generated QR (REQ-059). CRM may still take part in commercial checks or in verifying that authorization. CRM's actual job is not established. |
| Checkpoints | Defer a durable receipt until replay looks unsafe. | Resume from the last safely committed checkpoint is mandatory (REQ-049). |
| Permissions | RBAC was optional. | The session inherits Core permissions (REQ-060). |
| Hosting | IIS and co-located SQL were only a runbook. | Windows Server cloud VPS, API and SQL Server colocated at first, SQL Server kept (REQ-070). |
| Scale and time | No numbers. | REQ-046, REQ-054, REQ-058, REQ-069, REQ-075. They are targets, not measured results. |
| Sync service | Retained as the bridge. | Explicitly acceptable (REQ-041), including on-premises and hosted Core (REQ-040). |

### 17.2 Compliance against the new requirements

| Requirement | Verdict | Evidence |
| --- | --- | --- |
| REQ-041 separate sync service | Meets | Windows service plus cloud API. |
| REQ-038 procedure boundary | Meets in form | Worker uses stored procedures. Core source is absent. |
| REQ-039 do not alter Core tables | Not fully verified | The package adds integration procedures, a push outbox, and triggers. Whether any script alters a pre-existing Core table was not read script by script. A06 still owes that read. |
| REQ-043 Core wins | Does not meet | Mobile push compares `LastModifiedAt` with `lastPulledSince` (`MobilePushConflictHelper`). That is a cloud-row check, not a Core decision. There is no user-visible revert of a Core rejection. |
| REQ-044 notify on rejection | Does not meet | Ack stores conflict codes on the outbox. No mobile notification path was found. |
| REQ-046 five minutes end to end | Unknown | The agent default interval is 2 minutes. That does not prove the phone-to-Core or Core-to-phone path finishes in five minutes at 100,000 patients. |
| REQ-047 auto and manual | Meets in part | Agent schedule and IPC `TriggerSync`. Mobile settings can start a sync. Background failures are swallowed (ISSUE-040). |
| REQ-048 full data before first use | Unknown | First sync exists. Nothing reviewed here blocks clinical screens until it finishes. Photos are a separate question (REQ-Q-032). |
| REQ-049 resume from a safely committed checkpoint | Conditional | The agent first-sync state is a file written with a temporary file and `File.Replace` (`FileCoreFirstSyncStateStore`). That survives a process restart. The API receipt is process memory (`FirstSyncBatchReceipts`). REQ-049 does not name a table or a file. Losing the receipt fails the requirement only if a retry then applies a committed batch unsafely. That replay behavior is unverified. |
| REQ-050 status and last success | Meets in part | `syncStatusStore` keeps `lastSuccessfulSyncAt`. A full status model for every failure was not reviewed. |
| REQ-051 configurable history window | Does not meet | No such setting was found. |
| REQ-052 agent independent of phones | Meets | The service loop does not wait for a handset. |
| REQ-053 offline clinical use | Meets in form | Local database and local appointment and patient writes. Not executed on a device. |
| REQ-054 seven-day offline auth | Unknown | `Jwt:RefreshTokenLifetimeDays` is 7 in committed appsettings. That is not proof the app stops clinical use after seven days offline, or that the clock cannot be moved. |
| REQ-055 offline clinic switch | Unknown | Switching exists. `ClinicDatabaseManager` can return `blocked_unsynced`. Whether a lack of network alone blocks a switch was not traced. |
| REQ-056 keep pending edits | Meets for restart. Unknown for warnings. | WatermelonDB holds unsynced rows. Some paths refuse to drop a clinic that still has unsynced changes. A warning copy was not reviewed. |
| REQ-059 Core QR and Core passwords | Unverified for the QR rule. Verified for the current pair path. | The scanner still posts `customer_id` and `product_id`. `DevicePairingService.PairAsync` calls CRM `ValidateAsync` and then the caps in `DevicePairingDefaults`. No Core signature check was found. Password checks still accept Core hash forms (REQ-005). Whether the posted ids are a Core-generated QR is not proven. CRM's call is not, by itself, a violation. |
| REQ-060 Core permissions | Does not meet | `IsPermissionAllowed` returns true for any authenticated principal. |
| REQ-061 revocation | Unverified for the connected case | `AuthService.UnpairClinicAsync` removes the pairing and revokes the active session refresh family when the active clinic is removed. No server-to-device push was found. REQ-061 does not require push. Whether an already issued access token is rejected on the next call was not traced. |
| REQ-062 encryption | Meets in part | HTTPS is the release default. SQLCipher on the phone. Cloud SQL and Core disk encryption are not in source. |
| REQ-064 auth audit | Meets in part | `auth_audit_logs` and pairing events. Failures can be swallowed (ISSUE-010). Clinical audit is correctly absent. |
| REQ-065 root and jailbreak | Does not meet | No such check under `mobile-app/src`. |
| REQ-066 capture control | Does not match the split | `PrivacyShield` can block Android capture for the whole app when the user preference is on, and it blurs the iOS app switcher. It is not limited to sensitive screens, and it is optional. It is not absolute. |
| REQ-067 recheck session on reconnect | Unknown | `connectivitySync` calls sync on reconnect. A dedicated authorization check before that call was not confirmed. |
| REQ-069 performance | Unknown | No benchmark in this phase. |
| REQ-070 Windows VPS and SQL Server | Meets the engine and the OS family | Deploy doc is Windows Server and SQL Server on one machine. It names IIS and a .NET 9 bundle, which R11 does not require and does not forbid. Provider and size are open. |
| REQ-072 store distribution and gated release | Does not meet the release gate | CI verifies. It does not deploy. No store pipeline is in the repo. Rollback is not described in the workflows. |
| REQ-073 minimum supported version | Does not meet | No version-floor check was found on reconnect. |
| REQ-075 availability, RTO, and RPO | Unverified. The rehearsal choice leaves them unproven. | No backup or timed restore is in the repo. One server is not evidence that a one-hour restore is impossible. It is evidence that the target depends on a backup design the interview left open. REC-AUD-0017 challenges rehearsal-only-on-failure and does not change it. |
| REQ-042 Core SQL ban | Process gap | Not in root or project `AGENTS.md`. This phase ran no Core SQL. |

### 17.3 Cross-requirement risks

1. **One server and a one-hour restore.** REQ-070 and REQ-058 want one vertically scaled Windows server. REQ-075 wants one-hour RTO and RPO. Those can coexist if backups exist and a restore has been timed. They do not coexist with an untested backup. The confirmed rehearsal policy makes the RTO and RPO an assumption. Recommendation REC-AUD-0017. Core clinical rows can be rebuilt from Core. Pending mobile edits, pairings, and sync checkpoints cannot. The RPO has to say which of those the one hour covers. Today it says "before reconciliation" and does not split them.

2. **Offline edits and Core authority.** The device must apply patient and appointment edits immediately (REQ-043, REQ-053) and then lose them if Core says no (REQ-044). The current conflict check never asks Core. A child edit made after a parent edit can be left behind if only the parent is reverted. That case is REQ-Q-031 and is blocked. The direction is still: optimistic local commit, Core as the later judge, explicit revert, no silent drop.

3. **Seven days offline and revocation.** A stolen device keeps a local copy until unpair, revocation, or the seven-day cap. Connected revocation cannot reach it until reconnect. That is what REQ-061 says. It is a real exposure, not a defect in the requirement. The implementation does not yet enforce the cap or a reconnect check.

4. **Clinical data and an unnamed regime.** REQ-062 and REQ-064 can be built without naming a statute. Data residency (REQ-Q-034) and retention cannot. Do not pick a region or a retention period.

5. **Entry-level phones and 100,000 patients.** REQ-069's search and navigation targets are credible only with indexes and bounded queries. Source inspection cannot pass them. The targets stay. Compliance stays unknown.

6. **Five minutes and battery.** REQ-046 is end to end. The two-minute agent poll is a mechanism, not the measurement. Pushing the poll faster to chase the target would fight the battery preference in REQ-069. Measure first. Mobile OS suspension is REQ-Q-033. No background guarantee is claimed.

7. **A small team and 24/7 operations.** REQ-074 expects 2–5 developers. REQ-075 expects 24/7 support and a full telemetry stack. Those fit if the on-call roster is the same people and the tools stay cheap (REQ-076). They do not fit a paid enterprise APM suite with no budget. REC-AUD-0018 prefers Windows and IIS facilities already implied by REQ-070.

8. **Mandatory updates and pending edits.** REQ-073 blocks sync when the client is too old. REQ-056 says pending edits survive. A forced upgrade must not be the path that drops the queue. The rollout design has to upgrade first and sync second. The transition length is REQ-Q-030.

9. **Shared server and fairness.** One database and one API for up to 1,000 customers, with no clinic cap, will let a 100,000-patient first sync crowd out a five-user clinic. REQ-058 forbids significant degradation and does not define it (REQ-Q-026). The agent's concurrency cap of 4 is a fairness control for Core runs, not for API request latency. Interactive work over bulk work is also REQ-069.

10. **Reliability and an open budget.** REQ-075 is mandatory. REQ-076 says money is undecided and free tools win after the mandatory bar. A second hot site is not justified. A backup that can be restored inside an hour is the minimum that gives the RTO a chance. Cost comparison belongs in A03, without a fake budget.

11. **Screen capture.** Android and iOS can block capture or blur the app switcher. They cannot promise that an external camera, a rooted device, or a desktop mirroring session will fail. REQ-065 and REQ-066 already say the control is not absolute. The current shield is app-wide and optional, so it both over-blocks the schedule and under-enforces clinical screens.

### 17.4 Recommendations added or revised

| ID | Recommendation | Confidence |
| --- | --- | --- |
| REC-AUD-0013 | Resume from the last safely committed checkpoint, and retry until success or a definitive Core rejection. Do not treat one storage technology as the requirement. | high that the property is required. Medium that the current pieces do not yet prove it. Replay safety is unknown. |
| REC-AUD-0014 | After Core rejects a mobile edit, revert that edit, tell the user, and define which dependent edits follow it. Do not treat a timeout as a rejection. | high on the gap. Design of dependents is blocked (REQ-Q-031). |
| REC-AUD-0015 | Consolidated into REC-AUD-0005. Do not read the earlier text as an order to remove CRM. | — |
| REC-AUD-0016 | Enforce the provider's Core permissions on mobile sync and clinical actions. Do not drop `LastModifiedAt`, actor, or sync diagnostics because clinical audit is deferred. | high |
| REC-AUD-0017 | Keep one Windows server. Do not add a second site on this evidence. Do challenge rehearsal-only-on-failure: an untested backup cannot be shown to meet a one-hour RTO. Recommend a scheduled restore drill against a non-production copy. The maintainer's current choice stands until they change it. | high |
| REC-AUD-0018 | Add health, lag, failure, and last-success signals for the API and the agent before buying an APM product. Use what Windows already provides unless a gap remains. | medium |
| REC-AUD-0019 | Compare SQL Server, filesystem, and external object storage for patient photos. Do not select one on current evidence. Colocation of the API and database does not forbid external photo storage. | low for any selection. The comparison itself is recorded in section 20. |
| REC-AUD-0020 | On reconnect, refuse sync when the session is dead or the client is below the minimum version, and keep the pending queue intact. | medium |
| REC-AUD-0021 | Block rooted and jailbroken devices at pairing and at resume, and apply capture blocking to the sensitive screens only, once REQ-Q-028 names them. State the platform limits in the product. | high that the root check is missing. Medium on the capture split. |

Simpler alternatives that were rejected: drop offline writes so Core never has to reject them (breaks REQ-053); let the cloud row win because it is easier (breaks REQ-043). Removing CRM was also rejected, because its responsibility is not known.

### REC-AUD-0013

Current approach: agent file state for first sync, an API dictionary for a first-sync batch id, and a mobile queue in the local database. The dictionary comment says a client timeout in the same process should not write the batch twice. That is a verified purpose. It is not a requirement to add a database table. REQ-049 requires a safely committed resume point and retry until success or definitive rejection. It does not name the medium.

Strength: the handset queue and the agent file survive process death. Weakness: after an API recycle the dictionary is empty. Failure mode, conditional: a retry double-applies if the upsert is not idempotent. If the upsert is idempotent, the lost receipt is an operational gap, not a clinical one. Migration to a durable receipt is justified only after that replay question is answered. Effort is moderate if a new cloud table is then required, and small if the existing write is already safe. Security gate is conditional on that answer. Cost is no new vendor either way.

### REC-AUD-0015

Consolidated into REC-AUD-0005. The paragraph below is the earlier recommendation and is not active.

Current approach: QR text becomes `customer_id` and `product_id`, then CRM `validate`, then local caps. REQ-059 requires the QR to be produced by Core and to be the authorization. A QR that merely carries ids is not that control, and replay protection is unspecified (REQ-Q-027).

Alternative, rejected: call the existing CRM route from the sync service and treat that as Core. The maintainer assigned pairing to a Core-generated QR, not to CRM. The sync service's later license check does not stop a bad pair.

Migration risk: clinics must be able to print or show the QR from Core. Core source is not here, so the QR format has to be specified with the maintainer before the API changes. That is a breaking contract (EP-012) and needs its own approval.

### REC-AUD-0017

Retain the single server. A hot standby would add recurring cost against REQ-076 and is not required by the numbers in REQ-058. The challenged decision is the rehearsal rule inside REQ-075. Safer alternative: restore a backup onto a throwaway database on a schedule and record the elapsed time. That does not change the one-server production topology. Leaving the rule as it is means the one-hour RTO is unverified until the first real outage, which is the worst time to learn the backup does not work.

Data the one hour does not get back from Core: unsynced phone edits, device pairings, refresh tokens, and sync checkpoints. Say that in the operational design. Do not pretend a Core rebuild covers them.

## 18. Readiness for A03

A03 is not started. The proposed scope is in section 20. Implementing any REC-AUD item is not authorized.

## 19. Governance discrepancy

REQ-042 is not in root `AGENTS.md` or `sync-service/AGENTS.md`. The text in section 20 is the proposed addition. It was not applied.

These audit headers still say Proposed after A00 adoption (AUD-DEC-007). They were not edited:

- `docs/audit/audit-protocol.md` — "Proposed for adoption."
- `docs/audit/audit-plan.md` — "Proposed governance package; adoption requires maintainer confirmation."
- `docs/audit/evaluation-framework.md` — "Proposed methodology."

`docs/audit/assessment-standards.md` has no status line. The adoption record remains AUD-DEC-007.

## 20. Maintainer reconciliation

Recorded after provisional acceptance of `68744ca37f1e3bac847ba84758dd8faec91fdaf5`. This section corrects the points the maintainer named. Unaffected assessments in sections 3 through 16 stay as written.

### 20.1 Baseline

| Evidence | Commit | What was checked |
| --- | --- | --- |
| Combined tree | `68744ca37f1e3bac847ba84758dd8faec91fdaf5` | Audit documents plus the product commits below. |
| Frontend standardization | `3497d55bd159ac95921a51ee137f35d44e20ed5c` | Mobile diffs that A02 cited, and the Wizard files in that commit. |
| Sync standardization | `e93c9e659d5be5d7cd9882c9b323a52b9681e920` | Engine, first-sync state store, clinic credential resolver, tenant registry document. |
| Backend | Unchanged since `4a0e7d3a8a49087fafd01791fc3cc04519b993b4` | `git diff` of `backend-api` between that commit and `68744ca` is empty. Pairing, conflict checks, permissions, and `FirstSyncBatchReceipts` were not re-opened as new code. |

The frontend commit moves 25 Sync Service Wizard files into `Presentation/Forms` and `Presentation/Pages`. Those diffs are renames with no content change. They do not change install behavior or the SQL package.

`ClinicPullSyncEngine` is now `ClinicSyncEngine`. The committed run order is unchanged: first sync when the file state is incomplete, un-awaited person photos after that flag is complete, then pull, conditional ack, and conditional push. `FileCoreFirstSyncStateStore` still writes a temporary file and replaces the state file. `TenantClinicSettingsResolver` still uses the tenant DPAPI secret and otherwise host `Clinic:ApiKey`. `Tenant-Registry.md` now describes that fallback as current behavior and labels a tenant-only key as intended policy, not current behavior (ISSUE-023). The earlier document contradiction is closed. REQ-Q-006 is not.

Mobile `pairPayload.ts` changed import paths only. `httpClient.ts` was a re-export and was removed. Bearer attachment remains in `httpClientInterceptors.ts`. `security/MODULE.md` now maps the committed paths. `PrivacyShield` and `deletePatientAndRelated` were not in either commit.

Standardization closure is still pending. These commits are evidence. They are not a formal acceptance of the standardized ecosystem.

Findings not re-opened, because the cited code did not change or the change was a rename: topology (REC-AUD-0001), Core-wins ownership (REC-AUD-0002), mobile write scope (REC-AUD-0003), clinical delete (REC-AUD-0004), wire contracts (REC-AUD-0009), SQL package retention (REC-AUD-0008), excluded product scope (REC-AUD-0012), permission stub (REC-AUD-0016), root detection (REC-AUD-0021), and the version-floor gap (REC-AUD-0020).

### 20.2 Pairing authority

Five responsibilities stay separate:

| Responsibility | Requirement | What the code does | What is not decided |
| --- | --- | --- | --- |
| Commercial entitlement | Core is responsible (REQ-029). | `DevicePairingService.PairAsync` calls `ICrmCustomerValidationClient.ValidateAsync` before it writes a pairing. | Whether that CRM call is Core's entitlement check, a duplicate, or something else. |
| Core-issued pairing authorization | Core decides that a device may pair, and the input is a Core-generated QR (REQ-059). | The app posts `customer_id` and `product_id`. No Core signature or Core procedure was found on the pair path. | QR format, how Core's authorization is carried, lifetime, and replay protection (REQ-Q-027). |
| Device registration | A successful pair is stored by this product. | Pairing rows and the caps in `DevicePairingDefaults` (2 customers per device, 3 devices per customer). | The caps are not a requirement (REQ-030). |
| Provider authentication | Existing Core provider credentials (REQ-059). | Login accepts the Core hash forms in REQ-005. | Unchanged. |
| Clinical permissions | Inherit Core permissions (REQ-060). | `IsPermissionAllowed` returns true for any authenticated principal. | The Core catalog is REQ-Q-017. |

REC-AUD-0005 is the active recommendation. REC-AUD-0015 is the same subject and is closed as a duplicate. History stays in the decision register.

Current approach: CRM validation, then local caps, then a device session. Original rationale for the CRM call: not documented. Inferred, and labeled as inference: it was used as a customer-validity gate.

Requirement link: REQ-029 and REQ-059 assign authority to Core and require a Core-generated QR. They do not say CRM must be absent. Removing CRM without knowing whether it is the commercial check would drop a control that may still be required.

Alternatives:

| Option | Security | Correctness | Compatibility | Operational cost | Note |
| --- | --- | --- | --- | --- | --- |
| Keep CRM in a role the maintainer names, and add a Core-issued pairing check. | strong if both jobs are explicit | strong | The pair contract changes only if the QR payload changes. | adequate | Recommended direction. Blocked on the QR questions and on CRM's job. |
| Remove CRM now. | unknown | weak until its job is known | Breaks any clinic that depends on that validate call. | adequate | Rejected. |
| Treat the current CRM call as sufficient Core authorization. | weak | fails the QR sentence in REQ-059 if the payload is only two ids | none | low | Rejected as the end state. It remains the verified implementation. |

Recommendation: standardize the five responsibilities. Do not delete the CRM client in this recommendation. Confidence high on the split. Confidence low on what CRM does today beyond the HTTP validate call. Migration waits on REQ-Q-027. Verification: a pair fixture with a Core-issued authorization, a fixture CRM rejects, and a replay of the same QR. No product change is authorized.

### 20.3 Rejection feedback and future notifications

REQ-034 and REC-AUD-0011 defer general notifications, reminders, dashboards, and statistics. REQ-044 requires the user to be told when Core definitively rejects a mobile edit. That feedback is current. It is not the future notification product. REC-AUD-0014 carries it. A timeout or a dropped connection stays a retry (REQ-049), not a rejection notice.

Verified behavior: Core ack can store conflict codes on the outbox. No mobile path was found that reverts the local row and shows that outcome. That gap is verified noncompliance with REQ-044's user-visible result. The channel used to show it is not mandated.

### 20.4 Photo storage

REQ-071 requires an evaluation. It does not choose a store. REQ-070 colocates the API and SQL Server at first and keeps SQL Server for the database. It does not forbid a photo store outside that database. Current implementation, verified: `Person.ProfilePhoto` is `byte[]` on the person row. The phone keeps a local copy after sync. No volume measurement exists (REQ-Q-032 is still open).

| Criterion | SQL Server column (current) | Filesystem on the Windows server | External object storage |
| --- | --- | --- | --- |
| Security | Same access boundary as the clinical row. Encryption at rest is the database's, which is not shown in source. | A second ACL and backup identity. Easy to expose if the directory is shared. | A third party or a second credential. Meets REQ-062 only if the bucket and the transfer are encrypted and access is tenant-scoped. |
| Performance | Large rows compete with clinical queries on the one server. | Clinical queries avoid the bytes. The API still reads files on that server. | Off the database. Adds a network hop. Unmeasured. |
| Backup consistency | One backup can include the row and the bytes. | The file and the row can diverge unless the backup is coordinated. | The object and the row can diverge. RPO then has two copies. |
| Operational complexity | No extra component. | Directory layout, permissions, and restore drills. | Account, lifecycle, and a failure mode the API does not have today. |
| Offline synchronization | The phone still needs a copy. The server medium does not remove that. | Same. | Same. Initial sync still has to deliver or deliberately skip bytes (REQ-Q-032). |
| Recurring cost | Included in the SQL Server host. | Disk on the same VPS. | A recurring fee unless the chosen service is free. REQ-076 prefers free after mandatory requirements. |
| Migration | None. | Copy bytes out and keep the row key. Reversible if the column remains until cutover. | Same, plus a vendor exit. Higher effort. |

No option is selected. Confidence in a selection is low. The missing evidence is photo volume per clinic, whether initial sync must include photos, and the backup design. A03 may compare client libraries. It should not pick the store.

### 20.5 Compliance labels

Labels used from here on:

- Verified noncompliance: the code contradicts a confirmed requirement, and the missing behavior is not an unspecified mechanism.
- Verified implementation behavior: the code does this. It is not automatically a pass or a fail.
- Suspected architectural risk: a plausible failure without a measured occurrence.
- Unverified compliance: the requirement may already be met, and this review did not prove it.
- Conditional conclusion: the verdict depends on an open question or on an unread path.
- Unresolved requirement: the interview left it open.

| Topic | Label | Statement |
| --- | --- | --- |
| Eight-table mobile push of view-only entities, and client-only patient-delete eligibility | Verified noncompliance | REQ-031 and REQ-033. Unchanged. The predicate itself is unresolved (REQ-Q-020). |
| Core conflict check is a cloud timestamp compare, and the user is not told of a rejection | Verified noncompliance | REQ-043 and REQ-044. Dependent rollback is unresolved (REQ-Q-031). |
| Permission stub | Verified noncompliance | REQ-060. |
| No root or jailbreak check | Verified noncompliance | REQ-065. Not an absolute control even after it exists. |
| API first-sync receipt | Verified implementation behavior | Process-local dictionary. |
| Replay after that receipt is lost | Unverified | Conditional failure of REQ-049 only if re-applying the batch is unsafe. A durable table is not mandated. |
| Agent first-sync file | Verified implementation behavior | Survives process restart. "Safely committed" relative to the Core transaction was not re-proven in this pass. |
| Connected revocation | Unverified compliance | Unpair deletes the pairing and revokes the active refresh family (`AuthService.UnpairClinicAsync`). Immediate effect on an in-flight access token was not traced. Push is not required by REQ-061. |
| One-hour RTO and RPO on one server | Unverified compliance | Feasibility is unknown, not disproven. Suspected risk: an untested backup misses the hour. The rehearsal rule stands. |
| Cross-tenant contention | Suspected risk | Scheduler cap is 4 (`DefaultMaxConcurrentTenants`). REQ-058 forbids significant degradation and does not define it (REQ-Q-026). The cap is not proof of a violation. |
| Five-minute sync and R10 timings | Unverified compliance | Targets, not measurements. |
| Capture policy | Verified implementation behavior, conditional against REQ-066 | App-wide optional shield. The sensitive-screen list is unresolved (REQ-Q-028). |

### 20.6 Active recommendation records touched here

REC-AUD-0005 is in section 20.2. REC-AUD-0011 now excludes REQ-044. REC-AUD-0013 is in section 17 and does not mandate a store. REC-AUD-0014 remains the rejection-feedback recommendation. Its verification is a Core rejection fixture that restores the local row, tells the user, and leaves a later valid edit in place once REQ-Q-031 names the dependents. Confidence high on the gap. Confidence low on the dependent set. REC-AUD-0015 is inactive. REC-AUD-0019 is the comparison in section 20.4, disposition defer the selection. REC-AUD-0006 and REC-AUD-0007 are revalidated and are not provisional on a dirty tree. REC-AUD-0006 still waits on REQ-Q-006. REC-AUD-0007 still waits on a separate maintainer decision. Accepting cleanup closure does not approve either recommendation and does not resume the audit.

### 20.7 Proposed agent instruction

Recorded on 2026-12-17 in root `AGENTS.md` and `sync-service/AGENTS.md` during final closure preparation. The wording below is the text that was recorded. Maintainer acceptance of `docs/maintenance/final-closure-report.md` is still required before the cleanup protocol is Retired.

```
## Core database safety

This restriction is permanent. Ordinary task authorization cannot bypass it.

Agents must never execute SQL queries or stored procedures against any Core database. This includes production, development, and demonstration databases. It includes read-only SELECT queries, DML, DDL, stored procedure execution, integration tests that connect to Core, and scripts previously approved by the maintainer.

Agents may prepare SQL scripts for maintainer review and may analyze results the maintainer supplies. Only the maintainer executes those scripts against Core.

Use isolated synthetic fixtures, mocks, or non-Core test databases for separately authorized verification.
```

Proposed addition to `sync-service/AGENTS.md`, in the engineering rules, so the project that holds the SQL package states the same ban:

```
Never execute the Wizard SQL package, its stored procedures, or any other SQL against a Core database, including a demonstration database and a read-only query. Reading those script files in the repository is allowed. Preparing a script for the maintainer is allowed. Executing it is not. This restriction is permanent and is not lifted by cleanup tasks or by earlier maintainer approval of a script.
```

### 20.8 Proposed A03 scope

A03 may inventory direct dependencies and the material transitive risks of the retained stack: SQL Server, the separate Windows sync service, WatermelonDB, EF Core, WiX, and the two .NET target frameworks. Judge them against REQ-074's balance of maturity, dependency count, and measurable benefit, and against REQ-076's preference for free tools after mandatory requirements are met.

A03 should not reopen the companion topology, select a photo store, remove CRM, or add a checkpoint table. Photo client libraries may be listed as options under REC-AUD-0019 without a selection. Pairing, permissions, rejection feedback, and operations stay architecture gaps, not library choices.

A03 is suspended under AUD-DEC-011. Accepting this reconciliation does not start it. Resuming A03 requires a later explicit maintainer authorization. The scope above stays as history.
