# Risk register

| ID | Risk | Severity | Mitigation |
| --- | --- | --- | --- |
| RISK-01 | Core desktop source, Core SQL reference and original test matrix are unavailable. | High | Do not invent procedure bodies or permission semantics. Block runtime tasks that need those artifacts. Maintainer supplies evidence. |
| RISK-02 | Apply scripts call desktop procedures not shipped in this repository (`sp_Deactivate_Patient`, `sp_CancelRecall`, `sp_UpdateSubject`). Bodies unknown. | High | P4/P5 implementation must read those procedures on a development Core copy. Agents must not execute Core SQL. |
| RISK-03 | P5-01 cannot verify `DayName` or desktop `DateValidation` arguments without a Core copy. | High | Task remains Blocked until maintainer-supplied query results exist. |
| RISK-04 | Replacing provider sessions incorrectly could weaken the completed authentication architecture. | High | D-01.1: adapt identity, preserve transport, rotation, reuse detection and pairing. |
| RISK-05 | Current 2-minute sync interval and 5-minute mobile poll cannot meet 5–10 second security propagation. | High | P2-07 must choose a mechanism from existing infrastructure after measuring. Do not treat 5–10 seconds as a poll period. |
| RISK-06 | Payment and recall feeds currently depend on provider-as-operator existence. Independent provider sync (P2-03) can change which clinical rows arrive. | Medium | Sequence P2-03 before clinical filter tasks. Compare feeds on a development copy. |
| RISK-07 | `Patient.Balance` is pulled today; P4-03 forbids exposing the amount on delete rejection. | Medium | Split list/detail payloads from financial data in P3-03/P3-05. |
| RISK-08 | ISSUE-064: unsynced rows after logout can be pushed under the next clinical user. | High | P1-04 seals accepted backend outbox authorship. P1-05 isolates leftover local queues in operator-scoped SQLite files. Native verification remains outstanding. |
| RISK-09 | Unfiltered Worker tests include `PersonPhotoSqlServerWorkflowTests`, which creates a local SQL database (ISSUE-017). | Medium | Phase 8 and later verification must not treat that test as Core authorization. Agents still must not query operational Core. |
| RISK-10 | Backend Debug build failed because a running `Clinic.Api` process locked output files. | Low | Use Release builds while the local API is running, or stop the process with maintainer awareness. |
| RISK-11 | `npm run audit:ci` failed on proposed/unapproved exceptions and new advisories (ISSUE-032 family). | Medium | Do not change dependencies in this program unless a task authorizes it. Deterministic `npm run check` passed. |
| RISK-12 | NuGet High advisories on `Microsoft.Bcl.Cryptography` and `System.Security.Cryptography.Pkcs`. | Medium | Deferred dependency remediation. Do not upgrade as a side effect. |
| RISK-13 | Destructive development DB resets need explicit authorization (D-05.3). | High | Phase 8 tasks stay blocked until authorization is recorded. |
| RISK-14 | Hybrid local appointment hours currently hard-block, while Core treats some cases as confirmable warnings. | Medium | P5-03/P7-05 must align local preliminary checks with Core warning semantics without weakening Core authority. |
| RISK-15 | Older REQ-054 (7 days) and REQ-059 (provider credentials) conflict with approved decisions. | Medium | Decisions D-03.5 and D-01.2 govern this program. Record the conflict; do not silently mix rules. |
| RISK-16 | P1-01 stored Core identifiers as `nvarchar(150)` and `is_allowed` as nullable `bit` without Core schema evidence. Display-name length, credential source column, visibility conversion, and `ROL_NAME`/`ROL_DESCRIPTION` types are also unverified. | Medium | Treat those types as provisional backend storage. Confirm against maintainer-supplied Core evidence before P2-01/P2-02 ingestion. See [CORE_TO_MOBILE_MAPPING.md](CORE_TO_MOBILE_MAPPING.md). |
| RISK-17 | Duplicate operator usernames may exist in one clinic. A unique constraint would reject valid Core rows; login without ambiguity checks could authenticate the wrong operator. | High | Keep `IX_operators_customer_id_username` non-unique. P1-02 rejects an ambiguous `(customer_id, username)` match. |
| RISK-18 | Mixing Core `operators.is_locked` with mobile failed-login lockout would hide which authority locked the account. | High | P1-02 stores `failed_login_attempts`, `locked_until` and `last_successful_login_at` separately from Core `is_locked`. |
| RISK-21 | After P1-02, clinical APIs still authorized as the linked provider. Two operators sharing a provider could otherwise share clinical identity. | High | P1-03 retargets clinical authorization to required `operator_sessions.operator_id` and keeps the linked provider as a separate relationship. |
| RISK-22 | The P1-02, P1-02 remediation, P1-03, P1-03 remediation, P1-04 and P1-04 remediation migrations were generated and not applied. Isolated SQL Server apply evidence is still missing for P1-01, P1-02, `auth_audit_logs.operator_id`, `operator_sessions`, tenant-aware session relationships, outbox operator attribution, claimed payloads and open-row uniqueness. | Medium | Do not apply those migrations without authorization. Do not mark SQL Server verification complete. |
| RISK-25 | An older Worker that ignores additive Core pull operator fields could apply a new backend payload as audit author `-1`. | High | Backend `CoreSync:ClinicalApplyEnabled` defaults to false and does not dispatch attributed clinical mutations. Current Worker also fail-closes apply. Enable the gate only after P4/P5 stamp trusted `CodeOperateur`. |
| RISK-28 | Legacy clinic-wide Watermelon files remain on devices after P1-05 and are not opened for any operator. | High | Leave `watermelon` and `clinic_<customer>` inaccessible. Do not claim or migrate them without a separately authorized migration or development reset. |
| RISK-29 | `ClinicDatabaseManager.ts` contentSha256 locks fail `npm run check` after the required P1-05 lifecycle change and remediation. | Medium | Maintainer reassessment of the locked exceptions. Expected `dee86943…`, actual after remediation `0c8997ec…`. Do not update hashes without that review. |
| RISK-31 | Clinic removal now leaves another operator's sealed SQLite files on disk so unsynced work is not deleted without that operator's session. | Medium | Keep sealed foreign-operator files inaccessible. Authorize a later cleanup only after native verification. |
| RISK-30 | Clinical Core apply remains unsafe until REV-408 through REV-411 are implemented and verified. | High | Keep `CoreSync:ClinicalApplyEnabled` false. Do not treat P1-05 isolation as apply-gate authorization. |
| RISK-26 | Claimed Core pull payloads are frozen, but `claimed_payload` retains clinical JSON while an operation is Processing. | Medium | Clear the frozen payload on Completed. Do not introduce event sourcing. SQL Server uniqueness and migration apply remain unverified. |
| RISK-27 | `CORE_APPLY_ATTRIBUTION_PENDING` could be treated as a permanent clinical rejection and drop accepted work. | High | Keep the dispatch gate closed by default. Leave blocked operations Pending or Processing. Do not mark them Completed. |
| RISK-24 | Applying `20261231045321_RenameProviderSessionsToOperatorSessions` deletes clinical sessions that lack operator identity. Operators with those sessions must log in again. | Medium | Document the invalidation. Do not apply the migration to development or Core databases without maintainer authorization. |
| RISK-23 | Operator username lookup remains collation-dependent. `LOWER(username)` preserves case-insensitive matching but cannot seek `IX_operators_customer_id_username`. | Medium | Keep fail-closed case-insensitive matching until Core collation is confirmed. Verify SQL Server equality and query plans on an isolated catalog. |
| RISK-19 | The regenerated P1-01 migration was not applied to SQL Server. Source review is not a substitute for isolated SQL Server apply/rollback evidence. | Medium | Keep prepared SQL Server tests skipped until authorized. Do not apply the migration to the development or Core databases from this task. |
| RISK-20 | Unfiltered `Clinic.Tests` includes `PersonPhotoSqlServerWorkflowTests`, which recreates `Dentrooper360_Mobile_PhotoTest` (ISSUE-008). During P1-01 remediation that test applied the new migration to the dedicated catalog and then timed out while first-sync `MERGE` waited on `RESOURCE_SEMAPHORE`. | Medium | Treat the timeout as a separate verification finding. Do not use that catalog as development or Core authorization. Isolated P1-01 SQL Server tests remain skipped until authorized. |

## Missing Core evidence

- Desktop login, branch selection (`GetBranchIdOf`, `frmSelectProviderClinic`)
- `TB_ROLES`, `TB_Object_Roles`, `TB_Operateur` actual columns and indexes
- `TB_Location` hierarchy values and `TB_Provider_Location`
- `TB_Appointments_Setup.DayName` samples
- `vw_PaymentsList` and `sp_GetPaymentListByProvider` as deployed
- `GetPatientBalance`, specialty lookup, patient validation procedures
- `sp_CancelRecall` effects
- Original test matrix
