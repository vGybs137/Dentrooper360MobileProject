# Core-to-mobile mapping specification

| Field | Value |
| --- | --- |
| Status | Persistence foundation, operator authentication, operator clinical sessions, outbox operator attribution, outbox integrity remediation, mobile operator-scoped local stores, P1-05 lifecycle remediation, P1-06 operator-scoped encryption keys, and P1-06 key-lifecycle remediation |
| Scope | P1-01 identity tables, P1-02 operator authentication state, P1-03 operator sessions, P1-04 outbox attribution, P1-04 outbox integrity remediation, P1-05 mobile local isolation, P1-05 lifecycle remediation, P1-06 operator-scoped SQLCipher keys and P1-06 encryption lifecycle remediation |
| Authority | Maintainer naming and mapping requirements, 2026-12-30; P1-01 remediation confirmed `ROL_NAME` and `ROL_DESCRIPTION` |
| Synchronization | Not implemented. P2-01 and P2-02 will ingest Core rows. |
| Permission evaluation | Not implemented. P3-01 will evaluate `is_allowed`. |

The mobile database uses domain-oriented names. Core table and column names stay at the integration boundary. This document records source-to-target mappings. It does not invent Core SQL types, lengths, or conversion rules.

Evidence labels:

- **Maintainer-specified** — target name or mapping given in the P1-01 naming review.
- **Documented Core concept** — named in the supplied Core/mobile reference documents.
- **Unverified** — Core SQL type, length, nullability, encoding or conversion is not confirmed from Core schema evidence.
- **Backend convention** — hosted replica storage or metadata already used by existing mobile tables.

## Tables

| Core source | Evidence | Mobile target | Notes |
| --- | --- | --- | --- |
| `TB_Operateur` | Documented Core concept | `operators` | Login account. Used by `AuthService` from P1-02. |
| `TB_ROLES` | Documented Core concept | `roles` | Tenant-scoped. Distinct from transitional `legacy_roles`. |
| `TB_Object_Roles` | Documented Core concept | `role_permissions` | Unused by authorization until P3-01. |
| `TB_Provider` | Documented Core concept | `providers` | Existing clinical identity table. Unchanged ownership. |
| Current generic mobile roles | Verified repository behavior | `legacy_roles` | Transitional rename of the former `roles` table so domain `roles` can be created. Removed after P2-01 / P3-01 no longer need generic roles. |

## `TB_Operateur` → `operators`

| Source column | Source evidence | Target column | Target type | Nullability | Transformation / resolution | Unverified details |
| --- | --- | --- | --- | --- | --- | --- |
| *(none)* | Backend convention | `id` | `uniqueidentifier` | Required | Generated internal primary key | Not a Core column |
| *(resolved from clinic connection)* | Documented isolation rule | `customer_id` | `uniqueidentifier` | Required | Tenant id is never taken from a Core row as authority | |
| `CodeOperateur` | Documented Core concept; maintainer-specified `core_id` | `core_id` | `nvarchar(150)` | Required | Store the original Core identifier as text. Unique with `customer_id`. | Core SQL type, length and format |
| `Loginname` | Documented in P2-02 field list; maintainer-specified `username` | `username` | `nvarchar(150)` | Required | Copy login name. Non-unique index `(customer_id, username)` supports P1-02 lookup. Lookup loads at most two matches. No uniqueness constraint. | Core type, length, collation, duplicate login names. P1-02 must reject an ambiguous username. Case-insensitive matching remains dependent on Core/SQL Server collation. |
| `OperateurFullName` | Maintainer-specified mapping | `display_name` | `nvarchar(200)` | Optional | Copy display name when present | Source column was not in the original P2-02 publish list. Core type, length and nullability unverified. |
| Credential / hash | P2-02 says publish a compatible protected credential/hash. Exact Core column name was not restated in the naming review. | `password` | `varchar(max)` | Required | Reuse existing server-side credential storage. Never expose hashes. P1-02 verifies this column with the existing password protector. | Exact Core credential column name, hash format and whether protection happens in sync or login |
| `IsProvider` | Documented Core concept; maintainer-specified resolution to `provider_id` | `provider_id` | `nvarchar(450)` | Optional | Resolve to the internal `providers.id` in the same `customer_id`. Do not store the raw Core `IsProvider` value in domain models. | Whether `IsProvider` is a provider identifier, a flag, or both. Resolution algorithm belongs to P2-02. |
| `ROL_ID` | Documented Core concept; maintainer-specified resolution to `role_id` | `role_id` | `uniqueidentifier` | Required | Resolve to internal `roles.id` in the same `customer_id`. | Core `ROL_ID` type. Resolution belongs to P2-01/P2-02. |
| `AllowManageAll` | Documented Core concept; maintainer-specified `can_manage_all_locations` | `can_manage_all_locations` | `bit` | Required | Preserve Core meaning: schedule all providers and all active branches/rooms; payments full list; recalls all active. Does not replace object permissions. | Core SQL type |
| `DomainUser` | Documented Core concept; maintainer-specified `can_manage_provider_locations` | `can_manage_provider_locations` | `bit` | Required | Preserve Core meaning: schedule all providers only at branches linked to the operator's provider; payments full list; recalls at the provider's locations. Does not replace object permissions. | Core SQL type |
| `Active` | Documented Core concept; maintainer-specified `is_active` | `is_active` | `bit` | Required | Preserve Core meaning: must be on, together with `ActiveOperatore`, or login fails. | Core SQL type |
| `ActiveOperatore` | Documented Core concept; maintainer-specified `is_account_enabled` | `is_account_enabled` | `bit` | Required | Preserve Core meaning: must be on, together with `Active`, or login fails. The new column name does not change that rule. | Core SQL type |
| `Islocked` | Documented Core concept; maintainer-specified `is_locked` | `is_locked` | `bit` | Required | Preserve Core meaning: login is refused while this is on. Distinct from provider lockout counters and from mobile-managed `locked_until`. | Core SQL type |
| `HasExpirydate` | Documented Core concept; maintainer-specified `has_expiry` | `has_expiry` | `bit` | Required | Preserve Core meaning: expiry is enforced only when this flag is on. | Core SQL type |
| `ExpirydateEnd` | Documented Core concept; maintainer-specified `expires_at` | `expires_at` | `datetimeoffset` | Optional | Preserve Core meaning: login is refused after this instant when `has_expiry` is on. Time-zone and inclusivity rules remain unverified. | Core SQL type and comparison rule |
| *(sync metadata)* | Backend convention | `last_synced_at`, `last_modified_at` | `datetimeoffset` | Required | Same metadata used by existing replica tables | Not Core columns |
| *(mobile authentication state)* | Backend convention; P1-02 | `failed_login_attempts` | `int` | Required | Consecutive failed operator logins. Not a Core field. | |
| *(mobile authentication state)* | Backend convention; P1-02 | `locked_until` | `datetimeoffset` | Optional | Mobile-managed temporary lockout instant. Independent of Core `is_locked`. | |
| *(mobile authentication state)* | Backend convention; P1-02 | `last_successful_login_at` | `datetimeoffset` | Optional | Instant of the latest successful operator login. | |

`provider_id` stays nullable so an operator without a resolved provider can be stored. P1-02 refuses login when `provider_id` is missing or the linked provider is ineligible.

P1-02 login looks up `(customer_id, username)`. Duplicate matches fail closed. Username uniqueness remains unenforced. Lookup loads at most two matching operators.

On SQL Server, login first tries `username` equality so `IX_operators_customer_id_username` can be used when the database collation is case-insensitive. SQL Server default collations are typically case-insensitive, but the hosted Core/SQL Server collation is unverified. Case-insensitive matching is preserved with a `LOWER(username)` fallback, which is not sargable on that index. SQLite and in-memory stores use the `LOWER(username)` path because those test providers are typically case-sensitive. Ambiguous matches, including case-variant duplicates, still fail closed. No failed-login counter is incremented for an ambiguous username.

## `TB_ROLES` → `roles`

| Source column | Source evidence | Target column | Target type | Nullability | Transformation / resolution | Unverified details |
| --- | --- | --- | --- | --- | --- | --- |
| *(none)* | Backend convention | `id` | `uniqueidentifier` | Required | Generated internal primary key | |
| *(resolved from clinic connection)* | Documented isolation rule | `customer_id` | `uniqueidentifier` | Required | | |
| `ROL_ID` | Maintainer-confirmed source column; maintainer-specified `core_id` | `core_id` | `nvarchar(150)` | Required | Store original Core role identifier as text. Unique with `customer_id`. | Core SQL type, length, format and nullability |
| `ROL_NAME` | Maintainer-confirmed source column | `name` | `nvarchar(200)` | Optional | Copy the role display name when present. | Core SQL type, length and nullability. Backend length matches operator `display_name` storage and is provisional. |
| `ROL_DESCRIPTION` | Maintainer-confirmed source column | `description` | `nvarchar(max)` | Optional | Copy the role description when present. | Core SQL type, length and nullability. Backend unbounded text matches payment `description` storage and is provisional. |
| *(sync metadata)* | Backend convention | `last_synced_at`, `last_modified_at` | `datetimeoffset` | Required | | |

## `TB_Object_Roles` → `role_permissions`

| Source column | Source evidence | Target column | Target type | Nullability | Transformation / resolution | Unverified details |
| --- | --- | --- | --- | --- | --- | --- |
| *(none)* | Backend convention | `id` | `uniqueidentifier` | Required | Generated internal primary key | |
| *(resolved from clinic connection)* | Documented isolation rule | `customer_id` | `uniqueidentifier` | Required | | |
| `ROL_ID` | Documented Core concept | `role_id` | `uniqueidentifier` | Required | Resolve to internal `roles.id` in the same customer | Resolution belongs to P2-01 |
| `OBJ_KEY` | Documented Core concept; maintainer-specified `permission_key` | `permission_key` | `nvarchar(150)` | Required | Copy the control key. Semantics remain the Core key, not the new column name. | Core length |
| `OBJ_OWNER` | Documented Core concept; maintainer-specified `permission_context` | `permission_context` | `nvarchar(150)` | Required | Copy the form/owner. Owner remains part of identity because the same key can exist on different forms. | Core length and exact owner strings |
| Visibility value | Documented as visibility; exact Core column name was not confirmed. Maintainer-specified target `is_allowed`. | `is_allowed` | `bit` | Optional | Store the mapped allow/deny only after the Core encoding is confirmed. Null remains possible so later evaluation can fail closed. | Exact Core column name, encoding, and conversion to `is_allowed` |
| *(sync metadata)* | Backend convention | `last_synced_at`, `last_modified_at` | `datetimeoffset` | Required | | |

Unique key: `(customer_id, role_id, permission_key, permission_context)`.

## `TB_Provider` → `providers`

Existing mapping is unchanged. Providers remain unique by `(customer_id, core_id)`. Clinical ownership columns stay on `providers`. Current login columns `username`, `password` and `role_id` remain until their replacement tasks.

## Semantics that column names do not change

- `can_manage_all_locations` and `can_manage_provider_locations` do not replace `role_permissions`.
- `is_account_enabled` is the Core `ActiveOperatore` gate, not a synonym for `is_active`.
- `is_locked` is the Core operator lock, not the provider login-attempt lockout and not mobile-managed operator lockout (`locked_until`).
- Duplicate operator usernames are allowed in storage until Core uniqueness is confirmed. P1-02 rejects an ambiguous `(customer_id, username)` match.
- Authentication audits store `provider_id` and nullable `operator_id` as separate identifiers. `operator_id` is a backend authentication attribution column, not a Core source column. It remains null when the operator cannot be resolved.
- Clinical sessions are stored in `operator_sessions`. `operator_id` is required. The linked `provider_id` remains a separate clinical relationship. Transport header `X-Provider-Session` is unchanged.
- Operator sessions keep tenant-aware foreign keys to operators, providers and device pairings. Pairing `customer_id` remains nullable for unpaired registrations; `principal_customer_id` is the non-null pairing principal used by the session foreign key.
- Mobile outbox rows store trusted `operator_id`, `operator_core_id` and `operator_session_id` from the authenticated operator session and tenant-scoped operator persistence. `operator_core_id` is the captured Core `CodeOperateur`. `branch_id` remains null until P3-02 and P3-07. Legacy unattributed outbox rows stay unassigned.
- Claimed Core pull operations freeze clinical JSON on `claimed_payload`, including additive `operation_id` derived from the outbox identifier. The frozen payload is cleared when the operation is Completed. Pending merge requires the same customer, operator, original Core operator identifier and original branch. Clinical Core pull remains fail-closed while `CoreSync:ClinicalApplyEnabled` is false.
- Mobile login and `/me` expose additive `operator_id`. The mobile client uses that internal operator UUID as the local-storage identity and keeps `id` as the linked clinical provider. Clinical Watermelon files are named `clinic_<customer>_<operator>`. New operator files use SecureStore key `clinic.sqliteKey.v2.<customerId>.<operatorId>` and encryption-version metadata `clinic.sqliteEncryption.v1.<customerId>.<operatorId>`. Known legacy v1 operator files may still open with `clinic.sqliteKey.v1`. Definitive provenance for an existing unbound file is persisted only after a successful open. A v2 store with a missing or invalid key does not fall back to v1. Legacy `watermelon` and `clinic_<customer>` files stay inaccessible.
- Core `Loginname` collation is unverified. Approved operator login matching remains case-insensitive until that evidence is supplied.
- `has_expiry` / `expires_at` follow Core expiry rules; comparison details remain unverified.
- Missing or null `is_allowed` must fail closed in later authorization work. Core desktop currently treats a missing permission row as visible.
- `permission_context` is part of permission identity.

## Out of scope for this foundation

- Core first-sync procedures, outbox triggers and backend ingestion
- Permission evaluation
- Dropping `legacy_roles` or provider credential columns
- Core apply stamping of `CodeOperateur` (P4-01 / P5-02)
