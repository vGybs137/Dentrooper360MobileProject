# Auth security cutover

Schema changes for the rework are EF migrations (already in the repo):

- Provider passwords stored unchanged as the Core hash (unsalted SHA-256 hex, salted Core hash as a base64 digest with salt, or desktop salted-MD5 hash; no Argon2id wrap — keeps desktop/mobile interchangeable)
- Refresh token `family_id` / `device_id`
- Device pairing registration + rotated keys
- `auth_audit_logs`

**Deploy:** apply pending migrations; set `Jwt:Secret` and `AllowedHosts` from env/Key Vault (never commit production secrets). Ship sync SQL package ≥ version 6 so Core push selects `TB_Operateur.Password`.

**Clients:** access JWT memory-only; refresh biometric SecureStore; no anonymous mobile sync; pre-vault persist blobs force re-login.

**RBAC-ready:** Provider access tokens include `role`, `sync_scope`, and `scope_version`, and include `account_id` when it is known. Device and core session tokens do not include `role`, `sync_scope`, or `scope_version`. `ISyncAuthorizationService.IsPermissionAllowed` is the future permission hook (stub: authenticated = allow). UI may read `roleName` via `rbac/authRole` — server remains SoT.

**Not supported:** Argon2id-wrapped provider passwords, anonymous first pull, bootstrap catalog sync.
