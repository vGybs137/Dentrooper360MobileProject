# Requirements Register

Status: A01 discovery. Requirements are not inferred from the mere existence of code. Where the implementation is the only evidence, the row is marked inferred or unknown.

| Field | Value |
| --- | --- |
| Baseline | `1c77f210efce67a46ec084567cdc450c8c580f3a` |
| Date | 2026-12-17 |
| Owner | Repository maintainer, unless a row names another source |

Status values: `confirmed`, `inferred`, `unknown`. Category values follow the evaluation framework: `mandatory constraint`, `preference`, `current decision`.

Acceptance measure is recorded only when a document or test states one. "Not defined" means this discovery did not find a measurable target.

## 1. Confirmed constraints and current decisions

| ID | Statement | Source | Status | Category | Acceptance measure | Workflows |
| --- | --- | --- | --- | --- | --- | --- |
| REQ-001 | Patient, clinic, and financial information must be protected. Authentication, authorization, tenant isolation, least privilege, secret handling, and sensitive-data protection are not optional. | `docs/engineering/principles.md` EP-013. Repeated in root and project `AGENTS.md`. | confirmed | mandatory constraint | Not defined as a control catalog or regulatory mapping. | All three applications |
| REQ-002 | Each business concept has one authoritative owner. Replicas and sync metadata must not become a second source of truth. | EP-011 | confirmed as an engineering rule. The actual owner of each clinical entity is not confirmed. | mandatory constraint | Not defined. See REQ-Q-001. | XFEAT-004 through XFEAT-008 |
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
| REQ-015 | Host Clinic credential fallback stays until tenant-credential policy is verified. | SS-DEC-011. Conflicts with committed `Tenant-Registry.md`. See REQ-Q-006. | confirmed as the cleanup decision. The document conflict is unresolved. | current decision | Not defined. | XFEAT-009, cloud tenants |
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
| REQ-I-003 | Payments, recalls, and services are displayed on the device. Create and edit screens for those entities were not found. Patient delete marks related rows deleted. | Mobile route and component inventory | Authoring might be unfinished or intentionally desktop-only. |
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
| REQ-Q-001 | For each clinical entity, which system is authoritative: Core, the cloud database, or the device for unsynced edits? What is the conflict rule when Core and a device both change a row? | EP-011 cannot be scored until this is answered. XFEAT-007 only applies three entities back to Core. |
| REQ-Q-002 | Which entities must round-trip, which are Core-to-mobile only, and which are mobile-to-cloud only? Are payments, recalls, and services intentionally read-only on the device? | Feature completeness versus scope. |
| REQ-Q-003 | Is Windows Server 2022, IIS, co-located SQL Server, and the .NET 9 Hosting Bundle a lasting constraint? Who operates that server? | DEC-011 and any later hosting recommendation. |
| REQ-Q-004 | What scale and timing are required: clinics per sync instance, devices per clinic, rows per clinic, offline duration, and maximum sync delay? The code defaults are not targets. | Scheduler, batching, in-memory receipts, and photo background work cannot be judged without this. |
| REQ-Q-005 | What availability is required for the API, the Windows service, and CRM? Is fail-closed customer validation required during a CRM outage? | ISSUE-015 and license deny-on-unavailable. |
| REQ-Q-006 | May a cloud tenant use the host `Clinic:ApiKey` when `clinic-api-secret.bin` is absent? The cleanup decision says yes for now. The committed tenant document says no. | SS-DEC-011 versus `Tenant-Registry.md`. |
| REQ-Q-007 | Must desktop password verification stay interchangeable indefinitely? | REQ-005. Changing it is a cross-product break. |
| REQ-Q-008 | Which privacy or health-data regime applies, if any? Do not treat a regime as applicable until it is named. What are the retention rules for photos, audit logs, and device tokens? | Security assessment. Token lifetimes in the mobile security notes are implementation values, and that file is dirty. |
| REQ-Q-009 | Are English, French, and Arabic all required? Is right-to-left layout required for Arabic? | Localization scope. |
| REQ-Q-010 | Is a web client required for anything other than developer convenience? | FE-DEC-009 and the known web-export failure. |
| REQ-Q-011 | Is the microphone permission required? | FE-DEC-010. |
| REQ-Q-012 | Must first-sync retries return the same result after a process restart, and must Manager history survive a restart? | In-memory stores versus the architecture's recovery language. |
| REQ-Q-013 | Is a license grace period required when Core license data cannot be read? | Code denies. Some architecture text is more general. |
| REQ-Q-014 | Who issues per-tenant Clinic API keys, and is the sync service expected to run only on Windows for the life of the product? | Deployment and any later portability discussion. |
| REQ-Q-015 | What support capacity, release cadence, and budget constrain a future replacement? No number was found in the repo. | Evaluation framework asks this before recommending migrations. |
| REQ-Q-016 | Is `GET api/Sync` part of a monitoring contract? | Empty authorized route. |
| REQ-Q-017 | Should RBAC permissions be enforced, and which roles exist beyond the seeded provider roles? | Stub authorization. |
| REQ-Q-018 | Confirm A00. The governance files still say "Proposed". This discovery was executed because the task authorized A01. | Audit authority. |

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

## 5. Evidence limits

- Principles and decision tables were read.
- `CUTOVER.md` was read. It contains hash-format notes. Those details are not copied here.
- Deploy, CI, and architecture documents were read against the controllers, sync client, and mobile schema.
- External Core, CRM, production IIS, and store policies were not available.
- Dirty files listed in the ecosystem inventory can change a sentence that looks like a requirement. Re-read committed blobs for `mobile-app/src/security/MODULE.md`, `sync-service/docs/Tenant-Registry.md`, and `sync-service/docs/Synchronization-Service-Architecture.md` before citing them as baseline policy.
