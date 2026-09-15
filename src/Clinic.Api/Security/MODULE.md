# Clinic.Api.Security

HTTP-layer security gates for Clinic.Api.

| Attribute | Use |
|-----------|-----|
| `MobileSyncAuthorizeAttribute` | Mobile Watermelon pull/push — JWT + matching `customer_id` |
| `CoreApiKeyAuthorizeAttribute` | Core sync via `X-Api-Key` |
| `HttpContextAuthAuditDecorator` | Fills client IP on auth audit events |

Auth HTTP routes are `/api/auth/*` on `AuthController`, which depends on
`Clinic.Application.Security` ports.
