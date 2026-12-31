# Clinic.Application.Security

Canonical application-layer authentication and authorization surface for `Dentrooper360Api`.

Implementations live under `Clinic.Application.Security`, grouped by responsibility,
and are registered against Security ports (`IAuthSessionService`,
`IClinicMembershipService`, `IDevicePairingService`, `ICoreCustomerAuthService`,
`ISyncAuthorizationService`). The public compatibility shim `AddApplicationAuth`
remains in namespace `Clinic.Application.Auth` and forwards to `AddApplicationSecurity`.

## Credential Lifetimes & Cryptographic Separation

| Credential | Format | Lifetime | Signing / Storage |
|------------|--------|----------|-------------------|
| Core access token | HS256 JWT (`token_kind = core`, `aud = Clinic.Core`) | 60 minutes (`ClockSkew = 0`) | Signed with `Jwt:CoreSigningKey`; bound to persisted `core_sessions` row |
| Core refresh token | Opaque 256-bit base64url (`core_refresh`) | 90 days sliding inactivity | SHA-256 hash in `session_refresh_tokens`; single-use atomic rotation + reuse family revocation |
| Device access token | HS256 JWT (`token_kind = device`, `aud = Clinic.Device`) | 10 minutes (`ClockSkew = 0`) | Signed with independent `Jwt:DeviceSigningKey`; bound to persisted `device_sessions` + `device_pairings` |
| Device refresh token | Opaque 256-bit base64url (`device_refresh`) | 30 days sliding inactivity | SHA-256 hash in `session_refresh_tokens`; single-use atomic rotation + reuse revocation (never renews operator sessions) |
| Operator session | Opaque 256-bit base64url (`X-Provider-Session`) | 7 days sliding inactivity, 30 days absolute max | SHA-256 hash in `operator_sessions`; bound to `(OperatorId, ProviderId, CustomerId, DevicePairingId, DeviceId)`. The operator is the authenticated clinical principal. The linked provider remains a separate clinical relationship. |
| Registration recovery credential | Opaque 256-bit base64url (`registration_recovery_token`) | 365 days inactivity | SHA-256 hash in `registration_recovery_credentials`; recovers expired `DeviceSession`s only |

## Boundaries

| Area | Namespace | Responsibility |
|------|-----------|----------------|
| Claims | `Security` | JWT claim type names (`SecurityClaimTypes`) |
| Scope mapping | `Security` | `MobileSyncScopeMapper`, shared by clinics, sessions, and Sync |
| Authentication | `Security.Authentication` | Operator lookup by `(CustomerId, username)` loads at most two matches and fails closed on missing or ambiguous usernames. Relational failed-login increment and lockout transitions are one database update. An active `locked_until` is never shortened by a later failed-login write. Login issuance and successful-login recording share one transaction. Independent Core `is_locked` and mobile `locked_until` gates, linked-provider eligibility, lockout defaults, CRM customer validation port, request validators. Provider credentials are not a login fallback. |
| Crypto | `Security.Crypto` | Provider passwords stored unchanged as a Core hash (unsalted SHA-256 hex, salted Core base64 digest, or desktop salted-MD5 hash) for desktop/mobile interchangeability with constant-time digest comparison (`CryptographicOperations.FixedTimeEquals`); API-key SHA-256 hashing; constant-time shared-secret comparison |
| Sessions | `Security.Sessions` | Authoritative persisted `CoreSession`, `DeviceSession`, and `OperatorSession` lifecycles; `IAuthContextAccessor` (`CoreAuthContext`, `DeviceAuthContext`, `OperatorAuthContext`); operator login, validation (required operator identity, deactivation, lockout, sliding/absolute expiry, registration binding, final current-time recheck), monotonic activity updates, operator-specific logout vs provider-wide and registration-wide revocation, and `/api/auth/me` |
| Tokens | `Security.Tokens` | Core and Device HS256 JWT issuance (`JwtTokenService`), CSPRNG opaque token generation/SHA-256 hashing (`RefreshTokenGenerator`), single-transaction atomic rotation with in-transaction `device_id` binding verification, and pairing-epoch-isolated reuse-detection revocation (`SessionRefreshTokenService`) |
| Pairing | `Security.Pairing` | QR device pairing (`PairAsync`) with CRM validation, slot caps (2 clinics/device, 3 devices/customer), one-time delivery of `registration_recovery_token` in a fresh recovery family per pairing epoch, and expired-session-only registration recovery (`RecoverAsync`) with atomic rotation, active-family reuse detection, and strict refusal to bypass intentional revocation |
| Clinics | `Security.Clinics` | List paired clinic memberships (strictly scoped to `DeviceAuthContext.DeviceId`), switch clinic by rotating only the target registration's own `device_refresh` credential (preventing cross-registration credential issuance), and unpair clinic (deleting the pairing so the FK cascade atomically removes all associated operator sessions, device sessions, refresh tokens, and recovery credentials). Registration-wide revocation (active-session full logout, active-epoch reuse detection, device-binding mismatch, re-pair) is a single `ISessionRefreshTokenRepository.RevokeByRegistrationAsync` transaction, historical pre-re-pair credentials cannot revoke post-re-pair sessions, and operator session issuance re-checks the authenticating device session under the same registration lock. A temporary pairing lockout fails refresh with `DEVICE_LOCKED` without consuming or revoking credentials, and failed pair attempts never overwrite a paired registration's metadata. |
| Options | `Security.Options` | Strongly typed, startup-validated `JwtOptions` (including non-Development placeholder signing-key rejection) and `CrmOptions` configuration bindings |
| Audit | `Security.Audit` | Durable authentication and authorization audit events (`auth_audit_logs`) with secret/hash metadata redaction and preserved safe classification tags (`token_kind`, `pair_kind`). Login, logout, current-user, session-validation failure, clinical denial, clinic-switch and unpair events record nullable `operator_id` separately from `provider_id` when operator identity is available. Device-only refresh and pairing events leave `operator_id` null. |
| Authorization | `Security.Authorization` | Mobile clinical sync requires both an active `DeviceSession` and an active `OperatorSession` bound to the requested `customer_id` and unlocked `DevicePairing`. Core sync requires an active `CoreSession` matching `customer_id`. |

## Authorization consistency boundary

Request authorization uses the validated operator session: customer, device and operator identity come from that session. Session validation loads eligibility without credential material, rechecks operator eligibility, provider reassignment and revocation, then rechecks again after the activity update. The final result also rechecks current server time, sliding expiration, absolute expiration, revocation and required operator identity. A valid authorization context is returned only for a session that is still eligible at that final check.

Issuance and security-driven revocation share a parent-first lock order: `device_pairings`, then `operators` and `providers`, then `operator_sessions`. Operator-wide revocation locks the operator row. Provider-wide revocation locks the provider row. Registration-wide revocation locks the pairing row.

The request-authorization consistency boundary is that completed final validation. A later request sees a subsequent revoke or expiry. That request-time check is distinct from the clinical write commit. Mandatory live Core authorization before clinical writes remain committed is a later Core-apply concern (P2-06 / P4). A previously validated session is not authority to persist clinical changes after Core eligibility has changed.

## Clinical Audit Attribution & Deferred Scope

- `Clinic.Sync` still resolves the linked provider from `IAuthContextAccessor.Operator.ProviderId` for `CreatedByProviderId`, `UpdatedByProviderId`, and `DeletedByProviderId` on mobile-pushed clinical entities. Mobile push also records trusted outbox `operator_id`, `operator_core_id` and `operator_session_id` from the validated operator session and tenant-scoped operator persistence. Client-supplied author identifiers are not authority. Claimed Core pull operations freeze `claimed_payload` and dispatch only when `CoreSync:ClinicalApplyEnabled` is true.
- `MobileSyncDenied` audits store both `operator_id` and the linked `provider_id` when an operator session is present.
- Provider-specific pull record filtering (`ProviderPanel` row filtering), offline grants, account-switching UI, and local mobile database isolation remain intentionally deferred (`MobileSyncService` resolves `MobileSyncScope.FullClinic`).

## Entrypoint

Call `AddApplicationSecurity(configuration)` from the API host.
