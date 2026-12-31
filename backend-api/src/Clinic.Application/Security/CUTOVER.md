# Auth Security Cutover & Migration Guide

Schema and lifecycle changes for Phase 1 + Phase 2 authentication refactoring are delivered via EF Core migrations in `Clinic.Infrastructure`:

- Provider passwords remain stored unchanged as the Core hash (unsalted SHA-256 hex, salted Core base64 digest, or desktop salted-MD5 hash) for desktop/mobile interchangeability.
- Authoritative persisted session tables: `core_sessions`, `device_sessions`, and `operator_sessions`.
- Opaque SHA-256 hashed refresh credentials in `session_refresh_tokens` with single consumption, canonical lock-order atomic rotation, and reuse-detection revocation (`provider_refresh_tokens` dropped).
- Opaque SHA-256 hashed `registration_recovery_credentials` (365-day inactivity) bound to `device_pairings`, delivered once on `POST /api/auth/pair` and rotated atomically on `POST /api/auth/recover-registration`.
- Durable audit trail in `auth_audit_logs`.

## Deployment Checklist

1. Apply pending EF Core migrations (`dotnet ef database update` or deployment pipeline migration step).
2. Configure independent `Jwt:CoreSigningKey` and `Jwt:DeviceSigningKey` (each at least 32 UTF-8 bytes, never equal, never placeholder values; startup validation rejects development placeholder markers outside `Development`/`Testing`) and explicit `AllowedHosts` via environment variables / secret store. Legacy `Jwt:Secret` and provider JWTs are removed.
3. Ensure `Crm:BaseUrl` and `Crm:ApiKey` (`X_API_KEY` / `Crm__ApiKey`) are configured.
4. Ship sync SQL package version >= 6 so Core push selects `TB_Operateur.Password`.

## Existing Registration Preservation & Mobile Cutover Behavior

- **Preserved `device_pairings` records:** Migration `20261223202456_RefactorAuthenticationPhase1Sessions` preserves all existing `device_pairings` rows (`Id`, `CustomerId`, `DeviceId`, `ProductId`, `PairedAt`, `ApiKeyHash`). Existing paired devices retain their registration identity and customer device-slot allocation (`MaxDevicesPerCustomer = 3`, `MaxCustomersPerDevice = 2`).
- **Why pre-cutover mobile tokens require one-time QR re-pairing (no authentication bypass):** Pre-refactoring mobile clients held stateless/JWT refresh tokens with no persisted `device_sessions` row and never received a `registration_recovery_token`. Accepting unpersisted JWTs or minting recovery credentials without proof of pairing would introduce an authentication bypass. Pre-cutover mobile clients therefore re-pair once using the unchanged Core QR `POST /api/auth/pair` workflow:
  - `DevicePairingService.PairAsync` matches the existing `(DeviceId, CustomerId)` row, **preserves `DevicePairing.Id`** without consuming an additional customer device slot, revokes stale registration sessions, rotates `ApiKeyHash`, and returns a persisted `DeviceSession` (`access_token`, `refresh_token`) plus `registration_recovery_token`.
  - After cutover, if a paired device is inactive for more than 30 days (`DeviceSession` expired, not revoked), the mobile client recovers a new `DeviceSession` via `POST /api/auth/recover-registration` (up to 365 days) without scanning a new QR code, and then performs normal provider login (`POST /api/auth/login`).
  - Intentional device logout (`POST /api/auth/logout` with `refresh_token`), refresh/recovery credential reuse detection, or clinic unpairing (`POST /api/auth/unpair-clinic`) revokes the recovery credential and **cannot** be bypassed via `recover-registration`.

## Windows Sync Service Cutover & Unresolved Limitations

1. **Credential migration (Phase 4):** The Windows Sync Service stores its Core credential in a versioned DPAPI record (`clinic-core-refresh.bin`, format version 2). A legacy record holding a refresh JWT is never sent; the service provisions a new installation-bound session through `GET /api/auth/verify-customer` and replaces the legacy file only on success. A legacy record holding an opaque `core_refresh` token is refreshed, replaced by an installation-bound session, and the previous session is revoked through `POST /api/auth/logout` (best effort). Pre-cutover access JWTs rejected with `INVALID_ACCESS_TOKEN` trigger one refresh, then provisioning only if the refresh credential expired naturally.
2. **`installationId` supplied but not yet mandatory:** Since Phase 4 the Windows Sync Service sends a stable per-tenant `installationId` (`core-installation.json`) on every `verify-customer` call, so new `CoreSession` rows are bound to an installation. The backend still accepts calls without it. Make it mandatory only after every deployed service has been upgraded (`ISSUE-066`).
3. **Automatic reprovisioning is limited to natural expiry:** The service reprovisions only after `REFRESH_TOKEN_EXPIRED` or `SESSION_EXPIRED`. `SESSION_REVOKED`, `REFRESH_TOKEN_REUSE_DETECTED`, `INVALID_REFRESH_TOKEN`, `CUSTOMER_INVALID`, `INVALID_API_KEY` and `AUTHENTICATION_REQUIRED` persist a blocked state that only an operator reset (saving the tenant or host in the Manager — whether the Windows Service is running or stopped) clears. `CUSTOMER_VALIDATION_UNAVAILABLE` (`503`) and other transient failures keep stored credentials and back off.
4. **Revocation is not enforceable against the shared `X-Api-Key` (`ISSUE-023`, `ISSUE-066`):** `GET /api/auth/verify-customer` remains gated by the shared static `Crm:ApiKey` (`X-Api-Key` / `X_API_KEY`). Anyone holding that key and a customer id can provision a new `CoreSession` after a revocation, from any host and with any `installationId`. The client-side block only stops the affected installation from reprovisioning automatically. Replacing static API-key bootstrap with per-installation provisioning secrets requires coordinated CRM + Windows Sync Service changes.
