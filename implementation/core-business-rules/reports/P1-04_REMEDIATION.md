# P1-04 outbox integrity and attribution remediation

| Field | Value |
| --- | --- |
| Date | 2026-12-31 |
| Branch | `feature/core-business-rules-integration` |
| Starting commit | `81f9b958` |
| Task | [P1-04](../phases/phase-01/P1-04.md) remediation (REV-401 through REV-407) |
| Mapping | [CORE_TO_MOBILE_MAPPING.md](../CORE_TO_MOBILE_MAPPING.md) |
| Status | Implemented — Unverified |
| Next task | P1-05 is not started |

## Scope

Outbox integrity and attribution remediation only. The approved P1-04 operator-attribution architecture is unchanged. P1-05 local database isolation, encryption, Core ingestion, role-permission evaluation, authoritative Core business-rule validation, Core apply stamping and unrelated refactoring were not started. The EF migration was generated and not applied. No Core SQL was executed. No development or Core database was migrated or reset.

P1-01, P1-02, P1-03 and P1-04 source-code approval does not complete their outstanding SQL Server runtime verification.

## Findings addressed

### REV-401 — Immutable claimed payloads

Core pull previously rematerialized current hosted entity state on every claim and retry. A same-operator change after claim could therefore change the clinical payload of a Processing operation.

Claim now freezes an operation-specific JSON payload on `mobile_sync_outbox.claimed_payload`. The frozen payload includes `operation_id`, clinical fields, trusted operator attribution, identifiers and dependency keys such as `person_id` and `provider_id`. Retries deserialize that stored JSON. A later same-operator mutation may update hosted entity state and may insert a new Pending row, but it cannot rewrite the claimed payload.

The frozen create payload keeps the claim-time `core_id`. A successful create acknowledgement stores the Core-generated identifier on the live entity and then clears `claimed_payload`. Event sourcing was not introduced. Safe Pending-operation merging before claim is unchanged for the same authorization context.

Storage, performance, retention and sensitive-data considerations:

- `claimed_payload` is nullable `nvarchar(max)` JSON using the existing System.Text.Json conventions.
- The payload can contain clinical names, contact fields and photo material already present on pull. It is retained only while the operation is Processing.
- Acknowledgement to Completed clears the frozen payload to limit retention.
- Freeze happens once at claim, or on retry if a previously claimed row is missing a payload. Retries then read the stored JSON.
- Unique open-row indexes add a write check. No new cache or storage technology was added.

### REV-402 — Complete merge context

Pending merge previously compared customer and operator id. It now requires the same customer, operator id, original Core operator identifier and original branch context.

`operator_session_id` remains traceability metadata. A later login by the same operator may merge a Pending row. Merge does not overwrite original authorship, Core operator identifier, branch or originating session. A mismatch fails closed with `409 MOBILE_SYNC_PENDING_AUTHOR_CONFLICT` and rolls back the clinical mutation. `branch_id` is still stored as null until P3-02 and P3-07; a seeded non-null original branch is not inherited by a later null-branch session.

### REV-403 — Backend-enforced apply compatibility

Worker-side rejection is not sufficient. An older Worker that ignores additive operator fields could still retrieve newly attributed clinical mutations and apply them as legacy audit author `-1`.

The backend now fail-closes clinical Core pull with `CoreSync:ClinicalApplyEnabled`, default `false`. While the gate is closed, `POST /api/sync/core/pull` returns an empty successful batch, does not claim Pending rows and does not dispatch clinical payloads. Already Processing rows stay Processing. Core-to-mobile `POST /api/sync/core/push` is unaffected.

P4/P5 activation requirements:

1. Implement authoritative Core apply that stamps the trusted `CodeOperateur`.
2. Keep older Workers from retrieving attributed clinical mutations until that apply path exists.
3. Enable `CoreSync:ClinicalApplyEnabled` only after CodeOperateur stamping is implemented and reviewed.
4. Do not treat Worker fail-closed apply or deployment documentation as a substitute for the backend gate.

### REV-404 — Stable operation identity

Core pull person, patient and appointment payloads now carry additive `operation_id`, derived from the outbox identifier. Acknowledgements bind by `operation_id` plus tenant and batch. Missing, forged, mismatched or duplicated operation identifiers return `422`. Entity identity alone is no longer sufficient to acknowledge a clinical operation.

The Worker copies `operation_id` onto apply rows, created identities and errors, and rejects a pull row that lacks it. Complete P7-04 reconciliation was not implemented. After a bound acknowledgement, remaining unmentioned Processing rows of that batch may still auto-complete for existing updated/deleted Worker compatibility.

### REV-405 — Review traceability

`P1-04_RESULTS.md` reused REV-306 through REV-309 for newly discovered outbox concerns. Those identifiers were not P1-04 findings.

No P1-03 review artifact containing the original REV-306 through REV-309 texts was found in the repository, P1-03 reports or available transcripts. P1-03 used REV-206 through REV-210, and P1-03 remediation used REV-301 through REV-305. To restore a consistent unresolved-findings record without fabricating a missing review, REV-306 through REV-309 are restored to the four outstanding P1-03 SQL Server verification items recorded in [P1-03_RESULTS.md](P1-03_RESULTS.md). That restoration is marked unverified pending maintainer confirmation of any original review text.

| ID | Restored meaning | Owner | Status |
| --- | --- | --- | --- |
| REV-306 | Isolated apply and rollback of the P1-03 operator-session migrations | P1-03 | Outstanding SQL Server verification |
| REV-307 | SQL Server confirmation that P1-03 requires `operator_id` and preserves sessions that already have operator identity | P1-03 | Outstanding SQL Server verification |
| REV-308 | SQL Server translation of operator-session issuance, login-success recording, activity updates, revocation and lockout preservation | P1-03 | Outstanding SQL Server verification |
| REV-309 | Concurrent login issuance versus lockout, credential change and session revocation on SQL Server | P1-03 | Outstanding SQL Server verification |

Newly discovered outbox concerns are REV-401 through REV-407. P1-03 remediation SQL Server items remain outstanding under that remediation and were not renumbered.

### REV-406 — Concurrent operation ownership

Application checks alone cannot prevent two operators from inserting Pending rows for the same entity. The remediation adds unique filtered indexes:

- `UX_mobile_sync_outbox_pending_entity` on `(customer_id, entity_type, entity_id)` where `status = 0`
- `UX_mobile_sync_outbox_processing_entity` on `(customer_id, entity_type, entity_id)` where `status = 1`

A Pending row and a Processing row may coexist for the same entity after claim. Two Pending rows or two Processing rows may not. Unique violations are mapped to `MOBILE_SYNC_PENDING_AUTHOR_CONFLICT` and roll the mobile-push transaction back.

Relational claim uses `ExecuteUpdate` only where `status = Pending`. Concurrent pulls therefore cannot both claim the same Pending row. Process-local locks were not added.

### REV-407 — Temporary unavailability

`CORE_APPLY_ATTRIBUTION_PENDING` is temporary implementation unavailability, not a permanent clinical rejection.

The closed backend gate leaves accepted work Pending or Processing. It does not mark operations Completed, does not release ownership and does not delete hosted entity state. If a Worker still acknowledges that code, the backend leaves the operation Processing and keeps the frozen payload. Core-wins and authoritative-commit requirements are unchanged. Clinical Core apply remains unavailable for operational use.

## Schema and contract changes

Unapplied migration: `20261231065116_FreezeClaimedOutboxPayloads`.

| Change | Purpose |
| --- | --- |
| nullable `claimed_payload` | Freeze the claimed clinical payload |
| `UX_mobile_sync_outbox_pending_entity` | One Pending owner per tenant entity |
| `UX_mobile_sync_outbox_processing_entity` | One Processing owner per tenant entity |

The migration does not backfill, delete or rewrite existing rows. Do not apply it without maintainer authorization.

Additive contracts:

- Core pull person, patient and appointment payloads: `operation_id`
- Core ack created, error and conflict items: `operation_id`
- Configuration: `CoreSync:ClinicalApplyEnabled` default `false`

## Transaction boundaries

| Operation | Boundary |
| --- | --- |
| Mobile push accept | Existing relational transaction: persist clinical mutations, merge or insert attributed outbox rows, commit or roll back. Context mismatch or unique-index conflict rolls both back. |
| Core pull claim | If the dispatch gate is closed, no claim occurs. If open, attributed Pending rows move to Processing, then the payload is frozen and saved. |
| Core pull retry | Reload the open Processing batch and reuse the frozen payload. |
| Core ack | Bind by tenant, batch and `operation_id`. Temporary unavailability leaves Processing. Successful completion clears `claimed_payload`. Binding failures roll back. |
| Operator logout / session expiry / session deletion | Session rows may be revoked or removed. Accepted outbox rows remain. |

## Changed files

Backend:

- `MobileSyncOutbox`, `MobileSyncOutboxTableConfiguration`, snapshot
- unapplied migration `20261231065116_FreezeClaimedOutboxPayloads`
- `CorePullPayloadMapper`, `CorePullClaimedPayloadFreezer`, pull repositories, `CorePullOutboxRepository`
- `MobilePushSyncOutboxRepository`, `CorePushSyncUnitOfWork`, `CoreAckOutboxRepository`
- `CoreClinicalApplyOptions`, `CorePullSyncOrchestrator`, `CoreAckSyncOrchestrator`, `CoreSyncService`, ack validator
- Core pull and ack contracts
- `appsettings.json`, `appsettings.Development.json`, `appsettings.Production.json`

Worker:

- Core pull and ack contracts
- person, patient and appointment batch preparation and handlers
- `ClinicSyncEngine` skips ack when apply is temporarily unavailable

Tests and documentation:

- `P104RemediationTests`, migration source review, skipped SQL Server migration test
- updated Core pull ack, attribution, cross-path and performance tests
- Worker Core pull, engine and tenant isolation tests
- P1-04 specification, mapping, progress, traceability, test matrix, risk register, master plan, workspace README, phase README, security module notes and this report

## Verification

| Command | P1-04 | P1-04 remediation |
| --- | --- | --- |
| `dotnet build Clinic.slnx -c Debug` | Failed. Debug API binaries were locked by `Clinic.Api` PID 2692. | Failed. Debug API binaries were locked by `Clinic.Api` PID 2692. Debug builds of `Clinic.Application`, `Clinic.Sync` and `Clinic.Infrastructure` passed with 0 warnings and 0 errors. |
| `dotnet build Clinic.slnx -c Release` | Passed, 0 warnings, 0 errors | Passed, 0 warnings, 0 errors |
| `dotnet test tests/Clinic.Tests/Clinic.Tests.csproj -c Release --filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"` | 475 passed, 1 failed, 21 skipped, 497 total | 496 passed, 1 failed, 22 skipped, 519 total |
| `dotnet ef migrations has-pending-model-changes --project src/Clinic.Infrastructure --startup-project src/Clinic.Api --configuration Release --no-build` | No pending model changes | No pending model changes |
| `dotnet test tests/Dentrooper360SyncService.Tests/Dentrooper360SyncService.Tests.csproj -c Release --filter "FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests"` | 239 passed, 0 failed, 0 skipped, 239 total | 239 passed, 0 failed, 0 skipped, 239 total |
| `dotnet test tests/Dentrooper360SyncService.Sync.Tests/Dentrooper360SyncService.Sync.Tests.csproj -c Release` | 15 passed, 0 failed, 0 skipped, 15 total | 15 passed, 0 failed, 0 skipped, 15 total |

The remaining expected backend failure is the pre-existing `CorePushEngineTests.Payment_MissingRequiredCurrency_SkipsTheRow`.

P1-04 remediation added 21 backend tests that now run and 1 skipped SQL Server test. The filtered backend total increased from 497 to 519. Passed tests increased from 475 to 496. Skipped tests increased from 21 to 22.

Targeted Release run of remediation and migration-source tests: 21 passed, 0 failed, 0 skipped, 21 total.

Targeted Release run of Worker Core pull tests: 25 passed, 0 failed, 0 skipped, 25 total.

Worker tests emit existing NU1902 and NU1903 advisories for `System.Security.Cryptography.Pkcs` 9.0.11. No dependency change was made.

Not run without authorization: isolated SQL Server migration apply/rollback, development database migrate, Core SQL, unfiltered `PersonPhotoSqlServerWorkflowTests`, SQL Server auth integration tests, and operational Core apply.

## Tests completed now

- Identical claimed payloads across retries
- Same-operator changes after claim do not mutate the frozen payload
- Different operators cannot own the same pending entity; a refused update rolls back the clinical mutation
- Different branch contexts and different original Core operator identifiers are not merged
- Same-operator merge across login sessions preserves original authorship and session
- Concurrent operators cannot establish duplicate Pending ownership
- Concurrent claims keep a single Processing owner
- Concurrent same-operator updates keep a single Pending owner
- Claim-versus-update races do not rewrite a claimed payload
- Unique Pending index rejects a second open Pending row
- Stable `operation_id` binding; missing, forged, mismatched and ambiguous acknowledgements are rejected
- Successful create ack stores the live Core identifier and clears the frozen payload
- Older Worker compatibility: closed dispatch gate does not claim clinical operations and does not block Core-to-mobile push
- Temporary `CORE_APPLY_ATTRIBUTION_PENDING` leaves Processing and does not complete the operation
- Session expiration after acceptance leaves Pending work; with the gate open the accepted work remains claimable
- Tenant isolation rejects a foreign-batch acknowledgement

## Prepared SQL Server verification

These checks are prepared and were not executed:

1. Isolated apply and rollback of `20261231065116_FreezeClaimedOutboxPayloads` on a non-Core catalog.
2. Confirmation that the migration adds nullable `claimed_payload` and the two unique filtered indexes without deleting or rewriting existing outbox rows.
3. SQL Server refusal of a second Pending or second Processing row for the same `(customer_id, entity_type, entity_id)`.
4. SQL Server claim concurrency using the `ExecuteUpdate` Pending predicate.

Prepared isolated-catalog inspection, for maintainer execution only:

```sql
-- Isolated backend catalog only. Do not run against any Core database.
SELECT COL_LENGTH('dbo.mobile_sync_outbox', 'claimed_payload') AS claimed_payload_length;
SELECT name, is_unique, filter_definition
FROM sys.indexes
WHERE object_id = OBJECT_ID('dbo.mobile_sync_outbox')
  AND name IN (
      'UX_mobile_sync_outbox_pending_entity',
      'UX_mobile_sync_outbox_processing_entity'
  );
```

Skipped test: `P104RemediationSqlServerMigrationTests.SqlServer_OutboxIntegrityMigration_SourceIsPrepared`. Source review: `P104RemediationMigrationSourceReviewTests`.

## Unresolved findings and owning tasks

| ID | Finding | Owner | Status |
| --- | --- | --- | --- |
| REV-306 | Isolated apply/rollback of P1-03 operator-session migrations | P1-03 | Outstanding |
| REV-307 | SQL Server confirmation of required operator identity on migrated sessions | P1-03 | Outstanding |
| REV-308 | SQL Server translation of P1-03 session writes and lockout preservation | P1-03 | Outstanding |
| REV-309 | SQL Server concurrency of login issuance versus lockout, credential change and revocation | P1-03 | Outstanding |
| P1-03 remediation SQL | Tenant FKs, monotonic activity, issuance locks and query plans | P1-03 remediation | Outstanding |
| P1-04 SQL1 | Isolated apply/rollback of `20261231061342_AttributeMobileSyncOutboxOperators` | P1-04 | Outstanding |
| P1-04 SQL2 | Isolated apply/rollback of `20261231065116_FreezeClaimedOutboxPayloads` | P1-04 remediation | Outstanding |
| REV-401 | Immutable claimed payloads | P1-04 remediation | Addressed in source; SQL Server unverified |
| REV-402 | Complete merge context | P1-04 remediation | Addressed; original branch remains null until P3-02/P3-07 |
| REV-403 | Backend-enforced apply compatibility | P1-04 remediation | Gate closed by default; P4/P5 activation outstanding |
| REV-404 | Stable operation identity | P1-04 remediation | Addressed; full P7-04 reconciliation outstanding |
| REV-405 | Review traceability | P1-04 remediation | Restored with missing-review uncertainty recorded |
| REV-406 | Concurrent operation ownership | P1-04 remediation | SQLite unique indexes verified; SQL Server unverified |
| REV-407 | Temporary unavailability | P1-04 remediation | Addressed; authoritative Core apply outstanding |
| P1-04-D1 | Mobile leftover local queue isolation | P1-05 | Deferred |
| P1-04-D2 | Original branch capture and revalidation | P3-02, P3-07 | Deferred |
| P1-04-D3 | Live Core eligibility and `CodeOperateur` stamping | P4, P5 | Deferred |

## Remaining limitations

- Clinical Core apply remains unavailable until P4/P5 stamp the trusted `CodeOperateur` and the dispatch gate is explicitly enabled.
- `claimed_payload` retains clinical JSON while an operation is Processing.
- `branch_id` remains null until session branch exists. Merge still compares the stored branch values.
- Remaining unmentioned Processing rows of an acknowledged batch may still auto-complete.
- Mobile leftover unsynced local rows remain P1-05.
- Accept-time eligibility is not a substitute for later live Core authorization before apply.
- Maintainer review of P1-04 and this remediation is required before P1-05 starts.
