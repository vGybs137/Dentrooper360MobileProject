# Clinic.Api.Security & Client Integration Contracts

HTTP-layer security gates and final Phase 2 client integration contracts for `Clinic.Api`.

## HTTP Security Components

| Type | Responsibility |
|------|----------------|
| `ClinicAuthenticationExtensions` / `AuthPolicies` | Configures independent `CoreBearer` (`Clinic.Core`) and `DeviceBearer` (`Clinic.Device`) HS256 JWT schemes (`ClockSkew = 0`), persisted `CoreSession` / `DeviceSession` validation, `X-Provider-Session` opaque operator-session credential validation (required operator identity, sliding/absolute expiry, current server time, registration binding, provider deactivation, account lockout, final revocation recheck), policies (`CoreSession`, `DeviceSession`, `OperatorSession`, `AuthenticatedSession`), and machine-readable `ApiResponse` JSON `401`/`403` challenges. `AuthPolicies.ProviderSession` remains a compatibility alias. |
| `SessionContextAuthorizationHandler` | Enforces `SessionContextRequirement` against `IAuthContextAccessor` (`CoreAuthContext`, `DeviceAuthContext`, `OperatorAuthContext`). |
| `MobileSyncAuthorizeAttribute` | Applied to `POST /api/sync/mobile/pull`, `POST /api/sync/mobile/push`, and `POST /api/sync/mobile/patient-photos`. Enforces both `DeviceAuthContext` and `OperatorAuthContext`, verifies `customer_id` matches the active device/operator registration and live unlocked `DevicePairing`, attributes `MobileSyncDenied` audits to both `OperatorId` and linked `ProviderId`, and returns `ApiResponse` JSON errors. |
| `CoreSyncAuthorizeAttribute` | Applied to `POST /api/sync/core/push`, `POST /api/sync/core/first-sync`, `POST /api/sync/core/pull`, `POST /api/sync/core/ack`, and `POST /api/sync/core/person-photos`. Requires `CoreSession` matching `customer_id`. |
| `CrmApiKeyAuthorizeAttribute` | Gates `GET /api/auth/verify-customer` with `X-Api-Key` / `X_API_KEY`, returning `AUTHENTICATION_REQUIRED` when missing and `INVALID_API_KEY` when invalid. |
| `HttpContextAuthAuditDecorator` | Attaches client IP to durable `auth_audit_logs` records (with allowlisted classification metadata such as `token_kind` / `pair_kind` and strict secret/hash redaction). Copies nullable `operator_id` separately from `provider_id`. |
| `ClinicRateLimiter` | Auth: 30/min per client IP across all 9 `AuthController` endpoints (`verify-customer`, `pair`, `recover-registration`, `login`, `me`, `refresh`, `logout`, `clinics`, `switch-clinic`, `unpair-clinic`). Sync: 600/min per clinic or paired device; 30/min per client when anonymous. |

`UseForwardedHeaders` runs first and accepts `X-Forwarded-For` / `X-Forwarded-Proto` from loopback only (IIS reverse proxy on the same host, single hop).

---

## Final Mobile Client Integration Contract

### Headers

- **Device authentication:** `Authorization: Bearer <device_access_token>` (`10m` lifetime)
- **Operator session (required on all clinical mobile endpoints and `/api/auth/me`):** `X-Provider-Session: <provider_session_token>` (`7d` inactivity, `30d` absolute lifetime). The wire header name is unchanged.

### Endpoints

1. **QR Device Pairing — `POST /api/auth/pair`** (`Anonymous`, rate-limited)
   - Request (`PairRequest`, unchanged QR workflow): `{ "customer_id", "product_id", "device_id", "device_name", "platform", "version" }`
   - Response `200 OK` (`ApiResponse<PairResponse>`): `{ "device_id", "customer_id", "paired_at", "pair_kind", "device_api_key", "access_token", "refresh_token", "expires_at", "registration_recovery_token", "registration_recovery_expires_at" }`
   - Store `access_token`, `refresh_token`, and `registration_recovery_token` in platform secure storage scoped to `(customer_id, device_id)`.

2. **Expired Device Registration Recovery — `POST /api/auth/recover-registration`** (`Anonymous`, rate-limited)
   - Use **only** when the device registration's `30d` `DeviceSession` / `refresh_token` has naturally expired (`REFRESH_TOKEN_EXPIRED` or `SESSION_EXPIRED`).
   - Request (`RecoverRegistrationRequest`): `{ "customer_id", "device_id", "recovery_token" }`
   - Response `200 OK` (`ApiResponse<RecoverRegistrationResponse>`): `{ "access_token", "refresh_token", "expires_at", "registration_recovery_token", "registration_recovery_expires_at" }`
   - Atomically supersedes the expired `DeviceSession`, issues a new `DeviceSession` + `refresh_token`, and rotates `registration_recovery_token` (single-use; replay revokes the registration's credentials and sessions). Returns `409 RECOVERY_SESSION_NOT_EXPIRED` if an active `DeviceSession` still exists, and `401 SESSION_REVOKED` if the prior session was intentionally logged out or security-revoked.

3. **Operator Login — `POST /api/auth/login`** (`DeviceSession` policy, rate-limited)
   - Headers: `Authorization: Bearer <device_access_token>`
   - Request (`LoginRequest`): `{ "username", "password", "customer_id", "device_id" }`
   - Response `200 OK` (`ApiResponse<AuthUserResponse>`): linked provider profile (`id`) plus additive `operator_id`, `provider_session_token`, `provider_session_expires_at`, and `provider_session_absolute_expires_at` in the body. The operator session is delivered only in that body. `X-Provider-Session` is a request header for subsequent authenticated calls.
   - The operator session is inserted and login success is recorded in one registration-locked transaction only while the authenticating `DeviceSession` is still active; a login racing a full device logout, reuse revocation or unpair returns `401 SESSION_REVOKED` instead of leaving an orphaned clinical session.

4. **Current User — `GET /api/auth/me`** (`OperatorSession` policy, rate-limited)
   - Headers: `Authorization: Bearer <device_access_token>` + `X-Provider-Session: <provider_session_token>`
   - Response `200 OK` (`ApiResponse<AuthUserResponse>`). `id` remains the linked provider. `operator_id` is the authenticated operator.

5. **Device Token Refresh — `POST /api/auth/refresh`** (`Anonymous`, rate-limited)
   - Request (`RefreshRequest`): `{ "refresh_token", "device_id" }`
   - Response `200 OK` (`ApiResponse<RefreshResponse>`): `{ "access_token", "refresh_token", "expires_at" }`
   - Rotates only the `DeviceSession` refresh family; **never** extends or renews `X-Provider-Session`.
   - Enforces `device_id` binding inside the same SQL transaction as refresh rotation: a `device_id` mismatch atomically revokes the active registration without inserting or committing a replacement refresh token.
   - Returns `401 DEVICE_LOCKED` while the pairing is temporarily locked (for example after repeated failed pair attempts for the device). The refresh token is not consumed and no credential is revoked; retry after the lockout.

6. **Logout — `POST /api/auth/logout`** (`Anonymous`, rate-limited)
   - **Operator-session logout (recommended for user sign-out / operator switch on a shared clinic tablet):** send `X-Provider-Session: <provider_session_token>` with body `{}`. Returns `204 No Content`, revokes **only** that operator session, preserves `DeviceSession`, `refresh_token`, other operators' sessions even when they share a provider, and `registration_recovery_token`, and allows immediate subsequent `POST /api/auth/login` without re-pairing.
   - **Full device registration session logout:** send body `{ "refresh_token": "<device_refresh_token>" }` (optionally with `X-Provider-Session`). When the token belongs to the registration's active `DeviceSession`, revokes in one transaction every `DeviceSession`, refresh token, operator session, and `registration_recovery_token` of that registration (requiring QR re-pairing afterward). Historical tokens from already-revoked or pre-re-pair epochs are idempotent `204` no-ops and cannot wipe a newly re-paired registration. Other clinic registrations on the same device are unaffected.

7. **List Paired Clinics — `GET /api/auth/clinics`** (`DeviceSession` policy, rate-limited; optional `X-Provider-Session`)
   - Strictly returns pairings/memberships bound to the authenticated `DeviceSession.DeviceId`. Listing clinics does not change the authenticated operator. On `DeviceSession`-only endpoints (`login`, `clinics`, `switch-clinic`, `unpair-clinic`, `GET /api/sync`), a stale or expired `X-Provider-Session` header is ignored so device operations continue cleanly, whereas `OperatorSession` endpoints reject with `401 PROVIDER_SESSION_*`.

8. **Switch Clinic — `POST /api/auth/switch-clinic`** (`DeviceSession` policy, rate-limited)
   - Headers: `Authorization: Bearer <current_device_access_token>`
   - Request (`SwitchClinicRequest`): `{ "customer_id": "<target_customer_id>", "device_id": "<device_id>", "refresh_token": "<target_clinic_device_refresh_token>" }`
   - Rotates **only** the target clinic registration's own `DeviceSession` (cross-registration credential issuance is rejected with `403 CLINIC_SWITCH_FORBIDDEN`) and preserves the source clinic's independent `DeviceSession`.

9. **Unpair Clinic — `POST /api/auth/unpair-clinic`** (`DeviceSession` policy, rate-limited)
   - Request (`UnpairClinicRequest`): `{ "customer_id", "device_id", "refresh_token" }`
   - Returns `204 No Content` and deletes the `DevicePairing`; the FK cascade removes every operator session, `DeviceSession`, `SessionRefreshToken`, and `RegistrationRecoveryCredential` of that `(device_id, customer_id)` registration in the same statement, so unpair is atomic. `refresh_token` is accepted for compatibility but is not required.

10. **Clinical Mobile Sync — `POST /api/sync/mobile/pull`, `POST /api/sync/mobile/push`, `POST /api/sync/mobile/patient-photos`** (`OperatorSession` policy + `MobileSyncAuthorize`)
    - Require **both** `Authorization: Bearer <device_access_token>` and `X-Provider-Session: <provider_session_token>` bound to `customer_id`. The authenticated principal is the operator. Mobile push stamps `CreatedByProviderId`, `UpdatedByProviderId`, and `DeletedByProviderId` from the linked `OperatorAuthContext.ProviderId`, and records trusted outbox operator attribution from the session. A later operator cannot submit another operator's pending mutation (`MOBILE_SYNC_PENDING_AUTHOR_CONFLICT`). Pending merge also requires the same original Core operator identifier and branch context.

---

## Final Windows Sync Service Integration Contract

1. **Bootstrap Customer Verification — `GET /api/auth/verify-customer?customerId=<guid>&productId=<id>&installationId=<optional>`** (`CrmApiKeyAuthorize`)
   - Header: `X-Api-Key: <crm_api_key>`
   - `installationId` (at most 128 characters) binds the `CoreSession` and the JWT `installation_id` claim. The Windows Sync Service sends a stable per-tenant identifier persisted in `core-installation.json`. It is an identifier, not proof of authorization.
   - Response `200 OK` (`ApiResponse<VerifyCustomerResponse>`): `{ "access_token", "refresh_token", "expires_at", "customer_id", "product_id" }`.
   - `403 CUSTOMER_INVALID` when CRM rejects the customer; `503 CUSTOMER_VALIDATION_UNAVAILABLE` when CRM cannot be reached or answers with a failure. Clients retry the latter and keep stored credentials.
2. **Core Token Refresh — `POST /api/auth/refresh`**
   - Request: `{ "refresh_token": "<core_refresh_token>" }` -> `200 OK` `{ "access_token", "refresh_token", "expires_at" }`.
3. **Core Logout — `POST /api/auth/logout`**
   - Request: `{ "refresh_token": "<core_refresh_token>" }` -> `204 No Content`.
4. **Core Sync Endpoints — `POST /api/sync/core/{push,first-sync,pull,ack,person-photos}`** (`CoreSession` policy + `CoreSyncAuthorize`)
   - Header: `Authorization: Bearer <core_access_token>` (`60m` lifetime) matching body `customer_id`.

---

## Machine-Readable Authentication & Authorization Error Codes (`ApiResponse.Errors[].Code`)

All authentication and authorization failures return `application/json` `ApiResponse` with `success = false`:

| Error Code | HTTP Status | Meaning / Client Action |
|------------|-------------|-------------------------|
| `AUTHENTICATION_REQUIRED` | `401` | Missing `Authorization: Bearer` header (or missing `X-Api-Key` on CRM-gated endpoints) |
| `ACCESS_TOKEN_EXPIRED` | `401` | Access JWT `exp` has passed; call `POST /api/auth/refresh` |
| `INVALID_ACCESS_TOKEN` | `401` | Malformed JWT, invalid signature/issuer/audience/kind, or unknown session |
| `SESSION_EXPIRED` | `401` | Persisted `CoreSession` or `DeviceSession` passed its inactivity window; mobile may call `POST /api/auth/recover-registration` |
| `SESSION_REVOKED` | `401` | Session was intentionally logged out or security-revoked; re-pairing / re-verification required |
| `INVALID_API_KEY` | `401` | Presented `X-Api-Key` / `X_API_KEY` does not match `Crm:ApiKey` |
| `INVALID_CREDENTIALS` | `401` | Invalid provider username or password |
| `ACCOUNT_LOCKED` | `401` | Provider account is temporarily locked due to failed login attempts |
| `PROVIDER_DEACTIVATED` | `401` | Provider, person, or explicit clinic membership is deactivated/deleted; active provider sessions revoked |
| `PROVIDER_NOT_FOUND` | `404` | Provider record does not exist for the clinic |
| `PROVIDER_SESSION_REQUIRED` | `401` | Endpoint requires `X-Provider-Session` (`me`, `mobile/pull`, `mobile/push`, `mobile/patient-photos`); prompt provider login |
| `PROVIDER_SESSION_INVALID` | `401` | Malformed, empty, duplicate, or unknown `X-Provider-Session`; prompt provider login |
| `PROVIDER_SESSION_EXPIRED` | `401` | Provider session exceeded 7d inactivity or 30d absolute lifetime; prompt provider login (device stays paired) |
| `PROVIDER_SESSION_REVOKED` | `401` | Provider session was logged out or revoked; prompt provider login |
| `PROVIDER_SESSION_MISMATCH` | `401` | `X-Provider-Session` belongs to a different clinic or device registration |
| `INVALID_REFRESH_TOKEN` | `401` | Malformed, unknown, or device-mismatched refresh token |
| `REFRESH_TOKEN_EXPIRED` | `401` | Refresh token exceeded its inactivity window (`30d` device / `90d` Core); mobile may call `POST /api/auth/recover-registration` |
| `REFRESH_TOKEN_REUSE_DETECTED` | `401` | Consumed refresh token replayed; entire session family (and device recovery/provider credentials) revoked |
| `INVALID_RECOVERY_CREDENTIAL` | `401` | Malformed or unknown `recovery_token` |
| `RECOVERY_CREDENTIAL_EXPIRED` | `401` | Recovery credential exceeded 365d inactivity; QR re-pairing required |
| `RECOVERY_CREDENTIAL_REVOKED` | `401` | Recovery credential was revoked (e.g. re-paired or unpaired); QR re-pairing required |
| `RECOVERY_CREDENTIAL_REUSE_DETECTED` | `401` | Consumed recovery credential replayed; recovery family and registration sessions revoked |
| `RECOVERY_SESSION_NOT_EXPIRED` | `409` | `POST /api/auth/recover-registration` called while `DeviceSession` is still active; use `POST /api/auth/refresh` instead |
| `PAIRING_FAILED` | `401` | Invalid pairing payload or missing customer ID |
| `DEVICE_NOT_PAIRED` | `401` | Device has no active pairing for the requested clinic |
| `DEVICE_LOCKED` | `401` | Device pairing is temporarily locked after repeated failures; transient — credentials are preserved, retry after the lockout |
| `DEVICE_SESSION_REQUIRED` | `401` | Valid `Device` session JWT is required |
| `DEVICE_SESSION_MISMATCH` | `403` | Request `customer_id` or `device_id` does not match the authenticated device/recovery binding |
| `CUSTOMER_MISMATCH` | `403` | Sync payload `customer_id` does not match the authenticated Core/Device/Provider session |
| `CUSTOMER_INVALID` | `403` | CRM rejected `(customer_id, product_id)` |
| `CUSTOMER_VALIDATION_UNAVAILABLE` | `503` | CRM validation failed for a transport, timeout, server, rate-limit or platform-key reason on `verify-customer` or `pair`; transient — retry later, credentials are preserved, and pairing does not count it as a failed attempt |
| `CLINIC_SWITCH_FORBIDDEN` | `403` | Missing or cross-registration `refresh_token` on `POST /api/auth/switch-clinic` |
| `INSUFFICIENT_PERMISSIONS` | `403` | Authenticated principal lacks required policy/permission |
| `MAX_DEVICES_REACHED` | `409` | Clinic already has 3 paired devices |
| `MAX_CUSTOMERS_REACHED` | `409` | Device already has 2 paired clinics |
| `CLINIC_NOT_PAIRED_ON_DEVICE` | `404` / `422` | Target clinic pairing not found on device |
