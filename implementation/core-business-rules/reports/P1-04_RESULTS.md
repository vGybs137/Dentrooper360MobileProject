# P1-04 trusted clinical operation attribution

| Field | Value |
| --- | --- |
| Date | 2026-12-31 |
| Branch | `feature/core-business-rules-integration` |
| Starting commit | `6ee417d4` |
| Task | [P1-04](../phases/phase-01/P1-04.md) |
| Mapping | [CORE_TO_MOBILE_MAPPING.md](../CORE_TO_MOBILE_MAPPING.md) |
| Status | Implemented — Unverified |
| Next task | P1-05 is not started |

## Scope

Trusted operator attribution for mobile-originated clinical mutations only. P1-05 local database isolation, P1-06 encryption, Core operator ingestion, role-permission evaluation, Core business-rule validation, branch switching, rejected-draft handling and unrelated authentication refactoring were not started. The EF migration was generated and not applied. No Core SQL was executed. No development or Core database was migrated or reset.

P1-01, P1-02 and P1-03 source-code approval does not complete their outstanding SQL Server runtime verification.

## Schema decisions

`mobile_sync_outbox` gained four nullable columns:

| Column | Type | Purpose |
| --- | --- | --- |
| `operator_id` | `uniqueidentifier` | Authenticated operator who originated the mutation |
| `operator_core_id` | `nvarchar(150)` | Trusted Core `CodeOperateur` captured at accept time from `operators.core_id` |
| `branch_id` | `uniqueidentifier` | Original session branch. Remains null until P3-02 and P3-07 |
| `operator_session_id` | `uniqueidentifier` | Originating clinical session. Traceability metadata only |

`CK_mobile_sync_outbox_operator_attribution` requires either a fully unattributed legacy row or a complete attributed row: `operator_id`, non-empty `operator_core_id`, and `operator_session_id`. Partial attribution is rejected.

`FK_mobile_sync_outbox_operator_tenant` uses `(customer_id, operator_id)` against `operators` with Restrict. Disabling an operator, changing a provider assignment, or later ineligibility does not delete or rewrite the stored author. There is no foreign key to `operator_sessions`, so session expiry, logout or deletion cannot cascade-delete pending operations.

`IX_mobile_sync_outbox_customer_id_operator_id` supports that tenant foreign key. Claim and retry continue to use the existing `(customer_id, status, entity_type)` and `batch_id` indexes. No speculative operator-queue index was added.

The unapplied migration `20261231061342_AttributeMobileSyncOutboxOperators` adds the columns, check, foreign key and index. It does not backfill authors, delete pending rows, or assign a synthetic Core author.

## Attribution flow

1. Mobile push requires the device JWT and `X-Provider-Session`.
2. Customer, operator id and session id are taken from the validated `OperatorAuthContext`. Request-body or change-row `operator_id`, `operator_core_id` or `customer_id` values are not authentication authority.
3. Accept-time eligibility reloads the operator through tenant-scoped `GetEligibilityByIdAsync`. The operator must be active, account-enabled, unlocked, unexpired, still linked to the session provider, and have a non-empty Core id.
4. `operator_core_id` is copied from that persisted operator record. `branch_id` is stored as null. No branch is fabricated.
5. Clinical mutations and outbox rows commit in the existing mobile-push transaction. An author conflict, eligibility failure or persistence error rolls both back.
6. `MobilePushAudit` still stamps `CreatedByProviderId`, `UpdatedByProviderId` and `DeletedByProviderId` from the linked provider. Those clinical relationships were not renamed or replaced. Appointment `provider_id` remains the clinical owner, which may differ from the operator author.

Patient create, update and delete also enqueue the related person mutation with the same operator author. Appointment mutations record the operator separately from the clinical provider.

## Outbox merging and ordering semantics

Existing operation merge rules are unchanged for the same author: Deleted wins; Created followed by Updated stays Created.

P1-04 adds author integrity:

- Open rows are Pending and Processing for the same `(customer_id, entity_type, entity_id)`.
- If any open row is unattributed or belongs to a different operator, the push fails with `409 MOBILE_SYNC_PENDING_AUTHOR_CONFLICT`. The later operator cannot inherit, overwrite or submit that work.
- If the same operator already has a Pending row, the operation is merged and `created_at`, `operator_id`, `operator_core_id` and `operator_session_id` are preserved.
- If the same operator already has a Processing row, a new Pending row is inserted with the current author. This keeps claiming from silently rewriting a batch already sent to Core pull.
- Completed rows do not block a later mutation. A later eligible operator may then create a new attributed operation for that entity.

Core pull still materializes the current hosted entity state rather than a historical snapshot. Cross-operator Pending/Processing writes are refused so that current state cannot include another operator's unapplied mutation under the recorded author. Same-operator Processing overlap remains a known mutable-state limitation (REV-308). Event sourcing was not introduced.

Claiming copies author columns and does not rewrite them. Retry of an open batch reloads the same attributed Processing rows. Acknowledgement updates status, processed time and error fields only.

## Transaction boundaries

| Operation | Boundary |
| --- | --- |
| Mobile push accept | One relational transaction: persist clinical mutations, enqueue attributed outbox rows, commit or roll back |
| Core pull claim | Claim attributed Pending rows to Processing with a batch id. Unattributed or `-1` rows stay Pending |
| Core ack | Update Processing rows for the batch. Author columns are unchanged |
| Operator logout / session expiry / session deletion | Session rows may be revoked or removed. Outbox rows remain |

`CorePushSyncUnitOfWork` does not wrap author-conflict, ineligibility or missing-attribution exceptions as generic sync failures, so those failures still roll the transaction back.

## Legacy operations and eligibility

Legacy rows with null operator attribution remain stored. They are not assigned to the current operator, a provider, an administrator or `-1`. Core pull does not claim them. A later push against the same open entity fails closed with an author conflict rather than adopting the row.

Disabled and locked operators cannot submit new mutations. Previously accepted rows keep their original author. Mandatory live Core eligibility and permission checks before apply remain P4 and P5 (D-01.9).

## Contract compatibility

Backend Core pull reuses the person, patient and appointment payload types and added optional JSON fields: `operator_id`, `operator_core_id`, `operator_session_id`, `branch_id`. Existing clinical fields are unchanged.

The Worker contracts deserialize those additive fields. Unknown-field compatibility is preserved for older clients. New attributed operations must not fall back to audit author `-1`. Until P4/P5 stamp `CodeOperateur`:

- missing or `-1` `operator_core_id` is rejected as `AUTHOR_REQUIRED`
- a present trusted author is rejected as `CORE_APPLY_ATTRIBUTION_PENDING`
- stored procedures are not called

Older Workers that ignore the new fields could still apply as `-1`. That remaining unsafe path is REV-309. Clinical Core apply stays unavailable for operational use (D-05.1).

Mobile leftover unsynced local rows after logout remain P1-05 (ISSUE-064). P1-04 seals accepted backend outbox authorship.

## Changed files

Backend contracts and sync:

- `CorePushPatientPayload`, `CorePushPersonPayload`, `CorePushAppointmentPayload`
- `MobilePushSyncContext`, `MobileSyncService`
- `MobilePushAuthorConflictException`, `MobilePushOperatorIneligibleException`, `MobilePushMissingAttributionException`
- `CorePullOutboxItem`

Persistence and repositories:

- `MobileSyncOutbox`, `MobileSyncOutboxTableConfiguration`, `ClinicDbContext`
- unapplied migration `20261231061342_AttributeMobileSyncOutboxOperators`, Designer and snapshot
- `MobilePushSyncOutboxRepository`, `CorePushSyncUnitOfWork`
- `CorePullOutboxRepository`, `CoreAckOutboxRepository`
- `CorePullSyncPatientRepository`, `CorePullSyncPersonRepository`, `CorePullSyncAppointmentRepository`

Worker:

- Core pull person, patient and appointment payloads
- `CorePullOperatorAttribution`
- person, patient and appointment batch preparation

Tests and documentation:

- `P104OutboxAttributionTests`, migration source review, skipped SQL Server migration test
- updated lifecycle, Core pull ack and performance seeds
- Worker Core pull, engine and tenant isolation tests
- P1-04 specification, mapping, progress, traceability, test matrix, risk register, master plan, workspace README, phase README, security module notes and this report

## Verification

| Command | P1-03 remediation | P1-04 |
| --- | --- | --- |
| `dotnet build Clinic.slnx -c Debug` | Failed. Debug API binaries were locked by `Clinic.Api` PID 2692. Debug builds of `Clinic.Application` and `Clinic.Infrastructure` passed. | Failed. Debug API binaries were locked by `Clinic.Api` PID 2692. Debug builds of `Clinic.Application`, `Clinic.Sync` and `Clinic.Infrastructure` passed with 0 warnings and 0 errors. |
| `dotnet build Clinic.slnx -c Release` | Passed, 0 warnings, 0 errors | Passed, 0 warnings, 0 errors |
| `dotnet test tests/Clinic.Tests/Clinic.Tests.csproj -c Release --filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"` | 459 passed, 1 failed, 20 skipped, 480 total | 475 passed, 1 failed, 21 skipped, 497 total |
| `dotnet ef migrations has-pending-model-changes --project src/Clinic.Infrastructure --startup-project src/Clinic.Api` | Not recorded in P1-03 remediation | No pending model changes |
| `dotnet test tests/Dentrooper360SyncService.Tests/Dentrooper360SyncService.Tests.csproj -c Release --filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"` | Not part of the P1-03 backend baseline | 239 passed, 0 failed, 0 skipped, 239 total |
| `dotnet test tests/Dentrooper360SyncService.Sync.Tests/Dentrooper360SyncService.Sync.Tests.csproj -c Release` | Not part of the P1-03 backend baseline | 15 passed, 0 failed, 0 skipped, 15 total |

The remaining expected backend failure is the pre-existing `CorePushEngineTests.Payment_MissingRequiredCurrency_SkipsTheRow`.

P1-04 added 16 backend tests that now run and 1 skipped SQL Server test. The filtered backend total increased from 480 to 497. Passed tests increased from 459 to 475. Skipped tests increased from 20 to 21.

Targeted Release run of P1-04 attribution, migration-source and updated lifecycle attribution tests: 17 passed, 0 failed, 1 skipped, 18 total.

Targeted Release run of Worker Core pull tests: 25 passed, 0 failed, 0 skipped, 25 total.

Worker tests emit existing NU1902 and NU1903 advisories for `System.Security.Cryptography.Pkcs` 9.0.11. No dependency change was made.

Not run without authorization: isolated SQL Server migration apply/rollback, development database migrate, Core SQL, unfiltered `PersonPhotoSqlServerWorkflowTests`, SQL Server auth integration tests, and operational Core apply.

## Tests completed now

- Trusted operator attribution on patient create, update and delete, including the related person rows
- Two operators sharing one provider keep independent outbox authors and the same clinical provider stamp
- Forged client author and customer identifiers do not change attribution
- Cross-tenant operator references cannot be persisted on SQLite
- Different operators cannot modify the same pending entity
- Same-operator create-then-update merge preserves author and `created_at`
- Attribution survives Core pull retry and acknowledgement
- Disabled and locked operators cannot submit new mutations
- Legacy unattributed operations stay Pending and are not claimed or reassigned
- Session logout, expiry and deletion after acceptance leave pending operations in place
- A refused cross-operator update rolls back the clinical mutation
- Concurrent updates keep a single trusted author
- Appointment authorship is stored separately from the clinical provider
- Core pull carries attribution and does not emit `-1` for newly accepted operations
- Worker contracts deserialize additive fields and fail closed on missing, `-1` or not-yet-stampable authors

## Tests deferred

These remain outstanding and must not be marked complete from SQLite, in-memory or current Worker fail-closed evidence:

- P1-05: local leftover unsynced rows cannot be pushed by the next operator (A-09 mobile half, ISSUE-064)
- P3-02 / P3-07: original branch capture and later branch revalidation (D-01.6)
- P4 / P5: live Core eligibility, permission revalidation and `CodeOperateur` stamping, including D-01.9 refusal of previously accepted work from a later-disabled operator
- Authoritative Core apply of attributed operations
- Isolated SQL Server apply/rollback and tenant foreign-key refusal

## Traceability correction

The following REV-306 through REV-309 texts were assigned by this P1-04 results report. They are not the P1-03 review findings. [P1-04_REMEDIATION.md](P1-04_REMEDIATION.md) restores REV-306 through REV-309 to the outstanding P1-03 SQL Server items, records that the original P1-03 review text was not found, and reassigns the outbox concerns to REV-401 through REV-407.

## REV-306 through REV-309 as originally recorded in this report

### REV-306

Isolated SQL Server apply and rollback of `20261231061342_AttributeMobileSyncOutboxOperators` was prepared and not run. Source review is not a substitute for SQL Server evidence. Do not apply the migration to the development backend database or any Core database without maintainer authorization.

### REV-307

SQLite rejected a cross-tenant `(customer_id, operator_id)` outbox insert. SQL Server confirmation of `FK_mobile_sync_outbox_operator_tenant` and `CK_mobile_sync_outbox_operator_attribution` remains unverified.

### REV-308

Same-operator Processing overlap can insert a later Pending row while Core pull still materializes current entity state. Cross-operator open mutations are refused. Completing event-level snapshots was not required to preserve author identity and was not approved as a sync-engine redesign.

### REV-309

An older Worker that ignores additive operator fields could still apply a new backend payload through the legacy stored procedures as audit author `-1`. The current Worker fail-closes apply. Do not deploy mixed old-Worker / new-backend clinical apply for operational use.

## Outstanding SQL Server verification

These items remain unverified:

1. Isolated apply and rollback of P1-01, P1-02, P1-03 and P1-04 migrations, including `20261231061342_AttributeMobileSyncOutboxOperators`.
2. SQL Server confirmation that the P1-04 migration adds nullable attribution columns without deleting or reassigning existing outbox rows.
3. SQL Server refusal of cross-tenant outbox operator references and partial attribution rows.
4. Previously recorded P1-03 SQL Server session, tenant-relationship and query-plan checks.

## Remaining limitations and unsafe transition paths

- Clinical Core apply is fail-closed in the current Worker until P4/P5 can stamp the trusted `CodeOperateur`.
- Mixed deployment of an older Worker against the new backend remains unsafe (REV-309).
- Mobile devices can still hold another operator's leftover local queue until P1-05.
- `branch_id` is stored and left null. Branch authorization is not implemented.
- Core pull payloads represent current entity state, not an immutable mutation log.
- Same-operator Processing overlap remains (REV-308).
- Accept-time eligibility is not a substitute for later live Core authorization before apply.
- Public mobile contract names remain provider-oriented until the corresponding mobile tasks.
- Maintainer review of P1-04 is required before P1-05 starts.
