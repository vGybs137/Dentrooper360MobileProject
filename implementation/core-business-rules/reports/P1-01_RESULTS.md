# P1-01 results

| Field | Value |
| --- | --- |
| Date | 2026-12-30 |
| Branch | `feature/core-business-rules-integration` |
| Base commit | `d4e7caab49ff75aec2381b5a0f20458012e4cf89` |
| Implementation commit | `528ccfbc2dd6d42fecc42e3a098ac31c43fdd06c` |
| Task | [P1-01](../phases/phase-01/P1-01.md) |
| Mapping | [CORE_TO_MOBILE_MAPPING.md](../CORE_TO_MOBILE_MAPPING.md) |
| Remediation | [P1-01_REMEDIATION.md](P1-01_REMEDIATION.md) |
| Status | Implemented — Unverified |
| Next task | P1-02 is not started |

## Scope

Backend persistence foundation only. Public login, pairing, session, pull, push and outbox contracts were not changed. Core synchronization mappings and permission evaluation were not implemented. The EF migration was generated and not applied. No Core SQL was executed. No database reset was performed.

## Schema decisions

### Domain tables

| Table | Unique key | Tenant FKs |
| --- | --- | --- |
| `operators` | `(customer_id, core_id)` | `(customer_id, role_id)` → `roles`; optional `(customer_id, provider_id)` → `providers` |
| `roles` | `(customer_id, core_id)` | none outbound |
| `role_permissions` | `(customer_id, role_id, permission_key, permission_context)` | `(customer_id, role_id)` → `roles` |
| `providers` | existing `(customer_id, core_id)` | unchanged clinical ownership |

`providers` gained alternate key `AK_providers_customer_id_id` so the operator-to-provider FK can be tenant-aware.

`operators` also has non-unique index `IX_operators_customer_id_username` for later login lookup. Username uniqueness is not enforced.

### Transitional rename

The existing generic role table was named `roles`. Domain roles now use that name. The generic table is renamed to `legacy_roles`. Current provider login, seed data and `FK_providers_role` continue to use the generic rows. The C# lookup type is `LegacyRole`.

### Domain columns

Operator columns follow the maintainer mapping: `core_id`, `username`, `display_name`, `provider_id`, `role_id`, `can_manage_all_locations`, `can_manage_provider_locations`, `is_active`, `is_account_enabled`, `is_locked`, `has_expiry`, `expires_at`, plus existing credential and sync metadata conventions.

Role columns: `core_id`, `name`, `description`. Confirmed Core sources are `ROL_ID`, `ROL_NAME` and `ROL_DESCRIPTION`.

Permission columns: `permission_key`, `permission_context`, `is_allowed`.

Core source names remain only in [CORE_TO_MOBILE_MAPPING.md](../CORE_TO_MOBILE_MAPPING.md). New persistence models use domain names.

### Semantics preserved

- `is_account_enabled` keeps Core `ActiveOperatore` meaning.
- Manage flags do not replace role permissions.
- `permission_context` remains part of permission identity.
- Null `is_allowed` remains possible for later fail-closed evaluation.
- Core `is_locked` remains distinct from provider lockout and from later mobile-managed operator lockout.
- Column names do not change login or authorization behavior in this task.

### Unverified mappings

See the mapping specification. Still unverified: Core SQL types and lengths, `OperateurFullName` type/nullability, credential source column, `IsProvider` storage form, visibility column name/encoding, expiry comparison, and `ROL_ID` / `ROL_NAME` / `ROL_DESCRIPTION` types, lengths and nullability.

`nvarchar(150)` for Core identifiers, `nvarchar(200)` for `display_name` and `roles.name`, and unbounded `roles.description` are provisional backend storage choices.

## Changed files

Persistence:

- `backend-api/src/Clinic.Infrastructure/Persistence/Models/Operator.cs`
- `backend-api/src/Clinic.Infrastructure/Persistence/Models/Role.cs`
- `backend-api/src/Clinic.Infrastructure/Persistence/Models/RolePermission.cs`
- `backend-api/src/Clinic.Infrastructure/Persistence/Models/LegacyRole.cs`
- `backend-api/src/Clinic.Infrastructure/Persistence/Models/Provider.cs`
- matching table configurations
- `ClinicDbContext.cs`
- `20261230093738_AddOperatorsRolesAndRolePermissions` migration, Designer and snapshot

Compatibility updates so current auth/sync still compile against `legacy_roles`:

- `CorePushSyncProviderRepository.cs`
- auth/sync test factories and `CorePushEngineTests` role seeding

Tests and documentation:

- `backend-api/tests/Clinic.Tests/Persistence/OperatorRoleIsolationTests.cs`
- `backend-api/tests/Clinic.Tests/Persistence/P101MigrationSourceReviewTests.cs`
- `backend-api/tests/Clinic.Tests/Persistence/P101SqlServerMigrationTests.cs`
- implementation workspace mapping, P1-01/P1-02 specs, progress, traceability, test matrix, risk register and this report

The migration `Up` method renames `roles` to `legacy_roles`, then adds the provider alternate key and the new domain tables. It does not drop generic role rows, provider login columns or clinical tables.

The unapplied P1-01 migration `20261230093738_AddOperatorsRolesAndRolePermissions` was regenerated in place because it had not been applied. See the remediation report.

## Tests

Isolated SQLite fixtures with foreign keys enabled cover T-01, cross-tenant negatives, duplicate identifiers, role assignment, permission uniqueness, legacy-role coexistence, independent role metadata and allowed duplicate usernames.

Full backend suite vs Phase 0 Release baseline is recorded after each verification run. The remaining known failure is the pre-existing `CorePushEngineTests.Payment_MissingRequiredCurrency_SkipsTheRow`.

Not run without authorization: SQL Server migration apply, development database migrate, Core SQL.

## Limitations

- Login still authenticates `Provider`. Operators are unused until P1-02.
- Authorization still ignores role permissions until P3-01.
- Core feeds remain Phase 2.
- SQLite proved the composite constraints. The SQL Server migration was not applied.
- Isolated SQL Server migration tests are prepared and skipped unless `CLINIC_SYNC_SQL_INTEGRATION=1` is authorized.
- Unverified Core mappings remain listed in the mapping specification.

## Remaining dependencies

- Maintainer review of P1-01, remediation and the mapping specification.
- Maintainer decision whether to apply the migration to a development backend database.
- Authorization before creating or resetting SQL Server test catalogs.
- Core schema evidence before locking types or conversion rules.
- P1-02 must not start until this review is accepted.
