# Clinic.Application.Security

Canonical application-layer auth surface for Dentrooper360Api.

Implementations currently live under `Clinic.Application.Auth` (services/tokens)
and are registered against Security ports (`IAuthSessionService`,
`IClinicMembershipService`, `IDevicePairingService`, `ISyncAuthorizationService`).

## Boundaries

| Area | Namespace | Responsibility |
|------|-----------|----------------|
| Claims | `Security` | JWT claim type names |
| Crypto | `Security.Crypto` | Provider password = Core salted hash or unsalted SHA-256 hex (interchangeable with desktop) |
| Sessions | `Security.Sessions` | Login, refresh, logout, me |
| Pairing | `Security.Pairing` | QR registration key → rotated device API key |
| Clinics | `Security.Clinics` | List memberships, switch/unpair clinic |
| Audit | `Security.Audit` | Durable auth audit events (`auth_audit_logs`) |
| Authorization | `Security.Authorization` | JWT-only mobile sync; core API-key sync; permission hook for future RBAC |

## Entrypoint

Call `AddApplicationSecurity(configuration)` from the API host.

## Sync protocol

WatermelonDB pull/push payload shapes stay in `Clinic.Sync`.
This module owns **who may call** sync and **what scope** they receive.
