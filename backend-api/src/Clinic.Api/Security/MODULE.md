# Clinic.Api.Security

HTTP-layer security gates for Clinic.Api.

| Type | Use |
|------|-----|
| `MobileSyncAuthorizeAttribute` | Mobile Watermelon pull/push and patient photos — device JWT plus live pairing. Requires an authenticated device token (`token_kind` `device`) whose `customer_id` matches the body, and a pairing row for that device and clinic with `PairedAt` set. Applied to `POST /api/sync/mobile/pull`, `POST /api/sync/mobile/push`, and `POST /api/sync/mobile/patient-photos`. |
| `CoreSyncAuthorizeAttribute` | Core (desktop) Watermelon sync — CRM-issued core JWT (`token_kind` `core`) whose `customer_id` matches the request body and that includes `product_id`. Applied to `POST /api/sync/core/push`, `POST /api/sync/core/first-sync`, `POST /api/sync/core/pull`, `POST /api/sync/core/ack`, and `POST /api/sync/core/person-photos`. |
| `CrmApiKeyAuthorizeAttribute` | CRM-backed endpoints — shared secret presented as `X-Api-Key` or `X_API_KEY`. Applied to `GET /api/auth/verify-customer`. |
| `HttpContextAuthAuditDecorator` | Fills client IP on auth audit events |
| `ClinicRateLimiter` | Auth: 30/min per real client. Sync: 600/min per clinic or paired device; 30/min per client when anonymous |

`UseForwardedHeaders` runs first and accepts `X-Forwarded-For` / `X-Forwarded-Proto`
from loopback only (IIS on this host), one hop. Rate limits and audit rows then
use `Connection.RemoteIpAddress`. Auth routes are `/api/auth/*`.
