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
| Claims | `Security` | JWT claim type names |
| Scope mapping | `Security` | `MobileSyncScopeMapper`, shared by clinics, tokens, and Sync |
| Authentication | `Security.Authentication` | Provider lookup, lockout defaults, CRM customer validation port, login and verify-customer request validation |
| Crypto | `Security.Crypto` | Provider passwords stored unchanged as a Core hash: unsalted SHA-256 hex, salted Core hash (base64 digest with salt), or desktop salted-MD5 hash. Login verifies plaintext against those stored forms. Interchangeable with desktop. Also API-key hashing, core JWT key derivation, and shared-secret comparison. |
| Sessions | `Security.Sessions` | Login, refresh, logout, me. Core customer verification issues a core JWT session. |
| Tokens | `Security.Tokens` | JWT issuance and validation, refresh and session-refresh services, token records and repository ports |
| Pairing | `Security.Pairing` | Pair a device to a customer after CRM customer/product validation. Stores a hashed device API key, returns that key once, and issues a device JWT. Re-pairing the same customer rotates the stored device API key. A live pairing is a row for that device and clinic with `PairedAt` set. |
| Clinics | `Security.Clinics` | List memberships, switch/unpair clinic |
| Options | `Security.Options` | `JwtOptions` and `CrmOptions` configuration bindings |
| Audit | `Security.Audit` | Durable auth audit events (`auth_audit_logs`) |
| Authorization | `Security.Authorization` | Mobile sync requires a device JWT whose `customer_id` matches the body, plus a live pairing for that device and clinic. Core sync requires a core JWT whose `customer_id` matches the body and that includes `product_id`. Permission hook for future RBAC. |

## Entrypoint

Call `AddApplicationSecurity(configuration)` from the API host.

## Sync protocol

Public WatermelonDB pull/push payload shapes are owned by `Clinic.Contracts`.
This module owns **who may call** sync and **what scope** they receive.
