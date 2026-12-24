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
| Device refresh token | Opaque 256-bit base64url (`device_refresh`) | 30 days sliding inactivity | SHA-256 hash in `session_refresh_tokens`; single-use atomic rotation + reuse revocation (never renews provider sessions) |
| Provider session | Opaque 256-bit base64url (`X-Provider-Session`) | 7 days sliding inactivity, 30 days absolute max | SHA-256 hash in `provider_sessions`; bound to `(ProviderId, CustomerId, DevicePairingId, DeviceId)` |
| Registration recovery credential | Opaque 256-bit base64url (`registration_recovery_token`) | 365 days inactivity | SHA-256 hash in `registration_recovery_credentials`; recovers expired `DeviceSession`s only |

## Boundaries

| Area | Namespace | Responsibility |
|------|-----------|----------------|
| Claims | `Security` | JWT claim type names (`SecurityClaimTypes`) |
| Scope mapping | `Security` | `MobileSyncScopeMapper`, shared by clinics, sessions, and Sync |
| Authentication | `Security.Authentication` | Provider lookup (including deactivation detection across `Provider.DeletedAt`, `Person.DeletedAt`, `Person.IsActive`, and explicit `ProviderClinicMembership`), lockout defaults, CRM customer validation port, request validators |
| Crypto | `Security.Crypto` | Provider passwords stored unchanged as a Core hash (unsalted SHA-256 hex, salted Core base64 digest, or desktop salted-MD5 hash) for desktop/mobile interchangeability; API-key SHA-256 hashing; constant-time shared-secret comparison |
| Sessions | `Security.Sessions` | Authoritative persisted `CoreSession`, `DeviceSession`, and `ProviderSession` lifecycles; `IAuthContextAccessor` (`CoreAuthContext`, `DeviceAuthContext`, `ProviderAuthContext`); provider login, validation (deactivation, lockout, sliding/absolute expiry, registration binding), single-session provider logout vs full registration/Core logout, and `/api/auth/me` |
| Tokens | `Security.Tokens` | Core and Device HS256 JWT issuance (`JwtTokenService`), CSPRNG opaque token generation/SHA-256 hashing (`RefreshTokenGenerator`), non-destructive binding inspection, atomic single-transaction rotation, and reuse-detection revocation (`SessionRefreshTokenService`) |
| Pairing | `Security.Pairing` | QR device pairing (`PairAsync`) with CRM validation, slot caps (2 clinics/device, 3 devices/customer), one-time delivery of `registration_recovery_token`, and expired-session-only registration recovery (`RecoverAsync`) with atomic rotation, reuse detection, and strict refusal to bypass intentional revocation |
| Clinics | `Security.Clinics` | List paired clinic memberships (strictly scoped to `DeviceAuthContext.DeviceId`), switch clinic by rotating only the target registration's own `device_refresh` credential (preventing cross-registration credential issuance), and unpair clinic (deleting the pairing so the FK cascade atomically removes all associated provider sessions, device sessions, refresh tokens, and recovery credentials). Registration-wide revocation (full logout, reuse detection, device-binding mismatch, re-pair) is a single `ISessionRefreshTokenRepository.RevokeByRegistrationAsync` transaction, and provider session issuance re-checks the authenticating device session under the same registration lock. A temporary pairing lockout fails refresh with `DEVICE_LOCKED` without consuming or revoking credentials, and failed pair attempts never overwrite a paired registration's metadata. |
| Options | `Security.Options` | Strongly typed, startup-validated `JwtOptions` and `CrmOptions` configuration bindings |
| Audit | `Security.Audit` | Durable authentication and authorization audit events (`auth_audit_logs`) |
| Authorization | `Security.Authorization` | Mobile clinical sync requires both an active `DeviceSession` and an active `ProviderSession` bound to the requested `customer_id` and unlocked `DevicePairing`. Core sync requires an active `CoreSession` matching `customer_id`. |

## Clinical Audit Attribution & Deferred Scope

- `Clinic.Sync` resolves `MobileSyncContext` from `IAuthContextAccessor.Provider`, attributing `CreatedByProviderId`, `UpdatedByProviderId`, and `DeletedByProviderId` on mobile-pushed clinical entities (`MobilePushAudit`) and `ProviderId` on `MobileSyncDenied` audit events to the authenticated provider.
- Provider-specific pull record filtering (`ProviderPanel` row filtering), offline grants, account-switching UI, and local mobile database isolation remain intentionally deferred (`MobileSyncService` resolves `MobileSyncScope.FullClinic`).

## Entrypoint

Call `AddApplicationSecurity(configuration)` from the API host.
