# Auth security cutover

Schema changes for Phase 1 authentication refactoring are EF migrations in `Clinic.Infrastructure`:

- Provider passwords stored unchanged as the Core hash (unsalted SHA-256 hex, salted Core hash as a base64 digest with salt, or desktop salted-MD5 hash; no Argon2id wrap — keeps desktop/mobile interchangeable)
- Authoritative session tables: `core_sessions`, `device_sessions`, and `provider_sessions`
- Opaque SHA-256 hashed refresh credentials in `session_refresh_tokens` with single consumption, atomic rotation, and reuse-detection family revocation (`provider_refresh_tokens` dropped)
- `registration_recovery_credentials` persistence foundation (365-day inactivity) bound to `device_pairings`
- `auth_audit_logs`

**Deploy:** apply pending migrations; set independent `Jwt:CoreSigningKey` and `Jwt:DeviceSigningKey` (each ≥ 32 UTF-8 bytes, never equal) and `AllowedHosts` from env/Key Vault (never commit production secrets). Legacy `Jwt:Secret` and provider JWTs are removed. Ship sync SQL package ≥ version 6 so Core push selects `TB_Operateur.Password`.

**Sessions & tokens:** only Core (`token_kind = core`, 60m) and Device (`token_kind = device`, 10m) HS256 access JWTs exist, validated against independent signing keys, audiences (`Clinic.Core` / `Clinic.Device`), and persisted session rows. Provider authentication uses opaque `X-Provider-Session` credentials (7d inactivity, 30d absolute maximum) bound to `(ProviderId, CustomerId, DevicePairingId, DeviceId)`. Device refresh never renews provider session expiration.

**Not supported:** Argon2id-wrapped provider passwords, anonymous first pull, bootstrap catalog sync.
