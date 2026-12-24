# Clinic.Application.Security

Canonical application-layer auth surface for Dentrooper360Api.

Implementations live under `Clinic.Application.Security`, grouped by responsibility,
and are registered against Security ports (`IAuthSessionService`,
`IClinicMembershipService`, `IDevicePairingService`, `ISyncAuthorizationService`).
The public compatibility shim `AddApplicationAuth` remains in namespace
`Clinic.Application.Auth` and forwards to `AddApplicationSecurity`.

## Boundaries

| Area | Namespace | Responsibility |
|------|-----------|----------------|
| Claims | `Security` | JWT claim type names (`SecurityClaimTypes`) |
| Scope mapping | `Security` | `MobileSyncScopeMapper`, shared by clinics, sessions, and Sync |
| Authentication | `Security.Authentication` | Provider lookup, lockout defaults, CRM customer validation port, login and verify-customer request validation |
| Crypto | `Security.Crypto` | Provider passwords stored unchanged as a Core hash: unsalted SHA-256 hex, salted Core hash (base64 digest with salt), or desktop salted-MD5 hash. Login verifies plaintext against those stored forms. Interchangeable with desktop. Also API-key hashing and constant-time shared-secret comparison. |
| Sessions | `Security.Sessions` | Authoritative persisted `CoreSession`, `DeviceSession`, and `ProviderSession` lifecycles; `IAuthContextAccessor` (`CoreAuthContext`, `DeviceAuthContext`, `ProviderAuthContext`); login (`X-Provider-Session` opaque credential), refresh (atomic opaque rotation without renewing provider sessions), logout, and me. |
| Tokens | `Security.Tokens` | Core and Device HS256 access JWT issuance (`JwtTokenService`), 256-bit CSPRNG opaque refresh token generation/SHA-256 hashing (`RefreshTokenGenerator`), atomic rotation, single consumption, and reuse-detection family revocation (`SessionRefreshTokenService`). |
| Pairing | `Security.Pairing` | Pair a device to a customer after CRM customer/product validation. Stores a hashed device API key, provisions the persisted `RegistrationRecoveryCredential` foundation (365-day inactivity), and issues a persisted `DeviceSession` + opaque refresh credential. Re-pairing the same customer rotates the stored device API key and registration recovery credential. |
| Clinics | `Security.Clinics` | List memberships, switch/unpair clinic (rotates/revokes `DeviceSession` and `ProviderSession`s) |
| Options | `Security.Options` | Strongly typed, startup-validated `JwtOptions` (`CoreSigningKey`, `DeviceSigningKey`, `CoreAudience`, `DeviceAudience`, and explicit lifetimes) and `CrmOptions` configuration bindings |
| Audit | `Security.Audit` | Durable auth audit events (`auth_audit_logs`) |
| Authorization | `Security.Authorization` | Mobile sync requires an active `DeviceSession` whose `customer_id` matches the body, plus an active unlocked `DevicePairing`. Core sync requires an active `CoreSession` whose `customer_id` matches the body. Permission hook for future RBAC. |

## Entrypoint

Call `AddApplicationSecurity(configuration)` from the API host.

## Sync protocol

Public WatermelonDB pull/push payload shapes are owned by `Clinic.Contracts`.
This module owns **who may call** sync and **what scope** they receive.
