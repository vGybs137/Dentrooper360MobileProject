# Clinic.Api.Security

HTTP-layer security gates for Clinic.Api.

| Attribute                            | Use                                                                    |
| ------------------------------------ | ---------------------------------------------------------------------- |
| `MobileSyncAuthorizeAttribute`       | Mobile Watermelon pull/push — JWT + matching `customer_id` (always) |
| `CoreApiKeyAuthorizeAttribute`       | Core sync via `X-Api-Key`                                           |
| `PairingBootstrapAuthorizeAttribute` | Unused stub (no bootstrap catalog endpoint)                         |

Auth HTTP routes remain at `/api/auth/*` on `AuthController`, which depends on
`Clinic.Application.Security` ports (not legacy `Clinic.Application.Auth.Services` directly).

The old `Clinic.Api.Auth` attribute types were removed; use `Clinic.Api.Security` only.
