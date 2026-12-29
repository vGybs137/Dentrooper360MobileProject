# Derived test matrix

**This is a derived matrix.** The original Core test matrix was unavailable. Scenario IDs below are reconstructed from the Technical Task Reference and approved decisions. None of these tests has been executed for this program.

Do not mark a row passed without recorded evidence.

## Identity and session

| ID | Scenario | Tasks | Evidence type |
| --- | --- | --- | --- |
| T-01 | Two customers with operator 43 and role ADM remain independent | P1-01, P2-01 | Isolated backend DB |
| A-01 | Paired device without operator login cannot pull or push clinical data | P1-03 | API contract |
| A-02 | Valid linked operator logs in even if specialty lookup fails | P1-02 | API + synthetic operators |
| A-03 | Disabled, locked or expired operator cannot log in | P1-02 | API |
| A-04 | Password change in Core invalidates later mobile login after sync | P2-02, P2-06 | Pipeline |
| A-05 | Disabling an operator does not remove the provider or history | P2-02, P2-03 | Pipeline |
| A-06 | Provider with no login still syncs | P2-03 | Pipeline |
| A-07 | Operator logout revokes clinical session and keeps pairing | P1-03, P1-05 | API + mobile |
| A-08 | Operator without linked provider cannot log in | P1-02 | API |
| A-09 | Operator B cannot see or submit operator A's pending work | P1-04, P1-05 | API + mobile |
| T-02 | Forged customer/operator ids in the body cannot change attribution or routing | P1-04, P3-02 | API |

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
| ISO-01 | Stale responses cannot cross operator, customer or session boundaries | P1-05, P8-04 |

## Phase 8

| ID | Scenario | Tasks |
| --- | --- | --- |
| PKG-01 | Wizard package, grants and desktop regression on a non-production Core copy | P8-01 |
| TEN-01 | Two customers with overlapping Core ids route writes to the correct Core DB | P8-02 |
| E2E-01 | Full mobile journeys including operator switch, offline expiry, warnings and drafts | P8-03 |
| CON-01 | Concurrent duplicate, balance, session and apply races | P8-04 |

## Tests that cannot run in Phase 0

- Any test that executes SQL against a Core database (agent prohibition).
- Native Android/iOS smoke (not in CI).
- Backend SQL Server auth integration tests (opt-in unset; skipped in baseline).
- Installer/lifecycle integration tests (excluded from baseline).
