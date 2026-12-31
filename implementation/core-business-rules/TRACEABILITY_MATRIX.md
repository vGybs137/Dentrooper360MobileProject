# Traceability matrix

Statuses used: Not Implemented, Partially Implemented, Implemented — Unverified, Implemented — Verified, Blocked.

No task is classified as verified. Existence of related code or tests is not verification of the approved Core rules.

| ID | Title | Component | Status | Spec |
| --- | --- | --- | --- | --- |
| P1-01 | Separate operators, providers and tenant-scoped roles | Backend | Implemented — Unverified | [P1-01.md](phases/phase-01/P1-01.md) |
| P1-02 | Authenticate the Core operator | Backend | Implemented — Unverified | [P1-02.md](phases/phase-01/P1-02.md); remediation [P1-02_REMEDIATION.md](reports/P1-02_REMEDIATION.md) |
| P1-03 | Require operator session for clinical sync | Backend | Implemented — Unverified | [P1-03.md](phases/phase-01/P1-03.md); [reports/P1-03_RESULTS.md](reports/P1-03_RESULTS.md); [reports/P1-03_REMEDIATION.md](reports/P1-03_REMEDIATION.md) |
| P1-04 | Record authenticated operator on pending changes | Backend | Implemented — Unverified | [P1-04.md](phases/phase-01/P1-04.md); [reports/P1-04_RESULTS.md](reports/P1-04_RESULTS.md); [reports/P1-04_REMEDIATION.md](reports/P1-04_REMEDIATION.md) |
| P1-05 | Isolate local data and pending work per operator | Mobile | Implemented — Unverified | [P1-05.md](phases/phase-01/P1-05.md); [reports/P1-05_RESULTS.md](reports/P1-05_RESULTS.md); [reports/P1-05_REMEDIATION.md](reports/P1-05_REMEDIATION.md) |
| P1-06 | Local database encryption and key management | Mobile | Implemented — Unverified | [P1-06.md](phases/phase-01/P1-06.md); [reports/P1-06_RESULTS.md](reports/P1-06_RESULTS.md); [reports/P1-06_REMEDIATION.md](reports/P1-06_REMEDIATION.md) |
| P2-01 | Sync Core roles and object permissions | Sync | Not Implemented | [P2-01.md](phases/phase-02/P2-01.md) |
| P2-02 | Sync Core operator accounts | Sync | Not Implemented | [P2-02.md](phases/phase-02/P2-02.md) |
| P2-03 | Sync providers without a login | Sync | Not Implemented | [P2-03.md](phases/phase-02/P2-03.md) |
| P2-04 | Sync branches, rooms and provider assignments | Sync | Not Implemented | [P2-04.md](phases/phase-02/P2-04.md) |
| P2-05 | Sync branch-specific and clinic hours | Sync | Partially Implemented | [P2-05.md](phases/phase-02/P2-05.md) |
| P2-06 | Receive security changes safely | Backend | Not Implemented | [P2-06.md](phases/phase-02/P2-06.md) |
| P2-07 | High-priority security synchronization | All | Not Implemented | [P2-07.md](phases/phase-02/P2-07.md) |
| P3-01 | Enforce Core object permissions | Backend | Not Implemented | [P3-01.md](phases/phase-03/P3-01.md) |
| P3-02 | Enforce authorized branches and rooms | Backend | Not Implemented | [P3-02.md](phases/phase-03/P3-02.md) |
| P3-03 | Patient list and detail permissions | Backend | Partially Implemented | [P3-03.md](phases/phase-03/P3-03.md) |
| P3-04 | Appointment scope and action permissions | Backend | Partially Implemented | [P3-04.md](phases/phase-03/P3-04.md) |
| P3-05 | Payment and recall view permissions | Backend | Not Implemented | [P3-05.md](phases/phase-03/P3-05.md) |
| P3-06 | Context-based related-entity authorization | Backend | Not Implemented | [P3-06.md](phases/phase-03/P3-06.md) |
| P3-07 | Authorized branch switching | Backend + Mobile | Not Implemented | [P3-07.md](phases/phase-03/P3-07.md) |
| P4-01 | Revalidate patient writes and stamp CodeOperateur | Sync | Not Implemented | [P4-01.md](phases/phase-04/P4-01.md) |
| P4-02 | Core patient validation on apply | Sync | Partially Implemented | [P4-02.md](phases/phase-04/P4-02.md) |
| P4-03 | Balance and specialty checks on delete | Sync | Partially Implemented | [P4-03.md](phases/phase-04/P4-03.md) |
| P4-04 | Atomic person and patient create | Sync | Not Implemented | [P4-04.md](phases/phase-04/P4-04.md) |
| P4-05 | Report Core patient outcomes | Backend | Partially Implemented | [P4-05.md](phases/phase-04/P4-05.md) |
| P5-01 | Verify Core hours arguments | Sync | Blocked | [P5-01.md](phases/phase-05/P5-01.md) |
| P5-02 | Revalidate appointment access on apply | Sync | Not Implemented | [P5-02.md](phases/phase-05/P5-02.md) |
| P5-03 | Core appointment warnings in order | Sync | Not Implemented | [P5-03.md](phases/phase-05/P5-03.md) |
| P5-04 | Server-bound warning confirmation | Backend | Not Implemented | [P5-04.md](phases/phase-05/P5-04.md) |
| P5-05 | Distinct delete and cancel behavior | Sync | Partially Implemented | [P5-05.md](phases/phase-05/P5-05.md) |
| P5-06 | Atomic recall-to-appointment association | Sync | Not Implemented | [P5-06.md](phases/phase-05/P5-06.md) |
| P6-01 | Provider payment procedure definition | Sync | Partially Implemented | [P6-01.md](phases/phase-06/P6-01.md) |
| P6-02 | Payment projection matching Core view | Sync | Not Implemented | [P6-02.md](phases/phase-06/P6-02.md) |
| P6-03 | Authorized online payment list | Backend | Not Implemented | [P6-03.md](phases/phase-06/P6-03.md) |
| P6-04 | Three Core recall filters | Backend | Partially Implemented | [P6-04.md](phases/phase-06/P6-04.md) |
| P6-05 | Phone payments and recalls display | Mobile | Not Implemented | [P6-05.md](phases/phase-06/P6-05.md) |
| P7-01 | Permission-driven mobile UI | Mobile | Not Implemented | [P7-01.md](phases/phase-07/P7-01.md) |
| P7-02 | 24-hour offline window | Mobile | Not Implemented | [P7-02.md](phases/phase-07/P7-02.md) |
| P7-03 | Remove cached rows after scope change | Backend | Not Implemented | [P7-03.md](phases/phase-07/P7-03.md) |
| P7-04 | Complete only after Core commit | Sync | Partially Implemented | [P7-04.md](phases/phase-07/P7-04.md) |
| P7-05 | Rejection and warning outcome UI | Mobile | Not Implemented | [P7-05.md](phases/phase-07/P7-05.md) |
| P7-06 | Offline clock-manipulation protection | Mobile | Not Implemented | [P7-06.md](phases/phase-07/P7-06.md) |
| P7-08 | Private rejected-operation draft recovery | Mobile | Not Implemented | [P7-08.md](phases/phase-07/P7-08.md) |
| P8-01 | SQL package and desktop compatibility | Sync | Not Implemented | [P8-01.md](phases/phase-08/P8-01.md) |
| P8-02 | Two-tenant pipeline verification | Backend | Not Implemented | [P8-02.md](phases/phase-08/P8-02.md) |
| P8-03 | End-to-end mobile journeys | Mobile | Not Implemented | [P8-03.md](phases/phase-08/P8-03.md) |
| P8-04 | Extended security and concurrency testing | All | Not Implemented | [P8-04.md](phases/phase-08/P8-04.md) |

## Supplementary mapping

| Requirement | Mapped task | Notes |
| --- | --- | --- |
| Per customer/operator encrypted DBs and key lifecycle | P1-05 + P1-06 | Isolation vs encryption split. P1-06 source, REV-601–REV-609 remediation and REV-610–REV-612 audit corrections implemented in source; native SQLCipher verification outstanding. |
| 5–10 s security propagation | P2-07 | Not a polling interval |
| Appointment patient selection without Patient_List | P3-06 | Also D-02.7 |
| Service context authorization | P3-06 | D-02.8 |
| Branch switch without logout | P3-07 | Distinct from clinic switch |
| Pending operation original branch | P3-07 + P5-02 | Store then revalidate |
| Atomic recall appointmentId | P5-06 | |
| Clock manipulation | P7-06 | |
| Private rejected drafts | P7-08 | Complements P7-05 |
| Disabled operator apply rejection | P1-02, P2-06, P4-01, P5-02, P7-03 | Cross-cutting |
| Preserve dual-session transport | P1-03 | Adapt, do not replace |
| Payments not persisted locally | P6-03 + P6-05 | |

## Original scenario IDs

Technical reference scenarios `T-01`, `A-01`–`A-09`, `P-01`–`P-14`, `S-01`–`S-17`, `Y-01`–`Y-09`, `R-01`–`R-03`, `Z-01`–`Z-06` are mapped in [TEST_MATRIX.md](TEST_MATRIX.md).

## Outstanding review identifiers

The consolidated Phase 1 register is in [reports/PHASE_01_COMPLETION_AUDIT.md](reports/PHASE_01_COMPLETION_AUDIT.md). P1-05 recorded the identifiers below. P1-04 remediation had mapped REV-306 through REV-309 to outstanding P1-03 SQL Server items. Both records remain. No Phase 1 finding is marked resolved and verified.

| ID | Meaning | Status |
| --- | --- | --- |
| REV-105 | Isolated P1-01 SQL Server migration verification | Outstanding |
| REV-306 | Unpaired registration claim concurrency; also recorded as isolated P1-03 SQL Server apply/rollback | Outstanding |
| REV-307 | `principal_customer_id` consistency invariant; also recorded as SQL Server confirmation of required operator identity | Outstanding |
| REV-308 | Device-session-to-pairing database isolation; also recorded as SQL Server session-write translation | Outstanding |
| REV-309 | Outstanding SQL Server verification; also recorded as SQL Server login/lockout/revocation concurrency | Outstanding |
| REV-408 | Implicit completion of unmentioned acknowledged operations | Outstanding Core dispatch blocker |
| REV-409 | Reconstruction of missing frozen Processing payloads | Outstanding Core dispatch blocker |
| REV-410 | Pending/Processing ordering and SQL Server claim concurrency | Outstanding Core dispatch blocker |
| REV-411 | Worker compatibility enforcement before enabling clinical dispatch | Outstanding Core dispatch blocker |
| REV-501 | Active database access must validate live customer/operator scope | Implemented in JS; native outstanding |
| REV-502 | Database lifecycle concurrency bound to captured session generation | Implemented in JS; native outstanding |
| REV-503 | Logout immediately seals clinical access and preserves pending work | Implemented in JS; native outstanding |
| REV-504 | Synchronization bound to originating session generation | Implemented in JS; native outstanding |
| REV-505 | Mandatory matching operator identity for clinical authorization | Implemented in JS; native outstanding |
| REV-506 | Explicit registry identity for pairing versus operator stores | Implemented in JS; native outstanding |
| REV-507 | Safe demotion, deletion and pending file cleanup | Implemented in JS; native outstanding |
| REV-508 | `ClinicDatabaseManager.ts` architecture-policy reassessment | Evidence recorded; maintainer hash approval outstanding |
| REV-605 | Key rotation | Deferred. Native rekey path absent |
| REV-606 | Architecture validation | Hash lock still fails `npm run check` |
| REV-607 | Native SQLCipher verification | Outstanding |
| REV-610 | Do not persist definitive legacy encryption provenance before successful decryption | Resolved in source; native outstanding |
| REV-611 | Serialize shared pending file-deletion and key-deletion queues | Resolved in source; native outstanding |
| REV-612 | Clinical writes versus clean-state inspection and destructive removal | Resolved in source; native outstanding |

Clinical Core apply remains disabled until the required activation safeguards are implemented and verified. Phase 1 is not verified. Do not start Phase 2.
