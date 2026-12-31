# Derived test matrix

**This is a derived matrix.** The original Core test matrix was unavailable. Scenario IDs below are reconstructed from the Technical Task Reference and approved decisions.

Do not mark a row passed without recorded evidence.

## Identity and session

| ID | Scenario | Tasks | Evidence type |
| --- | --- | --- | --- |
| T-01 | Two customers with operator 43 and role ADM remain independent | P1-01, P2-01 | Isolated backend DB. P1-01 schema evidence: `OperatorRoleIsolationTests.TwoCustomers_CanStoreOperator43AndRoleAdmIndependently` passed on SQLite. P2-01 pipeline evidence is still outstanding. |
| A-01 | Paired device without operator login cannot pull or push clinical data | P1-03 | Passed: `PairedDeviceWithoutOperatorSession_CannotAccessClinicalEndpoints`, existing `MobilePull_WithDeviceJwtButWithoutProviderSession_Returns401ProviderSessionRequired` |
| A-02 | Valid linked operator logs in even if specialty lookup fails | P1-02 | Passed: `Login_MissingSpecialty_DoesNotBlockValidOperator` on synthetic operators. |
| A-03 | Disabled, locked or expired operator cannot log in | P1-02 | Passed: disabled, account-disabled, Core-locked and expired operator login tests. |
| A-04 | Password change in Core invalidates later mobile login after sync | P2-02, P2-06 | Pipeline |
| A-05 | Disabling an operator does not remove the provider or history | P2-02, P2-03 | Pipeline |
| A-06 | Provider with no login still syncs | P2-03 | Pipeline |
| A-07 | Operator logout revokes clinical session and keeps pairing | P1-03, P1-05 | Passed: `OperatorLogout_RevokesOnlyThatClinicalSessionAndKeepsPairing`. Mobile: `providerLogout` and `operatorSessionIsolation` hardening tests. Native smoke outstanding. |
| A-08 | Operator without linked provider cannot log in | P1-02 | Passed: `Login_UnlinkedOperator_IsRejected`. |
| A-09 | Operator B cannot see or submit operator A's pending work | P1-04, P1-05 | Passed backend: `DifferentOperators_CannotModifyTheSamePendingEntity`, `AuthPhase2LifecycleContractTests.MobilePush_AttributesCreateUpdateAndDeleteToAuthenticatedProvider`. Mobile JS: `operatorSessionIsolation` independent filenames, checkpoints and session vaults. Native leftover-queue verification outstanding. |
| T-02 | Forged customer/operator ids in the body cannot change attribution or routing | P1-04, P3-02 | Passed attribution: `ForgedClientAuthorAndCustomerIds_DoNotChangeAttribution`. Branch routing remains P3-02. |

## Authorization

| ID | Scenario | Tasks |
| --- | --- | --- |
| P-01 | Missing `Patient_List` returns no patient list | P3-01, P3-03 |
| P-11 | `Patient_List` without detail keys returns list only | P3-03 |
| P-12 | `ViewPatient` or `EditPatient` opens a patient | P3-03 |
| P-14 | GUID `SyncCode` is read-only on device and rejected on apply | P3-03, P4-01 |
| S-01–S-03 | Schedule permission and branch/room scope | P3-02, P3-04 |
| S-15–S-17 | Out-of-scope appointment writes rejected | P3-04, P5-02 |
| Y-01 | Denied `Payment_List` returns no payments even for a manager | P3-05, P6-03 |
| R-01 | Denied `RecallList` returns no recalls | P3-05, P6-04 |
| SEL-01 | Appointment patient selection works without `Patient_List` and returns only selection fields | P3-06 |
| SVC-01 | Service rows follow the authorized clinical context, not a standalone service permission | P3-06 |
| BR-01 | Authorized branch switch keeps operator identity and does not require logout | P3-07 |

## Patient apply

| ID | Scenario | Tasks |
| --- | --- | --- |
| P-02–P-05 | Required fields, duplicates, file number; self-edit allowed | P4-02 |
| P-06–P-09 | Positive balance and missing specialty refuse delete; types `0`/`3` used as stored | P4-03 |
| P-10 | Failed new patient leaves no orphan person | P4-04 |
| Z-01 | Revoked operator write refused; committed write stamps `CodeOperateur` | P4-01, P5-02 |
| Z-02 | Rejected patient change is not Completed; balance amount is not returned | P4-05 |

## Appointments

| ID | Scenario | Tasks |
| --- | --- | --- |
| S-04–S-06 | Hours match Core for two branches and legacy NULL `Dep_ID` | P2-05, P5-01 |
| S-07–S-10 | Overlap scope and warning order match Core | P5-03 |
| S-11–S-13 | Confirmation id bound to operation; changed slot re-prompts | P5-04 |
| S-14 | Delete updates services and recall flags; retry is safe | P5-05 |
| R-02 | Recall flags follow appointment deletion | P5-05, P6-04 |
| RC-01 | Appointment created from a recall updates `appointmentId` in one Core transaction | P5-06 |

## Payments and recalls

| ID | Scenario | Tasks |
| --- | --- | --- |
| Y-02, Y-03, Y-09 | Restricted vs manager payment lists match documented Core rules | P6-01, P6-03 |
| Y-03–Y-06 | Advances, negatives, method `-10`, PAY/FUND identity coexistence | P6-02 |
| Y-07, Y-08 | Payments never shown offline; no local payment persistence | P6-05, P7-02 |
| R-03 | Three recall scopes match Core | P6-04 |

## Offline, rejection, security timing

| ID | Scenario | Tasks |
| --- | --- | --- |
| Z-04–Z-06 | Failed security sync cannot keep broader rights; scope shrink removes cached rows | P2-06, P7-03 |
| OFF-01 | 24 hours after last server authorization, clinical UI is blocked and pending work remains | P7-02 |
| OFF-02 | Clock rollback cannot extend the offline window beyond documented platform limits | P7-06 |
| Z-03 | Retry of a committed create does not duplicate | P7-04 |
| DRF-01 | Rejected create/edit remains a private draft and is not auto-resubmitted | P7-08, P7-05 |
| SEC-01 | Online security change reaches the phone within 5–10 seconds under healthy conditions | P2-07 |
| ISO-01 | Stale responses cannot cross operator, customer or session boundaries | P1-05, P8-04 | JS: `operatorSessionIsolation`, `operatorDatabaseLifecycle`, `clinicSessionDatabase`, `scopedRequestRetry`. Native outstanding. |

## Phase 8

| ID | Scenario | Tasks |
| --- | --- | --- |
| PKG-01 | Wizard package, grants and desktop regression on a non-production Core copy | P8-01 |
| TEN-01 | Two customers with overlapping Core ids route writes to the correct Core DB | P8-02 |
| E2E-01 | Full mobile journeys including operator switch, offline expiry, warnings and drafts | P8-03 |
| CON-01 | Concurrent duplicate, balance, session and apply races | P8-04 |

## P1-01 isolation and uniqueness

| ID | Scenario | Evidence |
| --- | --- | --- |
| T-01 | Two customers store operator 43, role ADM and independent `Payment_List` rights | Passed: `TwoCustomers_CanStoreOperator43AndRoleAdmIndependently` |
| P1-01-N1 | Duplicate operator `core_id` in one customer is rejected | Passed: `DuplicateOperatorCoreId_SameCustomer_IsRejected` |
| P1-01-N2 | Duplicate role `core_id` in one customer is rejected | Passed: `DuplicateRoleCoreId_SameCustomer_IsRejected` |
| P1-01-N3 | Duplicate permission `(customer, role, key, context)` is rejected | Passed: `DuplicatePermission_SameRoleKeyAndContext_IsRejected` |
| P1-01-N4 | Operator cannot link to another customer's provider | Passed: `Operator_CannotLinkToProviderFromAnotherCustomer` |
| P1-01-N5 | Operator cannot assign another customer's role | Passed: `Operator_CannotAssignRoleFromAnotherCustomer` |
| P1-01-N6 | Permission cannot link to another customer's role | Passed: `Permission_CannotLinkToRoleFromAnotherCustomer` |
| P1-01-N7 | Legacy provider login fields and generic roles remain | Passed: `LegacyProviderLoginFieldsAndGenericRoles_RemainIntact` |
| P1-01-N8 | Same permission key with a different context is allowed | Passed: `Permission_SameKeyDifferentContext_IsAllowed` |
| P1-01-N9 | Two operators may share one provider; a provider may have no login | Passed: `TwoOperators_MayShareOneProvider_AndProviderMayHaveNoLogin` |
| P1-01-N10 | Two customers store independent role `name` and `description` | Passed: `TwoCustomers_CanStoreIndependentRoleNameAndDescription` |
| P1-01-N11 | Duplicate operator usernames in one customer remain allowed; lookup index is non-unique | Passed: `DuplicateOperatorUsername_SameCustomer_IsAllowedUntilAuthSemanticsAreConfirmed` |
| P1-01-N12 | Regenerated migration source renames `legacy_roles` and adds required columns/indexes | Passed: `RegeneratedMigration_RenamesLegacyRolesAndAddsRequiredSchema` |
| P1-01-SQL1 | Fresh SQL Server schema creates P1-01 tables, rename, FKs, alternate keys and indexes | Prepared: `FreshSchema_CreatesDomainTablesRenameConstraintsAndIndexes`. Skipped until SQL Server test authorization. |
| P1-01-SQL2 | Upgrade from previous schema preserves legacy roles and provider FK | Prepared: `UpgradeFromPreviousSchema_PreservesLegacyRolesAndAddsDomainTables`. Skipped until SQL Server test authorization. |
| P1-01-SQL3 | Rollback restores the previous generic `roles` table | Prepared: `RollbackToPreviousSchema_RestoresGenericRolesTable`. Skipped until SQL Server test authorization. |

Full-suite comparison is recorded in [reports/P1-01_RESULTS.md](reports/P1-01_RESULTS.md) and [reports/P1-01_REMEDIATION.md](reports/P1-01_REMEDIATION.md).

## P1-02 operator authentication

| ID | Scenario | Evidence |
| --- | --- | --- |
| P1-02-A1 | Valid operator login issues a session bound to operator and linked provider | Passed: `Login_ValidOperator_IssuesSessionBoundToOperatorAndLinkedProvider` |
| P1-02-A2 | Invalid credentials and provider-credential fallback are refused | Passed: `Login_InvalidCredentials_Returns401WithoutProviderFallback` |
| P1-02-A3 | Duplicate usernames in one customer fail closed | Passed: `Login_DuplicateUsernamesInSameCustomer_FailClosed` |
| P1-02-A4 | Same username in another customer does not authenticate the foreign operator | Passed: `Login_SameUsernameInAnotherCustomer_DoesNotAuthenticateForeignOperator` |
| P1-02-A5 | Two operators sharing one provider keep independent credentials and lockout | Passed: `Login_TwoOperatorsSharingOneProvider_RemainIndependent` |
| P1-02-A6 | Successful login resets the failed-login counter without changing Core lock | Passed: `Login_Success_ResetsFailedLoginCounterWithoutChangingCoreLock` |
| P1-02-A7 | Failed login does not overwrite Core security fields | Passed: `Login_FailedAttempts_DoNotOverwriteCoreSecurityFields` |
| P1-02-A8 | Concurrent failed logins increment the operator counter atomically | Passed: `ConcurrentFailedLogins_IncrementTheOperatorCounterAtomically` |
| P1-02-R201a | Concurrent mixed success and failure cannot leave a lockout cleared by success | Passed: `ConcurrentMixedSuccessAndFailure_DoesNotClearAConcurrentLockout` |
| P1-02-R201b | Fifth failure locks; expired lockout resets on the next failure or allows success | Passed: `FifthFailedLogin_LocksTheOperatorAtomically`, `ExpiredLockout_FailureResetsTheCounterAndClearsTheLock`, `ExpiredLockout_SuccessIsAllowedAndResetsMobileState`, `ActiveLockout_SuccessDoesNotClearMobileOrCoreLockState` |
| P1-02-R202 | Username lookup is tenant-scoped, case-insensitive and fail-closed on duplicates | Passed: `AuthOperatorLookupTests` and `Login_CaseInsensitiveUsername_AuthenticatesTheSameOperator` |
| P1-02-R203 | Login success, failure and lockout audits distinguish operator and provider | Passed: `LoginAsync_Success_AuditsOperatorAndProviderSeparately`, `Login_UnresolvedUsername_LeavesOperatorAuditAttributionNull`, operator login contract audit assertions |
| P1-02-R204 | Failed session issuance does not record a successful login | Passed: `LoginAsync_FailedSessionIssuance_DoesNotRecordSuccessfulLogin` |
| P1-01-SQL1–SQL3 | Isolated P1-01 SQL Server migration apply/rollback | Still skipped. P1-02 did not mark these verified. |

P1-02 filtered Release suite: 401 passed, 1 failed, 11 skipped, 413 total. See [reports/P1-02_RESULTS.md](reports/P1-02_RESULTS.md).
P1-02 remediation filtered Release suite: 414 passed, 1 failed, 11 skipped, 426 total. See [reports/P1-02_REMEDIATION.md](reports/P1-02_REMEDIATION.md).
P1-03 filtered Release suite: 440 passed, 1 failed, 16 skipped, 457 total. See [reports/P1-03_RESULTS.md](reports/P1-03_RESULTS.md).
P1-03 remediation filtered Release suite: 459 passed, 1 failed, 20 skipped, 480 total. See [reports/P1-03_REMEDIATION.md](reports/P1-03_REMEDIATION.md).
P1-04 filtered Release suite: 475 passed, 1 failed, 21 skipped, 497 total. See [reports/P1-04_RESULTS.md](reports/P1-04_RESULTS.md).
P1-04 remediation filtered Release suite: 496 passed, 1 failed, 22 skipped, 519 total. See [reports/P1-04_REMEDIATION.md](reports/P1-04_REMEDIATION.md).
Phase 1 completion audit filtered Release suite: 496 passed, 1 failed, 22 skipped, 519 total. See [reports/PHASE_01_COMPLETION_AUDIT.md](reports/PHASE_01_COMPLETION_AUDIT.md).

## P1-03 operator sessions

| ID | Scenario | Evidence |
| --- | --- | --- |
| P1-03-A1 | Paired device without an operator session cannot access clinical endpoints | Passed: `PairedDeviceWithoutOperatorSession_CannotAccessClinicalEndpoints` |
| P1-03-A2 | Valid operator session retains device and customer binding | Passed: `ValidOperatorSession_RetainsDeviceAndCustomerBinding` |
| P1-03-A3 | Missing operator identity fails closed | Passed: `MissingOperatorIdentity_FailsClosedAndRevokesTheSession` |
| P1-03-A4 | Two operators sharing a provider remain independent | Passed: `TwoOperatorsSharingAProvider_RemainIndependentlyIdentifiable` |
| P1-03-A5 | Operator logout and operator-specific revocation | Passed: `OperatorLogout_RevokesOnlyThatClinicalSessionAndKeepsPairing`, `OperatorSpecificRevocation_DoesNotRevokeAnotherOperatorSharingTheProvider` |
| P1-03-A6 | Disabled, expired, locked and reassigned operators fail closed | Passed: `DisabledExpiredLockedAndReassignedOperators_FailClosed` |
| P1-03-A7 | Cross-tenant and cross-device sessions are rejected | Passed: `CrossTenantAndCrossDeviceSessions_AreRejected` |
| P1-03-A8 | Session expiration and activity updates | Passed: `SessionExpirationAndActivityUpdates_FollowExistingLifetimes` |
| P1-03-R206 | Concurrent and ordered failures cannot shorten an active lockout | Passed: `ActiveLockout_ConcurrentFailures_DoNotShortenExistingExpiration`, `ActiveLockout_OrderedFailures_DoNotShortenExistingExpiration` |
| P1-03-R207 | Deterministic success/lockout ordering | Passed: `OrderedSuccessThenFailures_LocksOnlyAfterTheConfiguredThreshold`, `OrderedLockoutThenSuccess_DoesNotClearAnActiveLock`, `OrderedLoginSuccessThenLockout_KeepsTheIssuedSessionUntilValidationSeesTheLock`, `OrderedLockoutThenLoginIssuance_DoesNotCreateASession` |
| P1-03-R208 | Failed login does not leave a usable session or record success | Passed: `IssueAndCompleteLogin_WrongPasswordHash_DoesNotInsertASessionOrRecordSuccess`, `IssueAndCompleteLogin_PasswordChangedBeforeIssuance_DoesNotInsertASessionOrRecordSuccess`, `IssueAndCompleteLogin_CancelledToken_DoesNotLeaveAUsableSession`, `IssueAndCompleteLogin_PersistenceFailure_DoesNotRecordSuccessOrLeaveASession` |
| P1-03-R209 | Validation cannot authorize a revoked session | Passed: `OrderedRevocationThenValidation_DoesNotAuthorizeTheRevokedSession`, `OrderedValidationThenRevocation_AllowsTheCompletedValidationThenRejectsLaterRequests`, `ConcurrentValidationAndRevocation_DoesNotAuthorizeARevokedSession` |
| P1-03-R210 | Session validation query count remains bounded | Passed: `ValidateAndTouch_QueryCount_DoesNotIncludeASeparateProviderLookupInTheSessionService` measured 6 SQLite commands after remediation; P1-03 baseline was 10 |
| P1-03-SQL1 | Isolated SQL Server operator-session schema and independence | Skipped pending authorization: `P103SqlServerAuthIntegrationTests` |
| P1-03-SQL2 | Isolated SQL Server apply/rollback of the operator-session rename and tenant-relationship migration | Skipped pending authorization: `P103SqlServerMigrationTests` |
| P1-03-R301 | Database rejects cross-tenant and mismatched-device operator-session relationships | Passed: `CrossTenantProviderRelationship_CannotBePersisted`, `CrossTenantPairingRelationship_CannotBePersisted`, `MismatchedDevicePairingRelationship_CannotBePersisted`, `UnpairedDeviceRegistration_CanPersistWithNullCustomerId`, `UnpairedRegistration_CanBeClaimedThenPersistAnOperatorSession`, `PairingRemoval_StillCascadesOperatorSessions` |
| P1-03-R302 | Concurrent or out-of-order activity cannot move session timestamps backwards or revive expired sessions | Passed: `OutOfOrderActivityUpdate_DoesNotMoveLastActivityOrSlidingExpiryBackwards`, `ActivityUpdate_DoesNotReviveExpiredOrRevokedSessions`, `SlidingExpiry_NeverExceedsAbsoluteExpiry` |
| P1-03-R303 | Session validation avoids credential material and stays below the P1-03 query-count baseline | Passed: `ValidateAndTouch_QueryCount_DoesNotIncludeASeparateProviderLookupInTheSessionService` measured 6 SQLite commands and no password column |
| P1-03-R304 | Issuance cannot survive a concurrent operator, provider or registration revocation | Passed: ordered disable/issue, issue/revoke, provider deactivation/issue, issue/provider-revoke, registration revoke/issue, issue/registration-revoke, and `ConcurrentIssuanceAndOperatorRevocation_DoesNotLeaveAnActiveSessionForARevokedOperator` |
| P1-03-R305 | Final validation rejects a session that expires, is revoked or loses required identity during the request | Passed: `FinalValidation_RejectsASessionThatExpiresDuringTheRequest` |
| P1-03-SQL3 | Isolated SQL Server tenant FKs, cross-tenant insert refusal and credential-hash seek preparation | Skipped pending authorization: `P103RemediationSqlServerTests` |

## P1-04 trusted outbox attribution

| ID | Scenario | Evidence |
| --- | --- | --- |
| P1-04-A1 | Patient create, update and delete stamp trusted operator attribution, including related person rows | Passed: `PatientCreateUpdateDelete_StampTrustedOperatorAttribution` |
| P1-04-A2 | Two operators sharing one provider keep independent outbox authors | Passed: `TwoOperatorsSharingAProvider_KeepIndependentOutboxAuthors` |
| P1-04-A3 | Forged client author and customer identifiers do not change attribution | Passed: `ForgedClientAuthorAndCustomerIds_DoNotChangeAttribution` |
| P1-04-A4 | Cross-tenant operator references cannot be persisted | Passed on SQLite: `CrossTenantOperatorReference_CannotBePersisted` |
| P1-04-A5 | Different operators cannot modify the same pending entity | Passed: `DifferentOperators_CannotModifyTheSamePendingEntity` |
| P1-04-A6 | Same-operator create-then-update merge preserves author | Passed: `SameOperator_MergesCreateThenUpdateWithoutChangingAuthor` |
| P1-04-A7 | Attribution survives retry and acknowledgement | Passed: `Attribution_SurvivesRetryAndAcknowledgement` |
| P1-04-A8 | Disabled or locked operators cannot submit new mutations | Passed: `DisabledOperator_CannotSubmitNewMutations`, `LockedOperator_CannotSubmitNewMutations` |
| P1-04-A9 | Legacy unattributed operations are not claimed or reassigned | Passed: `LegacyUnattributedOperations_AreNotClaimedOrReassigned` |
| P1-04-A10 | Session logout, expiry or deletion after acceptance does not delete pending operations | Passed: `SessionLogoutAfterAcceptance_DoesNotDeletePendingOperations`, `SessionExpirationAndDeletionAfterAcceptance_DoesNotDeletePendingOperations` |
| P1-04-A11 | Failed cross-operator push rolls back the clinical mutation and outbox | Passed: `FailedPush_RollsBackClinicalMutationAndOutbox` |
| P1-04-A12 | Concurrent mutations preserve a single trusted author | Passed: `ConcurrentMutations_PreserveASingleTrustedAuthor` |
| P1-04-A13 | Appointment authorship is stored separately from the clinical provider | Passed: `AppointmentMutation_RecordsOperatorSeparatelyFromClinicalProvider` |
| P1-04-A14 | Core pull payloads carry attribution and do not emit `-1` for new operations | Passed: `Attribution_SurvivesRetryAndAcknowledgement`, `AppointmentMutation_RecordsOperatorSeparatelyFromClinicalProvider` |
| P1-04-A15 | Worker contracts reject missing or `-1` authors and do not apply attributed operations as `-1` | Passed: Worker `Missing_or_legacy_author_is_rejected_before_apply` and fail-closed Core pull handler tests |
| P1-04-SQL1 | Isolated SQL Server apply/rollback of the outbox attribution migration | Skipped pending authorization: `P104SqlServerMigrationTests` |
| P1-04-D1 | Mobile leftover local queue cannot be submitted by the next operator | Implemented in P1-05 as separate operator SQLite files. Native verification outstanding. |
| P1-04-D2 | Original branch is stored and later revalidated | Deferred to P3-02 and P3-07. Column exists and remains null. |
| P1-04-D3 | Core apply revalidates eligibility and stamps `CodeOperateur` | Deferred to P4 and P5 |

## P1-04 outbox integrity remediation

| ID | Scenario | Evidence |
| --- | --- | --- |
| P1-04-R401 | Claimed payloads stay identical across retries and same-operator post-claim changes | Passed: `ClaimedPayload_IsIdenticalAcrossRetries`, `SameOperatorChangeAfterClaim_DoesNotMutateFrozenPayload`, `ClaimVersusSameOperatorUpdate_DoesNotRewriteAClaimedPayload` |
| P1-04-R402 | Merge requires the same customer, operator, original Core operator identifier and original branch; session id does not block same-operator merge | Passed: `DifferentBranchContexts_AreNotMerged`, `DifferentOperatorCoreId_IsNotMerged`, `SameOperator_CanMergeAcrossLoginSessions` |
| P1-04-R403 | Closed backend dispatch gate does not claim clinical operations and does not block Core-to-mobile push | Passed: `ClosedDispatchGate_DoesNotClaimClinicalOperations`, `ClosedDispatchGate_DoesNotBlockCoreToMobilePush` |
| P1-04-R404 | Acknowledgements bind by stable `operation_id`, tenant and batch | Passed: `Acknowledgement_RequiresBoundOperationId`, `AmbiguousAcknowledgement_IsRejectedWithoutCompletingTheBatch`, `TenantIsolation_RejectsForeignBatchAcknowledgement` |
| P1-04-R406 | Concurrent ownership and claiming keep a single open owner | Passed: `ConcurrentOperators_CannotEstablishDuplicatePendingOwnership`, `ConcurrentClaims_KeepASingleProcessingOwner`, `ConcurrentSameOperatorUpdates_KeepASinglePendingOwner`, `UniquePendingIndex_RejectsASecondOpenPendingRow` |
| P1-04-R407 | Temporary attribution-pending unavailability preserves Processing work | Passed: `TemporaryAttributionPendingAck_LeavesProcessingAndDoesNotComplete` |
| P1-04-R408 | Session expiration after acceptance preserves accepted work | Passed: `SessionExpirationAfterAcceptance_LeavesPendingWorkWhenGateIsClosed`, `SessionExpirationAfterAcceptance_LeavesPendingWorkClaimableWhenGateIsOpen` |
| P1-04-R409 | Successful create ack stores the live Core identifier and clears the frozen payload | Passed: `SuccessfulCreateAck_StoresLiveCoreIdAndClearsFrozenPayload` |
| P1-04-SQL2 | Isolated SQL Server apply/rollback of the claimed-payload and uniqueness migration | Skipped pending authorization: `P104RemediationSqlServerMigrationTests` |

## P1-05 operator-scoped local isolation

| ID | Scenario | Evidence |
| --- | --- | --- |
| P1-05-A1 | Two operators in one customer keep independent databases, checkpoints and sessions | JS: `operatorSessionIsolation`. Native outstanding. |
| P1-05-A2 | Identical operator identifiers in two customers stay independent | JS: `operatorSessionIsolation`. |
| P1-05-A3 | Two operators sharing one clinical provider keep independent local stores | JS: `operatorSessionIsolation` uses one shared provider id. |
| P1-05-A4 | Operator session vault keys do not leak across operators | JS: `operatorSessionIsolation`, `providerLogout`. |
| P1-05-A5 | Missing or malformed operator identity fails closed | JS: `canonicalOperatorId`, `operatorSessionIsolation`, `authGate`. |
| P1-05-A6 | Legacy `watermelon` and `clinic_<customer>` names are refused | JS: `operatorSessionIsolation`. Native outstanding. |
| P1-05-A7 | Pairing registry rows do not claim a clinical file | JS: `operatorSessionIsolation`, `phase5SessionIsolation`. |
| P1-05-A8 | Stale HTTP responses cannot retry under a new operator | JS: `scopedRequestRetry`. |
| P1-05-A9 | Logout preserves pairing and does not expose the next operator's credentials | JS: `providerLogout`, `finalAcceptanceHardening`. Native outstanding. |
| P1-05-A10 | Offline logout records operator-scoped deferred revocation | JS: `finalAcceptanceHardening`, `operatorSessionIsolation`. |
| P1-05-A11 | Returning operator recovers that operator's stored session and checkpoint | JS: `operatorSessionIsolation`. Native pending-work recovery outstanding. |
| P1-05-A12 | UI database selection requires matching operator | JS: `clinicSessionDatabase`. |
| P1-05-R1 | Stale active database access after logout fails closed | JS: `operatorDatabaseLifecycle`. Native outstanding. |
| P1-05-R2 | Operator switch during database opening discards the stale handle | JS: `operatorDatabaseLifecycle`. Native outstanding. |
| P1-05-R3 | Same-operator re-login cannot revive a pre-logout synchronization scope | JS: `operatorDatabaseLifecycle`, `operatorSessionIsolation`. |
| P1-05-R4 | Immediate offline logout seals clinical access and keeps pairing | JS: `operatorDatabaseLifecycle`, `providerLogout`. Native outstanding. |
| P1-05-R5 | Missing or mismatched operator identity fails closed | JS: `operatorDatabaseLifecycle`, `authGate`. |
| P1-05-R6 | Pairing-only registry access does not claim a clinical operator row | JS: `operatorDatabaseLifecycle`, `phase5SessionIsolation`. |
| P1-05-R7 | Concurrent registry updates keep customer and operator rows independent | JS: `operatorDatabaseLifecycle`. |
| P1-05-R8 | Warm-budget demotion does not open, drain, close or delete a foreign-operator database | JS: `operatorDatabaseLifecycle`. |
| P1-05-R9 | Sealed pending work and checkpoints stay with the original operator | JS: `operatorDatabaseLifecycle`, `operatorSessionIsolation`. Native outstanding. |
| P1-05-R10 | Old-session callbacks cannot update a newly authenticated session | JS: `operatorDatabaseLifecycle`. |
| P1-05-R11 | Concurrent database opening and closing cannot publish a stale handle | JS: `operatorDatabaseLifecycle`. |
| P1-05-R12 | Existing device pairing, session restoration and refresh remain intact | JS: `phase5SessionIsolation`, `providerSessionRestore`, `scopedRequestRetry`, `finalAcceptanceHardening`. |
| P1-05-N1 | Native SQLCipher open of operator-scoped files, logout, switch and restart | Not completed. Android device `SM_S918B` attached over wireless ADB; this remediation was not rebuilt onto the device and no two-operator SQLCipher journey was run. iOS tools unavailable. |

## P1-06 operator-scoped encryption and key management

| ID | Scenario | Evidence |
| --- | --- | --- |
| P1-06-A1 | Two operators in one customer receive independent SQLCipher keys | JS: `operatorSqliteKeyLifecycle`. Native outstanding. |
| P1-06-A2 | The same operator identifier in two customers receives independent keys | JS: `operatorSqliteKeyLifecycle`. |
| P1-06-A3 | Concurrent first-time key creation stores one stable key | JS: `operatorSqliteKeyLifecycle`, `operatorSqliteLifecycleRemediation`. |
| P1-06-A4 | Logout and re-login retrieve the original operator key | JS: `operatorSqliteKeyLifecycle`. Native outstanding. |
| P1-06-A5 | An existing encrypted database with a missing key fails closed and is left in place | JS: `operatorSqliteKeyLifecycle`, `operatorSqliteLifecycleRemediation`. Native outstanding. |
| P1-06-A6 | A plaintext clinic database is refused | JS: `operatorSqliteKeyLifecycle`, `sqliteHeader`. Native outstanding. |
| P1-06-A7 | Filename or key-scope mismatch is refused | JS: `operatorSqliteKeyLifecycle`, `sqliteKeyFormat`. |
| P1-06-A8 | A stale session cannot retrieve another session's key | JS: `operatorSqliteKeyLifecycle`. |
| P1-06-A9 | Pending work keeps the operator key | JS: `operatorSqliteKeyLifecycle`. |
| P1-06-A10 | Clean clinic removal destroys the operator v2 key after files are gone | JS: `operatorSqliteKeyLifecycle`. Native outstanding. |
| P1-06-A11 | Interrupted deletion keeps the key until files are gone, then recovers | JS: `operatorSqliteKeyLifecycle`. |
| P1-06-A12 | Known legacy v1 files open with the retained v1 key and do not create a replacement v2 key | JS: `operatorSqliteKeyLifecycle`, `operatorSqliteLifecycleRemediation`. Native outstanding. |
| P1-06-R509 | Stale activation cannot seal a newer session's database | JS: `operatorDatabaseLifecycle`. |
| P1-06-R510 | A missing database handle is not treated as a clean store | JS: `operatorDatabaseLifecycle`. |
| P1-06-R511 | Demotion after a session change does not close or delete the store | JS: `operatorDatabaseLifecycle`. |
| P1-06-R512 | Logout seals clinical access before storage or network waits | JS: `operatorDatabaseLifecycle`, `finalAcceptanceHardening`. |
| P1-06-R513 | A mismatched registry filename is refused | JS: `operatorDatabaseLifecycle`. |
| P1-06-R14 | Existing authentication, pairing, logout and synchronization isolation remain intact | JS: `providerLogout`, `operatorSessionIsolation`, `phase5SessionIsolation`, `finalAcceptanceHardening`. |
| P1-06-R601 | New databases persist v2 encryption metadata; unknown provenance fails closed; v2 files with a missing key do not use v1 | JS: `operatorSqliteLifecycleRemediation`, `sqliteKeyFormat`. |
| P1-06-R602 | Open, delete, demotion and key retrieval serialize on the per-store lifecycle lock | JS: `operatorSqliteLifecycleRemediation`, `operatorDatabaseLifecycle`. |
| P1-06-R603 | Unreadable headers and leftover sidecars are not treated as confirmed absence | JS: `operatorSqliteLifecycleRemediation`. |
| P1-06-R604 | Recreate versus deferred deletion keeps the newer incarnation; malformed pending records fail closed | JS: `operatorSqliteLifecycleRemediation`. |
| P1-06-R608 | Concurrent key creation and missing index registration remain recoverable | JS: `operatorSqliteLifecycleRemediation`. |
| P1-06-R609 | Malformed keys and SecureStore failures do not create replacement keys | JS: `operatorSqliteLifecycleRemediation`. |
| P1-06-N1 | Native SQLCipher operator-key isolation, wrong-key rejection, logout seal, restart, deletion and legacy compatibility | Not completed. Android `SM-S918B` was attached; the installed client was not rebuilt with this remediation; no `clinic_<customer>_<operator>` files were present; live device data was not reset. iOS tools unavailable. JavaScript tests are not native encryption evidence. |

## Phase 1 completion audit

| ID | Scenario | Evidence |
| --- | --- | --- |
| P1-AUD-610a | Unbound legacy v1 file is not bound before successful open | JS: `operatorSqlitePhase1Audit`. Native outstanding. |
| P1-AUD-610b | Failed open leaves encryption provenance unbound | JS: `operatorSqlitePhase1Audit`. Native outstanding. |
| P1-AUD-611a | Concurrent pending file-deletion queues keep both operator obligations | JS: `operatorSqlitePhase1Audit`. Native outstanding. |
| P1-AUD-611b | Cancel of one operator deletion obligation does not drop another operator | JS: `operatorSqlitePhase1Audit`. Native outstanding. |
| P1-AUD-612a | In-flight clinical write is not treated as a clean store during deletion | JS: `operatorSqlitePhase1Audit`. Native outstanding. |
| P1-AUD-612b | Previously obtained handle cannot write while deletion is sealed | JS: `operatorSqlitePhase1Audit`. Native outstanding. |
| P1-AUD-612c | Inspect-open handle cannot write while removal is sealed | JS: `operatorSqlitePhase1Audit`. Native outstanding. |
| P1-AUD-SQL | Isolated SQL Server apply, upgrade, rollback, tenant FKs, concurrency, claimed payloads and query plans | Plan recorded. Not executed. |
| P1-AUD-N1 | Native Android and iOS matrix for two customers, two shared-provider operators, keys, logout, switch, restart and incarnation safety | Plan recorded. Not executed. Android device inspected without rebuild or reset. iOS tools unavailable. |

JavaScript tests are not native verification. SQL Server tests remain skipped.

## Tests that cannot run in Phase 0

- Any test that executes SQL against a Core database (agent prohibition).
- Native Android/iOS smoke (not in CI).
- Backend SQL Server auth integration tests (opt-in unset; skipped in baseline).
- Installer/lifecycle integration tests (excluded from baseline).
