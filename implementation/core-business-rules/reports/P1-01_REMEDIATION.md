# P1-01 post-implementation remediation

| Field | Value |
| --- | --- |
| Date | 2026-12-30 |
| Branch | `feature/core-business-rules-integration` |
| Starting commit | `528ccfbc2dd6d42fecc42e3a098ac31c43fdd06c` |
| Remediation commit | `d025327368185c167b7f0ea0b17e6b42eadb6743` |
| Task | P1-01 remediation (REV-101, REV-102, REV-103, REV-105) |
| Status | Implemented — Unverified |
| Next task | P1-02 was later implemented; see [P1-02_RESULTS.md](P1-02_RESULTS.md) |

## Findings addressed

### REV-101 — Role metadata

Domain `roles` now stores optional `name` and `description`.

Confirmed Core mapping:

| Core | Domain |
| --- | --- |
| `ROL_ID` | `core_id` |
| `ROL_NAME` | `name` |
| `ROL_DESCRIPTION` | `description` |

Backend storage follows existing conventions: `name` uses provisional `nvarchar(200)` like operator `display_name`; `description` uses provisional `nvarchar(max)` like payment `description`. Both columns are optional because Core types, lengths and nullability remain unverified.

### REV-102 — Authentication lookup index

`operators` has non-unique index `IX_operators_customer_id_username`. No unique username constraint was added.

P1-02 must reject login when `(customer_id, username)` matches more than one operator.

### REV-103 — Authentication state

[P1-02](../phases/phase-01/P1-02.md) now requires operator-specific failed-login counters, temporary mobile lockout and last successful login. Core `is_locked` stays a separate gate. Authentication code was not changed.

### REV-105 — Migration verification

The unapplied P1-01 migration was regenerated in place rather than corrected with a second migration. The original migration id was kept.

Evidence used before changing migration history:

- The original migration existed only on this feature branch, not on `origin/main`.
- P1-01 recorded that the migration was generated and not applied.
- `Clinic.Api` does not apply migrations at startup.
- Backend CI does not deploy or run `database update`.
- This remediation did not apply migrations to the development database or any Core database.

Limitation: live `__EFMigrationsHistory` on the existing development backend database was not queried.

EF again scaffolded a destructive rewrite of `roles`. The unapplied migration `Up`/`Down` methods were regenerated in place as the rename-based migration, now including `roles.name`, `roles.description` and `IX_operators_customer_id_username`. Designer and snapshot were updated to the remediated model. `dotnet ef migrations has-pending-model-changes` reported no pending changes.

Reviewed rollback: drop new tables, drop the provider alternate key, rename `legacy_roles` back to `roles`, restore PK/index names, reattach `FK_providers_role`.

Prepared isolated SQL Server tests for fresh schema creation, upgrade from `20261223202456_RefactorAuthenticationPhase1Sessions`, and rollback. Those tests stay skipped unless `CLINIC_SYNC_SQL_INTEGRATION=1` is authorized. They create only ephemeral catalogs `Dentrooper360_P101MigrationTest_<32hex>`.

## Migration

| Item | Value |
| --- | --- |
| Migration id | `20261230093738_AddOperatorsRolesAndRolePermissions` |
| History change | Regenerated in place; no corrective follow-up migration |
| Applied | No |

## Verification

- `dotnet ef migrations has-pending-model-changes`: no pending model changes.
- P1-01 isolation and source-review tests: 13 passed, 3 SQL Server migration tests skipped.
- Debug and Release builds: passed, 0 warnings, 0 errors.
- Release suite excluding the photo workflow test: 387 passed, 1 failed, 11 skipped, 399 total. The failure is the pre-existing payment test.
- Unfiltered Release suite: 387 passed, 2 failed, 11 skipped, 400 total. Additional failure: photo workflow timeout after the dedicated catalog had applied the P1-01 migration; first-sync `MERGE` waited on `RESOURCE_SEMAPHORE`.

## Remaining limitations

- Isolated SQL Server migration tests were prepared and not run.
- Development `__EFMigrationsHistory` was not queried.
- Core `ROL_NAME` / `ROL_DESCRIPTION` types, lengths and nullability remain unverified.
- Photo workflow timeout needs separate investigation; it is outside this schema remediation.

## Out of scope

P1-02 implementation, Core synchronization, username uniqueness, and development/Core database changes were not started.
