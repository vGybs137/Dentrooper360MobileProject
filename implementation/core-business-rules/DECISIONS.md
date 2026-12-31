# Approved architectural decisions

These decisions supplement or supersede the 19 December 2026 source documents where they conflict. Task specifications cite this file instead of restating the full text.

Evidence labels used here: **Decision** (approved for this program), **Verified** (current `main` source).

## D-01 Authentication and identity

| ID | Decision |
| --- | --- |
| D-01.1 | Preserve the existing dual-session transport: device JWT (`Authorization: Bearer`) plus an opaque clinical session header. Adapt provider-based authentication to operator-based identity. Do not replace working JWT isolation, refresh rotation, reuse detection, pairing or recovery. |
| D-01.2 | Separate operator identity, clinical provider identity, role, permissions and clinical ownership. |
| D-01.3 | Operator-to-provider assignments are controlled exclusively by Core (`TB_Operateur.IsProvider` in the documented Core model). |
| D-01.4 | Selecting another provider must never change the authenticated operator's identity. |
| D-01.5 | Support authorized branch switching without logout. |
| D-01.6 | Preserve the original branch context of pending operations and revalidate it before Core apply. |
| D-01.7 | Login and operator switching require internet connectivity. |
| D-01.8 | Offline logout must immediately seal local storage and defer server-side revocation using the existing pending-logout architecture (`auth.logoutPending.v1`, `auth.providerRevocationPending.v1`). |
| D-01.9 | Disabled operators must never have pending operations applied to Core, regardless of when those operations were created or accepted. |
| D-01.10 | Revalidate current operator eligibility and permissions before Core apply. |

**Verified current state:** after P1-03, login authenticates the Core operator account. Clinical sync requires device JWT **and** `X-Provider-Session`. Clinical sessions live in `operator_sessions` with required `operator_id` and linked `provider_id`. The operator is the authenticated clinical principal. The briefing claim that pairing alone allows clinical sync is outdated.

**Implementation implication for P1-03:** do not invent a second clinical credential beside the existing session header. Retarget the clinical session from `ProviderId` to the internal operator id, keep `X-Provider-Session` transport unless a contract change is separately approved, and keep device pairing independent.

## D-02 Authorization

| ID | Decision |
| --- | --- |
| D-02.1 | Use actual Core roles and object permissions. |
| D-02.2 | Missing, null or denied permissions fail closed. |
| D-02.3 | Preserve strict customer isolation. |
| D-02.4 | Implement feature-specific data scopes. Do not apply a universal provider filter. |
| D-02.5 | Patient lists are clinic-wide when `Patient_List` is authorized. |
| D-02.6 | Patient list payloads contain only fields necessary to render the list. |
| D-02.7 | Appointment patient selection is allowed independently of `Patient_List` when the relevant scheduling action is authorized. Expose only necessary patient-selection fields. |
| D-02.8 | Service records use context-based authorization through associated clinical modules. |
| D-02.9 | Recalls and services are read-only, except authorized indirect modifications from supported clinical operations. |
| D-02.10 | Security changes must propagate from Core to online mobile applications within a target of 5–10 seconds under healthy conditions. This is not a fixed polling interval. |

**Verified current state:** `IsPermissionAllowed` ignores the permission code. Live pull always uses `MobileSyncScope.FullClinic`. Four generic roles are seeded globally.

## D-03 Local storage and offline behavior

| ID | Decision |
| --- | --- |
| D-03.1 | Use separate physical clinical databases for each customer/operator combination. |
| D-03.2 | Encrypt locally persisted clinical data, pending operations and rejected drafts. |
| D-03.3 | Design secure encryption-key storage and lifecycle management. |
| D-03.4 | Allow authorized patient and appointment create, update and delete operations offline. |
| D-03.5 | Enforce a maximum offline authorization window of 24 hours from the last successful server authorization. This supersedes the earlier seven-day product statement in `docs/audit/requirements-register.md` REQ-054 for this program. |
| D-03.6 | Block access to the entire clinical application when offline authorization expires. |
| D-03.7 | Address device clock manipulation and document unavoidable platform limitations. |
| D-03.8 | Payments are online-only and read-only. Do not persist payment data in local clinical storage. |
| D-03.9 | Purge records that become unauthorized while preserving pending work in sealed operator-specific storage. |
| D-03.10 | Prevent stale asynchronous requests and responses from crossing operator, customer or session boundaries. Existing `sessionEpoch`, provider `generation` and request `scopeKey` guards are the starting pattern. |

## D-04 Clinical operations and synchronization

| ID | Decision |
| --- | --- |
| D-04.1 | Core remains the final authority for clinical writes. |
| D-04.2 | Backend acceptance is not equivalent to successful Core commitment. |
| D-04.3 | Use hybrid appointment validation: preliminary validation on synchronized data, then mandatory authoritative Core validation. |
| D-04.4 | Additional warnings discovered by Core require confirmation and revalidation where applicable. |
| D-04.5 | Core always wins synchronization conflicts. Do not introduce manual conflict resolution. |
| D-04.6 | Retain rejected input privately as an editable draft without automatically resubmitting it. This supersedes a restore-only reading of original P7-05 for rejected creates/edits. |
| D-04.7 | Creating an appointment associated with a recall must update the recall's `appointmentId` in the same atomic Core transaction. |
| D-04.8 | Preserve existing idempotency, retry, transaction, auditing and synchronization safeguards. |

## D-05 Implementation constraints

| ID | Decision |
| --- | --- |
| D-05.1 | The application is development-only. No operational mobile users. |
| D-05.2 | Clean development schemas may be prepared without legacy mobile-data migration. |
| D-05.3 | Destructive database resets require explicit authorization. |
| D-05.4 | Preserve compatibility with the operational Core desktop application. |
| D-05.5 | Do not introduce new technologies unless measurable performance benefits justify their adoption. |
| D-05.6 | Support Android and iOS. |
| D-05.7 | Implement and verify one task at a time. |

## D-06 Supplementary task disposition

All eight provisional supplementary tasks are retained. None of their requirements is fully covered by an original task.

| ID | Disposition | Justification |
| --- | --- | --- |
| P1-06 | Retain | P1-05 covers operator stores. Current SQLCipher uses one device key and per-clinic files. Operator-scoped encryption and key lifecycle are a separate security design. |
| P2-07 | Retain | P2-06 covers safe ingestion. The 5–10 second online propagation target is not in the original 39. Current sync-service interval is 2 minutes; mobile periodic sync is 5 minutes. |
| P3-06 | Retain | Original P3 tasks do not authorize service-record reads or appointment patient selection independently of `Patient_List`. |
| P3-07 | Retain | P3-02 validates branch/room IDs. Authorized branch switching without logout is an additional session operation. |
| P5-06 | Retain | P5-05 covers delete-time `sp_CancelRecall`. Recall `appointmentId` association on create is a different atomic write. |
| P7-06 | Retain | P7-02 defines the 24-hour window. Clock manipulation is a separate control. |
| P7-08 | Retain | P7-05 covers outcome UI and authorized restore. D-04.6 requires private editable drafts of rejected input. |
| P8-04 | Retain | P8-01–P8-03 cover package, pipeline and journeys. Extended security and concurrency testing is not a separate original gate. |

## D-07 Conflicts with older repository requirements

| Older statement | Program decision |
| --- | --- |
| REQ-054 offline authorization at most seven days | 24 hours (D-03.5) |
| REQ-055 clinic switching offline | Login and operator switching require internet (D-01.7). Clinic switching remains a separate existing workflow. |
| REQ-059 authenticate with Core provider credentials | Authenticate the Core operator; the linked provider is clinical ownership (D-01.2, D-01.3) |
| Briefing: paired phone can sync before login | Outdated. Clinical endpoints already require a provider session. |
| Original P7-05: remove rejected creates | Keep rejected input as a private draft (D-04.6), while still reconciling the optimistic clinical row against Core. |
