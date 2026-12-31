# Master implementation plan

Status: Phase 0 complete. P1-01, P1-02, P1-03, P1-04, P1-05 and P1-06 are implemented and awaiting review. P1-06 results are recorded in [reports/P1-06_RESULTS.md](reports/P1-06_RESULTS.md) and [reports/P1-06_REMEDIATION.md](reports/P1-06_REMEDIATION.md). Phase 1 requires a dedicated completion review before Phase 2.

Implement **one task at a time**. Verify that task before starting the next. Shared rules: [REQUIREMENTS.md](REQUIREMENTS.md), [DECISIONS.md](DECISIONS.md).

## Sequence

```text
P1-01 → P1-02 → P1-03 → P1-04 → P1-05 → P1-06
  → P2-01 → P2-02 → P2-03 → P2-04 → P2-05 → P2-06 → P2-07
  → P3-01 → P3-02 → P3-03 → P3-04 → P3-06 → P3-05 → P3-07
  → P4-01 → P4-02 → P4-03 → P4-04 → P4-05
  → P5-01 → P5-02 → P5-03 → P5-04 → P5-05 → P5-06
  → P6-01 → P6-02 → P6-03 → P6-04 → P6-05
  → P7-01 → P7-03 → P7-06 → P7-02 → P7-04 → P7-08 → P7-05
  → P8-01 → P8-02 → P8-04 → P8-03
```

P3-06 follows P3-04 because appointment patient selection needs the scheduling-action permission, and service-record reads need patient-detail authorization. P7-03 precedes P7-02 so reconnect revalidation exists before the 24-hour client window is enforced end-to-end. P7-08 precedes P7-05 so rejection UI can retain drafts.

## Dependencies

| Task | Depends on |
| --- | --- |
| P1-01 | None |
| P1-02 | P1-01 |
| P1-03 | P1-02 |
| P1-04 | P1-01, P1-03 |
| P1-05 | P1-03, P1-04 |
| P1-06 | P1-05 |
| P2-01 | Phase 1 complete |
| P2-02 | P2-01 |
| P2-03 | P2-01 |
| P2-04 | P2-03 |
| P2-05 | P2-04 |
| P2-06 | P2-01–P2-05 |
| P2-07 | P2-06 |
| P3-01 | Phase 2 complete |
| P3-02 | P2-04, P3-01 |
| P3-03 | P3-01 |
| P3-04 | P3-01, P3-02 |
| P3-06 | P3-03, P3-04 |
| P3-05 | P3-01, P3-02 |
| P3-07 | P3-02 |
| P4-01 | Phase 3, P1-04 |
| P4-02 | P4-01 |
| P4-03 | P4-01 |
| P4-04 | P4-01, P4-02 |
| P4-05 | P4-01–P4-04 |
| P5-01 | Phase 2 |
| P5-02 | Phase 3, P1-04 |
| P5-03 | P5-01, P5-02 |
| P5-04 | P5-03 |
| P5-05 | P5-02 |
| P5-06 | P5-02, P5-05 |
| P6-01 | Phase 3 |
| P6-02 | P6-01 |
| P6-03 | P3-05, P6-02 |
| P6-04 | P3-05, P5-05 |
| P6-05 | P6-03, P6-04 |
| P7-01 | Phases 3–6 |
| P7-03 | P2-06, Phase 3 |
| P7-06 | P1-05 |
| P7-02 | P1-05, P6-05, P7-06 |
| P7-04 | Phases 4–6 |
| P7-08 | P4-05, P5-04, P7-04 |
| P7-05 | P7-08, P7-03 |
| P8-01 | Phases 1–7 |
| P8-02 | P8-01 |
| P8-04 | P8-02 |
| P8-03 | P8-04 |

## Cross-component integration

| Concern | Backend | Sync service | Mobile |
| --- | --- | --- | --- |
| Identity | Operator tables; operator clinical session | Operator and role feeds; providers without login | Operator session; per-operator stores |
| Authorization | Fail-closed object permissions; feature scopes | Permission and location hierarchy feeds | UI from server permission map |
| Writes | Accept + outbox author; apply outcomes | Revalidate and stamp `CodeOperateur` | Pending vs committed; drafts |
| Payments | Online read API | `vw_PaymentsList` projection | No local payment persistence |
| Security latency | Session/scope version on each request | High-priority security channel (P2-07) | Revalidate on security events |
| Isolation | `CustomerId` on every new table | Tenant-routed Core apply | Customer/operator DB + request scope |

Contract changes that touch login, pull, push, outbox or SQL package grants need explicit compatibility notes in the implementing task. Do not change Core desktop tables (REQ-039). New Core procedures require maintainer approval.

## Phase completion gates

### Phase 1
Operator, tenant-scoped role and permission schema exist. Login authenticates operators. Clinical sync requires an operator session. Outbox records trusted operator identity. Mobile isolates stores. Encryption keys are operator-scoped. Dual-session transport, pairing and pending logout still pass existing tests.

### Phase 2
Roles, permissions, operators, independent providers, location hierarchy, provider-location links, provider hours and clinic hours reach the backend in dependency order. Failed security batches are not acknowledged. Online security changes meet the 5–10 second target under healthy conditions, with the chosen mechanism documented.

### Phase 3
Every clinical read/write checks real permissions and fails closed. Branch/room scope is enforced. Patient list is clinic-wide and payload-minimized. Appointment patient selection works without `Patient_List`. Service records follow context authorization. Branch switch does not require logout.

### Phase 4
Patient apply revalidates operator rights, insured `SyncCode`, Core validation, balance/specialty and person/patient atomicity. Outcomes distinguish reject vs retry. Audit user is `CodeOperateur`.

### Phase 5
Hours arguments match verified Core values. Appointment apply revalidates scope. Warnings follow Core order with server confirmation ids. Delete and cancel remain distinct. Recall association is atomic with appointment create.

### Phase 6
Payment list matches documented Core rules online-only. Recall lists match the three Core scopes. Mobile never shows cached payments offline.

### Phase 7
UI follows server permissions. Offline window is 24 hours with clock-manipulation controls. Scope shrink removes cached rows. Operations complete only after Core commit. Rejected input is kept as a private draft.

### Phase 8
SQL package and desktop compatibility verified on a non-production Core copy by the maintainer. Two-tenant routing verified. Extended security/concurrency tests recorded. Full mobile journeys pass. Production clinical sync remains disabled until separate release approval.

## First task

**P1-06** — Operator-scoped database encryption and key management. Specification: [phases/phase-01/P1-06.md](phases/phase-01/P1-06.md). Implemented — Unverified. Results: [reports/P1-06_RESULTS.md](reports/P1-06_RESULTS.md). Remediation: [reports/P1-06_REMEDIATION.md](reports/P1-06_REMEDIATION.md). Phase 1 requires a dedicated completion review. Do not start Phase 2.
