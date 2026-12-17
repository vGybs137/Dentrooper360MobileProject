# Requirements Register

Status: Reconciled with the completed R01–R15 maintainer interview on 2026-12-17. Earlier A01 and partial-R03 rows are kept. Where a later answer changes an earlier question, the original row stays and the new section states the answer. Implementation behavior is not a requirement.

| Field | Value |
| --- | --- |
| Discovery baseline | `1c77f210efce67a46ec084567cdc450c8c580f3a` |
| Register update | 2026-12-17, A02, against audit commit `4a0e7d3a8a49087fafd01791fc3cc04519b993b4` |
| Owner | Repository maintainer, unless a row names another source |
| Interview | R01–R15 confirmed 2026-12-17. Items the maintainer left undecided stay open. |

## Product requirements confirmed on 2026-12-17

These rows are the maintainer's product statements. They do not replace the engineering constraints in section 1. Where the code differs, the code is not a new requirement. Assessment is in [system-assessment.md](system-assessment.md).

| ID | Statement | Source | Status | Category | Acceptance measure | Workflows |
| --- | --- | --- | --- | --- | --- | --- |
| REQ-024 | Dentrooper 360 is a mobile companion to Dentrooper Core. It must stay complementary and must not try to replace Core. | R01, confirmed 2026-12-17. Wording updated the same day from the earlier "permanent companion" sentence. The meaning is unchanged. | confirmed | mandatory constraint | Core remains the clinical system. | All |
| REQ-025 | The product extends access to clinical information and supported operations through mobile devices. | R01, confirmed 2026-12-17 | confirmed | mandatory constraint | REQ-031 | Mobile |
| REQ-026 | Support existing and future Core customers. | R02 | confirmed | mandatory constraint | Not defined as a migration or edition matrix. | Pairing, sync |
| REQ-027 | There is no separate mobile commercial license. Users may download the application without buying one. | R02, confirmed 2026-12-17 | confirmed | mandatory constraint | No mobile-only product for sale. Download alone does not authorize pairing (REQ-029, REQ-059). | Pairing |
| REQ-028 | A customer may own multiple clinics or branches. The device must be able to switch among them. | R02 and R03 | confirmed | mandatory constraint | Switch changes the active clinic without mixing its data with another clinic. | XFEAT-003 |
| REQ-029 | Commercial entitlement and pairing authorization belong to Core. An unauthorized device must not pair successfully. | R02 | confirmed | mandatory constraint | A device Core has not authorized does not receive a working session. The channel Core uses is REQ-Q-019. | XFEAT-001 |
| REQ-030 | Device and provider entitlement restrictions are not decided. | R02, confirmed as undecided 2026-12-17 | unknown | unresolved question | None. `DevicePairingDefaults` values 2 and 3 are not this requirement. | Pairing |
| REQ-031 | Mobile operations: appointments view/create/update/delete; patients view/create/update and conditional delete; payments and financial information, recalls and follow-ups, patient profile photos, clinical services and treatment history, and provider schedules are view-only. Multi-clinic switching is required. | R03, confirmed 2026-12-17 | confirmed | mandatory constraint | The device does not author view-only entities. Deletes follow REQ-032 and REQ-033. | XFEAT-003 through XFEAT-007 |
| REQ-032 | Clinical deletion must not permanently delete database records. | R03 | confirmed | mandatory constraint | A delete leaves a recoverable or deactivated row in the system of record. | Patients, appointments |
| REQ-033 | Whether a patient may be deleted depends on outstanding balances and on associated services, payments, and recalls. The exact conditions are not confirmed. | R03 | confirmed that a condition exists. The predicate is unknown. | mandatory constraint | Not defined until REQ-Q-020. | Patient delete |
| REQ-034 | Later, not now: notifications and reminders; clinical dashboards and statistics. | R03 future | confirmed as future scope | preference relative to the current release. Not a build obligation. | Not defined. | None in the current architecture |
| REQ-035 | Out of scope: patient documents and attachments, dental charting, treatment planning, prescriptions, and patient communication. | R03 excluded, confirmed 2026-12-17 | confirmed | mandatory constraint | Those capabilities are not part of the product. | None |
| REQ-036 | Do not treat customer, clinic, branch, and tenant as the same concept. | R02, confirmed 2026-12-17 | confirmed | mandatory constraint | Models and documents name the concept they mean. | Tenancy, multi-clinic |
| REQ-037 | Clinical deletion is not local cache eviction, security wipe, or retention disposal. | R03, confirmed 2026-12-17 | confirmed | mandatory constraint | Each path has its own rule. Clinical delete still follows REQ-032. | Delete, unpair, backup |
| REQ-038 | Core source is unavailable. The sync service may read and write Core data only through approved stored procedures. | R04, confirmed 2026-12-17 | confirmed | mandatory constraint | No Core application source in this repo. Worker calls procedures. | XFEAT-006 through XFEAT-011 |
| REQ-039 | Existing Core tables and relationships must not be changed. New integration tables or procedures need maintainer approval. | R04, confirmed 2026-12-17 | confirmed | mandatory constraint | A change to a Core table is a separate approval. The SQL package is the current integration surface. | SQL package |
| REQ-040 | Support on-premises and hosted Core, intermittent connectivity, and the latest Core version. | R04, confirmed 2026-12-17 | confirmed | mandatory constraint | Not defined as a version matrix. "Latest" has no build number here. | Sync service |
| REQ-041 | A separate sync service is acceptable. | R04, confirmed 2026-12-17 | confirmed | current decision | The Windows service may remain a separate deployable. | REC-AUD-0001 |
| REQ-042 | Agents must never execute SQL or stored procedures against any Core database, including production, development, demonstration, read-only queries, and previously approved scripts. Only the maintainer executes those scripts. Ordinary task authorization does not bypass this. | R04.02, confirmed 2026-12-17 | confirmed | mandatory constraint | No agent command connects to a Core instance. | All agent work |
| REQ-043 | Core is authoritative for shared clinical data. A Core modification wins over a conflicting mobile modification. A mobile-originated record is usable on the device before sync finishes. | R05, confirmed 2026-12-17. This answers the conflict half of REQ-Q-001. | confirmed | mandatory constraint | After both sides change one row, the Core value is the one that remains. The device shows its own edit until Core accepts or rejects it. | Sync, offline edits |
| REQ-044 | If Core definitively rejects a change, revert it and tell the affected user. A temporary delivery failure is not a rejection. | R05, confirmed 2026-12-17 | confirmed | mandatory constraint | Rejected edits do not stay as if Core accepted them. Retries continue for delivery failures (REQ-049). | Mobile push, Core ack |
| REQ-045 | Core is the final authority for clinical business rules and for deletion conflicts. The mobile app and the API may validate first. | R05, confirmed 2026-12-17 | confirmed | mandatory constraint | A local check cannot override a Core outcome. | REQ-033, REQ-044 |
| REQ-046 | Under normal connectivity, clinical changes propagate within five minutes, measured end to end, not per hop. | R06, confirmed 2026-12-17. This is a target. It has not been measured. | confirmed | mandatory constraint | A clock from the originating commit to the other system's committed copy, under stated normal conditions. Those conditions are not fully specified. | XFEAT-004 through XFEAT-008 |
| REQ-047 | Synchronization is both automatic and manual. | R06, confirmed 2026-12-17 | confirmed | mandatory constraint | A user can start a sync, and a sync also runs without that action. | Mobile, sync service |
| REQ-048 | All required clinical data is synchronized before the first clinical use. | R06, confirmed 2026-12-17 | confirmed | mandatory constraint | "Required" follows REQ-031. The first-use gate is not defined as a screen. | First sync |
| REQ-049 | An interrupted synchronization resumes from the last safely committed checkpoint. Retry until success or a definitive rejection. | R06, confirmed 2026-12-17. This answers REQ-Q-012 for sync progress. It does not require Manager history to survive a restart. | confirmed | mandatory constraint | A crash after a committed batch does not redo unsafe work and does not skip uncommitted work. | First sync, incremental sync |
| REQ-050 | Show synchronization status and the last successful synchronization time. | R06 and R07, confirmed 2026-12-17 | confirmed | mandatory constraint | The user can see both while online and offline. | Mobile, and the agent for operators |
| REQ-051 | The historical clinical data period is configurable. | R06, confirmed 2026-12-17 | confirmed | mandatory constraint | Some operator can change the period. Default value and who may set it are REQ-Q-023. | First sync |
| REQ-052 | Core-to-remote synchronization does not depend on a phone being in use. | R06, confirmed 2026-12-17 | confirmed | mandatory constraint | The agent runs when no mobile client is connected. | Sync service |
| REQ-053 | Previously synchronized clinical data stays readable offline. Permitted patient and appointment operations work offline. | R07, confirmed 2026-12-17 | confirmed | mandatory constraint | Those operations do not require a live request. | Mobile |
| REQ-054 | Offline authorization lasts at most seven days. Local biometric or device-passcode authentication is supported. | R07, confirmed 2026-12-17 | confirmed | mandatory constraint | After seven days offline, clinical use needs renewal. The clock-start rule is REQ-Q-024. | Session |
| REQ-055 | Clinic switching works offline when that clinic's synchronized data and a valid authorization exist. | R07, confirmed 2026-12-17 | confirmed | mandatory constraint | A missing network is not by itself a reason to block the switch. | REQ-028 |
| REQ-056 | Pending clinical changes survive process death. Warn before an operation that could discard them. Authorization expiry does not delete them. | R07, confirmed 2026-12-17 | confirmed | mandatory constraint | A restart still has the pending edits. An expiry or a warning path does not drop them silently. | Offline queue |
| REQ-057 | Show offline status. Keep local clinical data until the clinic is unpaired or access is revoked. | R07, confirmed 2026-12-17 | confirmed | mandatory constraint | Unpair and revocation are the removal events, not a timer. Pending changes at that moment are REQ-Q-025. | Mobile storage |
| REQ-058 | Plan for 200–500 customers in year one and 1,000 later, 1–5 concurrent mobile users per clinic, and up to 100,000 patients per clinic. No maximum clinic count per customer is defined. The target market is the Middle East. The first deployment is one server, scaled vertically. A heavy tenant must not significantly degrade other clinics. | R08, confirmed 2026-12-17 | confirmed | mandatory constraint | Do not multiply these caps into a fleet total. "Significantly" has no number (REQ-Q-026). | API, sync, mobile |
| REQ-059 | Users authenticate with existing Core provider credentials. Pairing happens only through a Core-generated QR code. | R09, confirmed 2026-12-17. This answers REQ-Q-019: CRM is not the pairing authority. | confirmed | mandatory constraint | A pair request without a Core-generated QR does not succeed. | XFEAT-001, XFEAT-002 |
| REQ-060 | The mobile session inherits Core permissions. | R09, confirmed 2026-12-17. This answers the "should RBAC exist" part of REQ-Q-017. The permission catalog itself is Core's. | confirmed | mandatory constraint | A mobile user cannot do more than Core allows that provider. | Authorization |
| REQ-061 | Revoke access immediately on a connected device. On a disconnected device, revoke at reconnect or when offline authorization expires, whichever comes first. | R09, confirmed 2026-12-17 | confirmed | mandatory constraint | A revoked connected session cannot keep calling the API. Offline data remains until REQ-057's event, subject to the seven-day cap. | Session |
| REQ-062 | Encrypt clinical data in transit and at rest in the persistence environments this product controls. | R09, confirmed 2026-12-17 | confirmed | mandatory constraint | TLS for the public API. Device databases encrypted. Cloud and Core disk encryption is an infrastructure control, not shown in source. | API, mobile, sync |
| REQ-063 | Inactivity timeout is configurable inside security limits. | R09, confirmed 2026-12-17 | confirmed | mandatory constraint | The limits and the default are REQ-Q-027. | Session |
| REQ-064 | Keep security, authentication, and pairing audit records. Comprehensive clinical auditing is deferred. That deferral does not remove modification metadata or sync diagnostics. | R09, confirmed 2026-12-17 | confirmed | mandatory constraint | Auth and pair events are stored. Clinical field history is not required now. | Audit |
| REQ-065 | Block rooted and jailbroken devices. This cannot be absolute. | R09, confirmed 2026-12-17 | confirmed | mandatory constraint | A detected compromised device cannot complete pairing or clinical use. Evasion remains possible. | Mobile |
| REQ-066 | Prevent screenshots, recording, and sharing on sensitive clinical, personal, and financial screens where the platform allows it. Ordinary schedule screens may allow capture. | R09, confirmed 2026-12-17 | confirmed | mandatory constraint | The sensitive-screen list is REQ-Q-028. Platform limits are stated with the control. | Mobile |
| REQ-067 | After reconnection, check session authorization before synchronization continues. | R09, confirmed 2026-12-17 | confirmed | mandatory constraint | A dead or revoked session does not upload on reconnect. | Mobile sync |
| REQ-068 | Formal regulatory obligations are not decided. | R09, confirmed as undecided 2026-12-17. This answers REQ-Q-008's applicability question without naming a regime. | unknown | unresolved question | None until a regime is named. | Security, retention |
| REQ-069 | Performance targets, not measured results: cold start within 1 second excluding initial sync; ordinary navigation within 100 milliseconds; patient search over up to 100,000 local records within 500 milliseconds; local edits visible within 100 milliseconds; ordinary non-bulk API server time P95 within 200 milliseconds at expected load; initial sync has no duration cap but must show progress; entry-level phones; prefer battery and bandwidth without breaking REQ-046; photos load asynchronously; interactive work wins over bulk sync when resources contend. | R10, confirmed 2026-12-17 | confirmed | mandatory constraint | Benchmarks still need a hardware profile and a workload (REQ-Q-029). Source inspection cannot show compliance. | Mobile, API |
| REQ-070 | Host the API on a cloud VPS running Windows Server. Start with the API and its database on that server. Keep SQL Server. Provide separate development, testing, staging, and production environments. Those environments do not have to be four physical servers. | R11, confirmed 2026-12-17. This partly answers REQ-Q-003. IIS, the .NET 9 bundle, the provider, and the machine size remain open. | confirmed | mandatory constraint | Production is a Windows cloud VPS. The database engine stays SQL Server unless the maintainer reopens that constraint. | API hosting |
| REQ-071 | Evaluate alternatives for patient photo storage. | R11, confirmed 2026-12-17 | confirmed | preference | A written comparison. Not an order to leave SQL Server. | Photos |
| REQ-072 | Ship Android only through Google Play and iOS through the public App Store. Internal staff and authorized clinic staff may install the sync service. Sync updates are manual and automatic. Backend deployment is automated in CI/CD after verification and approval. There is no planned-downtime number yet. A failed release can return to the previous working version. Production needs automated tests, staging verification, and explicit maintainer approval. | R12, confirmed 2026-12-17 | confirmed | mandatory constraint | A production change has those gates. Store listings are the only mobile distribution. | Release |
| REQ-073 | The latest published version and the minimum supported version are different. Older compatible mobile and sync versions stay supported for a transition period. Below the minimum, the update is mandatory. An offline client is checked for compatibility on reconnect before sync. The transition length and the emergency security policy are not set. | R12, confirmed 2026-12-17 | confirmed | mandatory constraint | An old client does not sync until the check passes. The period is REQ-Q-030. | Mobile, sync service |
| REQ-074 | Expect 2–5 developers and an indefinite product life. Prefer simplicity, with room for the known future scope. Balance technology maturity, dependency count, and measurable benefits. Document major features, decisions, contracts, and operations. Test by risk: business rules, security, sync, and regressions. Enforce standards with docs and review. Keep the existing automated checks; review them on their own. Upgrade on a schedule. Keep a debt register and pay it down in slices. Agents implement only an approved scope. Breaking changes need their own approval. | R13, confirmed 2026-12-17. The maturity and dependency sentence was confirmed in the interview and is recorded here so it is not dropped. | confirmed | mandatory constraint | Audit implementation is still not authorized. Sub-parts are REQ-074.01 through REQ-074.12. | Engineering |
| REQ-075 | Monthly backend availability 99 percent, excluding agreed maintenance. RTO one hour. RPO one hour before reconciliation. Backup design is undecided. Retention must be configurable. Monitor, trace, and alert. The sync service recovers automatically and escalates repeated failures. Partial failure should leave unrelated functions up. Support is 24/7. Authorized staff get diagnostic history. The maintainer chose to rehearse disaster recovery only when a real failure happens. | R14, confirmed 2026-12-17, including the rehearsal choice. REC-AUD-0017 challenges that choice. It does not change it. | confirmed | mandatory constraint | Availability, RTO, and RPO are targets. They are not measured here. | Operations |
| REQ-076 | Budget and budget growth are undecided. Prefer free tools. Paid tools need a stated benefit. Avoid recurring third-party cost when that still meets the mandatory requirements. Weigh build cost against long-term upkeep. Add capacity when monitoring shows a limit approaching. A replacement is allowed when the long-term benefit covers the move. Support is internal staff and an on-call rotation. Financial monitoring is undecided. | R15, confirmed 2026-12-17 | confirmed | preference, except the mandatory requirements that spending cannot waive | No invented budget number. | A03, operations |

Columns used above: identifier, statement, source, status, classification, acceptance measure, workflows. Dependencies are the REQ cross-references in the statement. Compliance evidence and verification status are in [system-assessment.md](system-assessment.md) sections 17 and 20, not copied into every row.

Status values: `confirmed`, `inferred`, `unknown`. Category values follow the evaluation framework: `mandatory constraint`, `preference`, `current decision`.

The acceptance column is a proposed verification method unless the interview itself stated the measure. It is not an additional confirmed requirement.

## Interview map

Parent identifiers REQ-024 through REQ-076 are unchanged. A sub-identifier is a slice of that parent so it can be verified on its own. It does not add a requirement the interview did not state. Open slices stay unresolved.

| Interview | Parent identifiers |
| --- | --- |
| R01 | REQ-024, REQ-025 |
| R02 | REQ-026, REQ-027, REQ-028, REQ-029, REQ-030, REQ-036 |
| R03 | REQ-031, REQ-032, REQ-033, REQ-034, REQ-035, REQ-037 |
| R04 | REQ-038, REQ-039, REQ-040, REQ-041. R04.02 is REQ-042. |
| R05 | REQ-043, REQ-044, REQ-045 |
| R06 | REQ-046, REQ-047, REQ-048, REQ-049, REQ-050, REQ-051, REQ-052 |
| R07 | REQ-053, REQ-054, REQ-055, REQ-056, REQ-057 |
| R08 | REQ-058 |
| R09 | REQ-059, REQ-060, REQ-061, REQ-062, REQ-063, REQ-064, REQ-065, REQ-066, REQ-067, REQ-068 |
| R10 | REQ-069 and REQ-069.01 through REQ-069.10 |
| R11 | REQ-070, REQ-071 |
| R12 | REQ-072, REQ-073 and their sub-identifiers |
| R13 | REQ-074 and REQ-074.01 through REQ-074.12. Dependency selection is REQ-074.04. |
| R14 | REQ-075 and REQ-075.01 through REQ-075.11 |
| R15 | REQ-076 and REQ-076.01 through REQ-076.10 |

Grouped slices:

| ID | Slice | Status |
| --- | --- | --- |
| REQ-031.01 | Appointments: view, create, update, and delete. | confirmed |
| REQ-031.02 | Patients: view, create, update, and conditional delete. The predicate is REQ-033. | confirmed. Predicate unresolved. |
| REQ-031.03 | Payments and financial information: view only. | confirmed |
| REQ-031.04 | Recalls and follow-ups: view only. | confirmed |
| REQ-031.05 | Patient profile photos: view only. | confirmed |
| REQ-031.06 | Clinical services and treatment history: view only. | confirmed |
| REQ-031.07 | Provider schedules and availability: view only. | confirmed |
| REQ-031.08 | Multi-clinic switching. | confirmed |
| REQ-054.01 | Offline authorization lasts at most seven days. Clock start is REQ-Q-024. | confirmed. Clock unresolved. |
| REQ-054.02 | Local biometric or device-passcode authentication. | confirmed |
| REQ-062.01 | Encrypt clinical data in transit on paths this product controls. | confirmed |
| REQ-062.02 | Encrypt clinical data at rest in persistence this product controls. | confirmed |
| REQ-064.01 | Security, authentication, and pairing audit records are required. | confirmed |
| REQ-064.02 | Comprehensive clinical auditing is deferred. | confirmed as deferred |
| REQ-064.03 | That deferral does not remove modification metadata or sync diagnostics. | confirmed |
| REQ-069.01 | Cold start within one second, excluding initial sync. | confirmed target. Compliance unverified. |
| REQ-069.02 | Ordinary navigation within 100 milliseconds. | confirmed target. Compliance unverified. |
| REQ-069.03 | Patient search across up to 100,000 local records within 500 milliseconds. | confirmed target. Compliance unverified. |
| REQ-069.04 | A local clinical edit is visible within 100 milliseconds. | confirmed target. Compliance unverified. |
| REQ-069.05 | Ordinary non-bulk API server time P95 within 200 milliseconds at expected load. | confirmed target. Compliance unverified. |
| REQ-069.06 | Initial sync has no fixed duration. Progress must be visible. | confirmed |
| REQ-069.07 | Target entry-level phones. The device list is REQ-Q-029. | confirmed target. Hardware unresolved. |
| REQ-069.08 | Prefer battery and bandwidth without breaking REQ-046. | confirmed preference inside a mandatory sync target |
| REQ-069.09 | Load patient photos asynchronously. | confirmed |
| REQ-069.10 | During contention, interactive clinical work wins over bulk sync. | confirmed |
| REQ-072.01 | Android distribution only through Google Play. | confirmed |
| REQ-072.02 | iOS distribution through the public App Store. | confirmed |
| REQ-072.03 | Internal staff and authorized clinic staff may install the sync service. | confirmed |
| REQ-072.04 | Sync service updates are both manual and automatic. | confirmed |
| REQ-072.05 | Backend deployment is automated after verification and approval. | confirmed |
| REQ-072.06 | No planned-downtime number is set. | unresolved |
| REQ-072.07 | A failed release can return to the previous working version. | confirmed |
| REQ-072.08 | Production requires automated tests, staging verification, and explicit maintainer approval. | confirmed |
| REQ-073.01 | Latest published version and minimum supported version are different. | confirmed |
| REQ-073.02 | Older compatible versions stay supported during a transition. | confirmed. Duration is REQ-073.05. |
| REQ-073.03 | Below the minimum, the update is mandatory. | confirmed |
| REQ-073.04 | An offline client is checked for compatibility on reconnect before sync. | confirmed |
| REQ-073.05 | Transition duration. | unresolved. REQ-Q-030. |
| REQ-073.06 | Emergency security update policy. | unresolved. REQ-Q-030. |
| REQ-074.01 | Team of 2–5 developers. | confirmed |
| REQ-074.02 | Indefinite product life. | confirmed |
| REQ-074.03 | Balance simplicity with the known future scope. | confirmed preference |
| REQ-074.04 | Balance technology maturity, dependency count, and measurable benefits. | confirmed preference. This is the dependency-selection rule for later phases. |
| REQ-074.05 | Document major features, decisions, contracts, and operations. | confirmed |
| REQ-074.06 | Risk-based automated tests for business rules, security, sync, and regressions. | confirmed |
| REQ-074.07 | Enforce standards through documentation and review. | confirmed |
| REQ-074.08 | Do not remove existing automated checks because review is manual. | confirmed |
| REQ-074.09 | Scheduled technology upgrades with compatibility verification. Cadence is REQ-Q-035. | confirmed. Cadence unresolved. |
| REQ-074.10 | Prioritized debt register, paid down in slices. Ordering is REQ-Q-035. | confirmed. Ordering unresolved. |
| REQ-074.11 | Agents implement only an approved scope. | confirmed |
| REQ-074.12 | Architectural and breaking changes need separate approval. | confirmed |
| REQ-075.01 | Monthly backend availability 99 percent, excluding agreed maintenance. | confirmed target. Unverified. |
| REQ-075.02 | RTO one hour. | confirmed target. Unverified. |
| REQ-075.03 | RPO one hour, before reconciliation. | confirmed target. Unverified. Which data the hour covers is still the distinction in the system assessment: Core-rebuildable clinical rows are not the same as pending mobile edits, pairings, and sync metadata. |
| REQ-075.04 | Backup design. | unresolved. REQ-Q-036. |
| REQ-075.05 | Backup retention is configurable. Bounds are unresolved. | confirmed that it is configurable. Bounds unresolved. |
| REQ-075.06 | Monitoring, metrics, tracing, and automated alerts. | confirmed |
| REQ-075.07 | The sync service tries to recover and escalates repeated failures. | confirmed |
| REQ-075.08 | Partial failure leaves unrelated functions available where possible. | confirmed |
| REQ-075.09 | Operational support is available 24/7. | confirmed |
| REQ-075.10 | Authorized staff get diagnostic history. | confirmed |
| REQ-075.11 | Disaster-recovery rehearsal happens only during a real failure. | current decision. Challenged by REC-AUD-0017. Not changed. |
| REQ-076.01 | Initial infrastructure budget. | unresolved. REQ-Q-037. |
| REQ-076.02 | Infrastructure budget growth. | unresolved. REQ-Q-037. |
| REQ-076.03 | Prefer free tools. A paid tool needs a stated benefit. | confirmed preference |
| REQ-076.04 | Avoid recurring third-party cost where that still meets mandatory requirements. | confirmed preference |
| REQ-076.05 | Balance initial build cost with long-term maintenance. | confirmed preference |
| REQ-076.06 | Add capacity when monitoring shows a limit approaching. | confirmed |
| REQ-076.07 | A replacement is acceptable when the long-term benefit covers the move. | confirmed |
| REQ-076.08 | Support is existing internal staff and an on-call rotation. Roster is REQ-Q-036. | confirmed. Roster unresolved. |
| REQ-076.09 | Financial monitoring. | unresolved. REQ-Q-037. |
| REQ-076.10 | After mandatory requirements are met, minimize cost. | confirmed preference |

## 1. Confirmed constraints and current decisions

| ID | Statement | Source | Status | Category | Acceptance measure | Workflows |
| --- | --- | --- | --- | --- | --- | --- |
| REQ-001 | Patient, clinic, and financial information must be protected. Authentication, authorization, tenant isolation, least privilege, secret handling, and sensitive-data protection are not optional. | `docs/engineering/principles.md` EP-013. Repeated in root and project `AGENTS.md`. | confirmed | mandatory constraint | Not defined as a control catalog or regulatory mapping. | All three applications |
| REQ-002 | Each business concept has one authoritative owner. Replicas and sync metadata must not become a second source of truth. | EP-011. Clinical ownership is REQ-043. | confirmed | mandatory constraint | Core wins a conflict. The device may show its edit until Core accepts or rejects it. | XFEAT-004 through XFEAT-008 |
| REQ-003 | Routes, payloads, schemas, stored procedures, configuration formats, and installer interfaces are compatibility boundaries. Breaking them requires an explicit decision and a migration. | EP-012. Cleanup rules CL-005 and CL-006. SS-DEC-014. | confirmed for current engineering policy. Audit scope allows recommending breaks later; that is not permission to break them now. | mandatory constraint | Not defined beyond "no silent drift". | API, mobile sync, SQL package, MSI/Burn |
| REQ-004 | Anonymous mobile sync is not supported. | `backend-api/src/Clinic.Application/Security/CUTOVER.md` | confirmed as a documented current rule | current decision | Mobile pull and push require a live pairing (`CUTOVER.md`). No separate test ID was attached in A01. | XFEAT-002, XFEAT-004 |
| REQ-005 | Provider passwords stay in Core/desktop hash forms so desktop and mobile remain interchangeable. Argon2id-wrapped provider passwords are stated as not supported. | `CUTOVER.md` | confirmed as a documented current rule. The desktop product was not inspected. | current decision | Not defined outside that document. | XFEAT-002 |
| REQ-006 | The API stays on `net9.0` because of the server runtime. A .NET 10 migration of the API was rejected. | DEC-011 in `backend-api/docs/maintenance/cleanup-plan.md`. Deploy doc specifies the .NET 9 Hosting Bundle. | confirmed as a current decision and a documented hosting constraint. Permanence is REQ-Q-003. | current decision | API projects target `net9.0`. | API hosting |
| REQ-007 | Android and iOS are the production mobile targets. Existing web code and configuration stay, without a promise of web production support. | FE-DEC-009 | confirmed as an approved direction | current decision | Not defined as a device matrix or store policy. | Mobile |
| REQ-008 | The sync service supports an on-premises single-tenant install and a cloud multi-tenant install, using the same scheduler. A tenant must not be given another tenant's configuration or database. | Committed `sync-service/docs/Synchronization-Service-Architecture.md` deployment section (on-prem and cloud). Isolation also follows REQ-001 and sync `AGENTS.md`. The stronger sentence in the working-copy architecture file needs a committed-line re-check because that file is dirty. | confirmed for the two deployment models. Isolation is confirmed as policy; the proof is not this inventory. | current decision | Not defined as a tenant-count or penetration test. | XFEAT-010, XFEAT-011, XFEAT-012 |
| REQ-009 | Clinic HTTP contracts used by the sync service stay in the Worker. Do not add a reference to `backend-api` `Clinic.Contracts` or a new shared contracts assembly during cleanup. | SS-DEC-013. Sync engineering architecture. | confirmed as a current decision. Original reason for duplicated DTOs: unknown. | current decision | No project reference from sync-service to backend-api. | XFEAT-006, XFEAT-007, XFEAT-009 |
| REQ-010 | Public backend transport contracts belong in `Clinic.Contracts`. Internal sync execution types stay in `Clinic.Sync`. | DEC-002. Backend architecture section 3. | confirmed as a cleanup decision, conditional on compatibility checks | current decision | Wire names and status codes unchanged when types move. | API |
| REQ-011 | Core push may discover repositories by a narrow assembly scan. Other DI registrations stay explicit. | DEC-006 | confirmed | current decision | Missing or ambiguous push repository implementations fail fast. Behavior was not re-run. | XFEAT-006 |
| REQ-012 | Domain stays thin. EF entities stay in Infrastructure. Do not add a rich domain model, mediator, or microservice split for consistency. | DEC-001. Backend architecture section 1. | confirmed as an approved direction. Pre-approval rationale: unknown. | current decision | Not defined. | API |
| REQ-013 | The sync service keeps a role split: Sync coordinates, Worker executes, Management administers, Manager is the UI, Wizard installs, Installer and Bundle package. Do not reshape it into the backend's layering for uniformity. | SS-DEC-001. Sync engineering architecture. | confirmed | current decision | Project graph matches the architecture diagram. A full reference check was not repeated file by file. | Sync service |
| REQ-014 | Ambient `TenantRuntimeAccessor` stays for cleanup. An explicit tenant context is a later design, not current behavior. | SS-DEC-002 | confirmed | current decision | Not defined. | XFEAT-006, XFEAT-008 |
| REQ-015 | Host Clinic credential fallback stays until tenant-credential policy is verified. | SS-DEC-011. At `e93c9e6`, `Tenant-Registry.md` describes the fallback as current behavior and the stricter rule as intended policy. | confirmed as the cleanup decision. The policy question is still REQ-Q-006. | current decision | Not defined. | XFEAT-009, cloud tenants |
| REQ-016 | WatermelonDB, TanStack Query, Zustand, React context, local state, and Reanimated keep their current jobs. Clinical rows are not copied into Zustand as a second store. | FE-DEC-016. Mobile architecture section 3. | confirmed as an approved direction. Original library selection rationale: unknown. | current decision | Not defined. | Mobile |
| REQ-017 | SecureStore stays. Splitting secrets from preferences requires a later migration plan. | FE-DEC-012 | confirmed | current decision | Not defined. | Mobile session and settings |
| REQ-018 | NativeWind, semantic tokens, and current visuals stay. | FE-DEC-017 | confirmed | current decision | Visual equivalence is required before UI structural edits (FE-DEC-019). | Mobile UI |
| REQ-019 | Release mobile builds call a public HTTPS API. The documented default origin is `https://mobile.dentrooper.com`. | `backend-api/deploy/windows-server-2022.md` section 8. Mobile security module and `app.json` cleartext settings. The security module file is dirty; confirm the committed wording. | confirmed for the deploy doc and app config that were not dirty | current decision | Release ignores non-public `EXPO_PUBLIC_API_URL` values, as described by the deploy doc. Not re-tested. | Mobile to API |
| REQ-020 | Installer identity, SQL script order, ProgramData paths, IPC names, and sync payload names are operational contracts. | Sync engineering architecture section 4. SS-DEC-014. | confirmed | mandatory constraint for cleanup. Long-term necessity of each name is not separately justified in a product requirement. | Not defined as a compatibility test suite beyond existing contract tests. | XFEAT-011, XFEAT-012 |
| REQ-021 | Sync service targets remain on .NET 10, including the Windows TFMs, and the WiX toolchain stays. The API's .NET 9 rule does not apply to this service. | Sync engineering architecture section 4. Project files. | confirmed | current decision | TFMs in the csproj files. | Sync service |
| REQ-022 | Structural cleanup is active: preserve observable behavior, do not fix defects or add features under that protocol. | `docs/maintenance/cleanup-plan.md` status Active. | confirmed process constraint. Separate from this audit. | mandatory constraint on cleanup work | CL-001 through CL-012 | All projects |
| REQ-023 | This audit may recommend replacements and breaking changes. Implementation needs a later authorization that names recommendation IDs. | AUD-DEC-001 through AUD-DEC-006 | confirmed audit constraint | mandatory constraint on the audit | No product diff in A01. | Audit |

Engineering principles EP-001 through EP-020 are confirmed decision criteria, not feature requirements. They are the rubric for later phases. They are not repeated as forty rows.

Preferences already written down, not promoted to product requirements:

| ID | Statement | Source | Status | Category |
| --- | --- | --- | --- | --- |
| REQ-P-001 | Prefer the simplest design that meets established requirements. | EP-001 | confirmed | preference |
| REQ-P-002 | Prefer composition over inheritance, and do not add interfaces mechanically. | EP-008, EP-010 | confirmed | preference |
| REQ-P-003 | Explicit tenant execution context is preferred later. | SS-DEC-002 | confirmed | preference |
| REQ-P-004 | Tenant-specific cloud credentials are preferred after policy verification. | SS-DEC-011 | confirmed | preference |
| REQ-P-005 | EditorConfig is editor guidance. Do not enforce Prettier. | FE-DEC-008 | confirmed | preference |

## 2. Inferred from implementation

These are observations. They are not confirmed requirements until the maintainer says so.

| ID | Observation | Evidence | Why it is not confirmed |
| --- | --- | --- | --- |
| REQ-I-001 | Cloud-to-Core incremental apply is limited to persons, patients, and appointments. | API `CorePullTableMap` entity set. SQL `02`–`04` apply procedures. | No document states that other entities must not round-trip. |
| REQ-I-002 | Mobile clinical sync covers eight tables and not the lookup set used by core push (genders, titles, providers, blood types, and others). | `MobileSyncTableNames` | No product statement was found that this set is complete. |
| REQ-I-003 | Payments, recalls, and services are displayed on the device. Create and edit screens for those entities were not found. Patient delete marks related rows deleted. | Mobile route and component inventory. `deletePatientAndRelated`. | View-only is now confirmed by REQ-031. The cascade tombstone of payments, services, and recalls is an implementation behavior, not a requirement. |
| REQ-I-004 | Profile photos are SQL byte columns, not an object store. | `Person.ProfilePhoto`. API limits cited by discovery: batch 1–10 photos, 4 MB encoded. | A size or retention requirement was not found outside the code. |
| REQ-I-005 | First-sync idempotency receipts and Manager run history live in process memory. | `FirstSyncBatchReceipts`. `InMemorySyncStatusStore`. | Durability might be an unfinished design. The committed architecture mentions resume state that the code does not implement. |
| REQ-I-006 | A license that cannot be read denies sync. There is no grace run. | Worker license gate, as inspected for the sync inventory | The committed architecture's recovery language is more ambitious than the code. |
| REQ-I-007 | Login is called with whatever access token the client already holds, after an attempt to restore a session. | `AuthController.Login` is `[Authorize]`. `login` in `mobile-app/src/api/functions/auth.ts`. | The required token kind is not written as a requirement. |
| REQ-I-008 | English, French, and Arabic (Arabic RTL) are the shipped locales. | `mobile-app/src/i18n/locales.ts` | No document says these three are the required set. Some fallback strings are still English (ISSUE-034). |
| REQ-I-009 | Scheduler defaults are 2 minutes, 4 concurrent tenants, and 5 minutes idle backoff. | `MultiTenantSyncScheduler` | No latency or concurrency SLO was found. |
| REQ-I-010 | The API is hosted on IIS with SQL Server on the same Windows Server 2022 machine. | `backend-api/deploy/windows-server-2022.md` | This may be the current runbook rather than the only allowed hosting model. |
| REQ-I-011 | CRM is the check for customer validity before Core sync auth. Transport failures are returned as an invalid customer. | `CrmCustomerValidationClient`. ISSUE-015. | No availability rule says whether an outage must fail closed. |
| REQ-I-012 | `GET api/Sync` is an authorized empty success. | `SyncController.Get` | ISSUE-016. No caller requirement was found. |
| REQ-I-013 | Fine-grained permission checks are not enforced. Any authenticated principal passes `IsPermissionAllowed`. | `MobileSyncAuthorizationService`. `CUTOVER.md` calls the method a future hook. | RBAC is documented as not in the current phase, which confirms the stub, not a future scope. |
| REQ-I-014 | Android declares `RECORD_AUDIO` although no microphone call site was found under `mobile-app/src`. | `app.json`. FE-DEC-010 says preserve it pending a separate investigation. | Whether a native dependency needs the permission is unknown. |

## 3. Questions for the maintainer

Unresolved items block architecture recommendations that depend on them. A02 may describe the current design, and must mark judgments that need these answers as conditional.

| ID | Question | Why it matters |
| --- | --- | --- |
| REQ-Q-001 | Answered by REQ-043. Core's modification wins. The device keeps the edit only until Core accepts or rejects it. Dependent-edit rollback is still REQ-Q-031. | Conflict precedence is no longer open. |
| REQ-Q-002 | Answered by REQ-031. Appointments and patients are the mobile write set, with conditional patient delete. Payments, recalls, photos, services, and provider schedules are view-only. Still open: which person fields must travel with a patient write? | Person rows are on the Core pull path and are not named in the R03 table. |
| REQ-Q-003 | Is Windows Server 2022, IIS, co-located SQL Server, and the .NET 9 Hosting Bundle a lasting constraint? Who operates that server? | DEC-011 and any later hosting recommendation. |
| REQ-Q-004 | What scale and timing are required: clinics per sync instance, devices per clinic, rows per clinic, offline duration, and maximum sync delay? The code defaults are not targets. | Scheduler, batching, in-memory receipts, and photo background work cannot be judged without this. |
| REQ-Q-005 | What availability is required for the API, the Windows service, and CRM? Is fail-closed customer validation required during a CRM outage? | ISSUE-015 and license deny-on-unavailable. |
| REQ-Q-006 | May a cloud tenant use the host `Clinic:ApiKey` when `clinic-api-secret.bin` is absent? The code does. The committed tenant document now says that is current behavior, and that a tenant-only key is intended policy, not what the resolver does. | SS-DEC-011. The document contradiction is closed. The policy is not. |
| REQ-Q-007 | Must desktop password verification stay interchangeable indefinitely? | REQ-005. Changing it is a cross-product break. |
| REQ-Q-008 | Which privacy or health-data regime applies, if any? Do not treat a regime as applicable until it is named. What are the retention rules for photos, audit logs, and device tokens? | Security assessment. Token lifetimes in the mobile security notes are implementation values, and that file is dirty. |
| REQ-Q-009 | Are English, French, and Arabic all required? Is right-to-left layout required for Arabic? | Localization scope. |
| REQ-Q-010 | Is a web client required for anything other than developer convenience? | FE-DEC-009 and the known web-export failure. |
| REQ-Q-011 | Is the microphone permission required? | FE-DEC-010. |
| REQ-Q-012 | Answered for sync progress by REQ-049. Resume from the last safely committed checkpoint, and retry until success or a definitive rejection. The requirement does not name a file or a table. Manager screen history is not part of that requirement. Replay safety is unverified. | REC-AUD-0013. |
| REQ-Q-013 | Is a license grace period required when Core license data cannot be read? | Code denies. Some architecture text is more general. |
| REQ-Q-014 | Who issues per-tenant Clinic API keys, and is the sync service expected to run only on Windows for the life of the product? | Deployment and any later portability discussion. |
| REQ-Q-015 | What support capacity, release cadence, and budget constrain a future replacement? No number was found in the repo. | Evaluation framework asks this before recommending migrations. |
| REQ-Q-016 | Is `GET api/Sync` part of a monitoring contract? | Empty authorized route. |
| REQ-Q-017 | Should RBAC permissions be enforced, and which roles exist beyond the seeded provider roles? | Stub authorization. |
| REQ-Q-018 | Answered. The maintainer adopted A00 and accepted A01, with the follow-ups recorded in the decision register and progress tracker. Governance file headers were not rewritten. | Audit authority. |
| REQ-Q-019 | Answered in part by REQ-059. Core decides whether a device may pair, and the pairing input is a Core-generated QR. That does not prohibit CRM from commercial entitlement validation or from verifying a Core-issued authorization. CRM's actual responsibility is not established. QR format, lifetime, and replay protection remain REQ-Q-027. | REC-AUD-0005. REC-AUD-0015 is inactive. |
| REQ-Q-020 | What exact conditions block patient deletion? Balance only, or also open services, payments, and recalls? Does a permitted delete deactivate the Core person as well as the patient? | REQ-033. The device currently blocks only a positive balance, then tombstones related rows. REC-AUD-0004. |
| REQ-Q-021 | When a customer has several clinics, is each clinic a separate Core database and sync tenant, or branches inside one database? | REQ-028. Decides whether the multi-tenant agent and the per-clinic device database are the same concept. |
| REQ-Q-022 | For future notifications and reminders, who emits the event: Core, the API, or the device? This does not cover telling a user that Core rejected an edit. That feedback is REQ-044 and is current. | REQ-034. REC-AUD-0011 defers only the future feature. |
| REQ-Q-023 | What is the default historical sync period, and who may change it? | REQ-051 |
| REQ-Q-024 | When does the seven-day offline authorization start, and how does it renew? | REQ-054 |
| REQ-Q-025 | What happens to pending clinical changes on unpair or revocation? | REQ-056, REQ-057. Do not delete them on authorization expiry. |
| REQ-Q-026 | What clinic count and degradation level should capacity tests use? Do not infer averages from the caps in REQ-058. | REQ-058 |
| REQ-Q-027 | What are the inactivity-timeout bounds, the default, and the QR lifetime? | REQ-063, REQ-059 |
| REQ-Q-028 | Which screens are sensitive for capture blocking, and how long are security audit records kept? | REQ-064, REQ-066 |
| REQ-Q-029 | What phone, server, and dataset define the R10 benchmarks? | REQ-069 |
| REQ-Q-030 | How long is the version transition, and what is the emergency update rule? | REQ-073 |
| REQ-Q-031 | When Core rejects one edit, which dependent mobile edits revert with it, and which later valid edits stay? | REQ-044, REQ-045 |
| REQ-Q-032 | Are initial patient photos required before first clinical use? | REQ-048, REQ-071 |
| REQ-Q-033 | What sync guarantee is required while the mobile OS has suspended the app? | REQ-046, REQ-049 |
| REQ-Q-034 | Who manages the VPS, where must data reside, is the host containerized, and which external services are allowed? | REQ-070. Provider and machine size are also open. |
| REQ-Q-035 | How often are technology upgrades scheduled, and how is the debt register ordered? | REQ-074 |
| REQ-Q-036 | What backup design, retention bounds, on-call roster, and escalation path apply? Disaster-recovery rehearsal stays "only on a real failure" until the maintainer changes REQ-075. | REQ-075 |
| REQ-Q-037 | What is the initial infrastructure budget, the growth rule, and the financial monitoring method? | REQ-076 |

## 4. Explicit non-requirements found in documents

Recorded so later phases do not invent them.

| ID | Documented exclusion | Source |
| --- | --- | --- |
| REQ-N-001 | Argon2id-wrapped provider passwords are not supported. | `CUTOVER.md` |
| REQ-N-002 | Anonymous first pull and bootstrap catalog sync are not supported. | `CUTOVER.md` |
| REQ-N-003 | .NET 10 for the API is not an authorized migration. | DEC-011 |
| REQ-N-004 | Web is not a production target. | FE-DEC-009 |
| REQ-N-005 | A shared backend/sync contracts assembly is not authorized by the current sync decision. | SS-DEC-013 |
| REQ-N-006 | No numerical performance, scale, or availability target is stated in the principles, deploy guide, or architecture documents read for A01. | Search of those documents. Absence is not proof that a target exists elsewhere. |
| REQ-N-007 | Documents, dental charting, treatment planning, prescriptions, and patient communication are not part of the product. | REQ-035. Maintainer interview R03. |

## 5. Evidence limits

- Principles and decision tables were read.
- `CUTOVER.md` was read. It contains hash-format notes. Those details are not copied here.
- Deploy, CI, and architecture documents were read against the controllers, sync client, and mobile schema.
- External Core, CRM, production IIS, and store policies were not available.
- Dirty files listed in the ecosystem inventory were re-read at the commits in system-assessment section 20. `Tenant-Registry.md` at `e93c9e6` matches the host API-key fallback and calls the stricter policy intended rather than current. `security/MODULE.md` at `3497d55` is a path map.
- The section 20 reconciliation did not add product requirements beyond the interview. Sub-identifiers split parents. They do not close an open question.
