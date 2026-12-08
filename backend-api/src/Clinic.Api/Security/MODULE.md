# Clinic.Api.Security

HTTP-layer security gates for Clinic.Api.

| Attribute | Use |
|-----------|-----|
| `MobileSyncAuthorizeAttribute` | Mobile Watermelon pull/push — JWT + matching `customer_id` |
| `CoreApiKeyAuthorizeAttribute` | Core sync via `X-Api-Key` |
| `HttpContextAuthAuditDecorator` | Fills client IP on auth audit events |
| `ClinicRateLimiter` | Auth: 30/min per real client. Sync: 600/min per clinic or paired device; 30/min per client when anonymous |

`UseForwardedHeaders` runs first and accepts `X-Forwarded-For` / `X-Forwarded-Proto`
from loopback only (IIS on this host), one hop. Rate limits and audit rows then
use `Connection.RemoteIpAddress`. Auth routes are `/api/auth/*`.
