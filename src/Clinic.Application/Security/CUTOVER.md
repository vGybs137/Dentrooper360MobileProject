# Auth security cutover

Schema changes for the rework are EF migrations (already in the repo):

- Argon2id seed password wrap
- Refresh token `family_id` / `device_id`
- Device pairing registration + rotated keys
- `auth_audit_logs`

**Deploy:** apply pending migrations; set `Jwt:Secret` and `AllowedHosts` from env/Key Vault (never commit production secrets).

**Clients:** access JWT memory-only; refresh biometric SecureStore; no anonymous mobile sync; pre-vault persist blobs force re-login.

**Not supported:** raw SHA-256 provider passwords, anonymous first pull, bootstrap catalog sync.
