# Auth security cutover

Schema changes for the rework are EF migrations (already in the repo):

- Argon2id seed password wrap
- Refresh token `family_id` / `device_id`
- Device pairing registration + rotated keys
- `auth_audit_logs`

**Deploy:** apply pending migrations; set `Jwt:Secret` and `AllowedHosts` from env/Key Vault (never commit production secrets).

**Clients:** access JWT memory-only; refresh biometric SecureStore; no anonymous mobile sync; pre-vault persist blobs force re-login.

**RBAC-ready:** JWT always includes `role`, `sync_scope`, `scope_version` (+ `account_id` when known). `ISyncAuthorizationService.IsPermissionAllowed` is the future permission hook (stub: authenticated = allow). UI may read `roleName` via `rbac/authRole` — server remains SoT.

**Not supported:** raw SHA-256 provider passwords, anonymous first pull, bootstrap catalog sync.
