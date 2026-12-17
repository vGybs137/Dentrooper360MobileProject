# App security module

Canonical client security surface for Dentrooper360 (iOS/Android).

## Layout

Paths are under `src/`. Runtime modules stay in these locations.

| Path | Responsibility |
|------|----------------|
| `helpers/auth/deviceId.ts` | Device id implementation. |
| `security/pairing/pairingVault.ts` | Re-exports the device id helpers. Exposes paired `customerId` access: `getPairedCustomerId` reads the session snapshot, and `setPairedCustomerId` is re-exported from `security/session/sessionVault.ts`. |
| `helpers/auth/sessionRefresh.ts` | Refresh and restore implementation (`recycleTokens`, `restoreSavedSession`, `isRecyclingTokens`). |
| `security/session/tokenRecycle.ts` | Re-exports refresh and restore from `helpers/auth/sessionRefresh.ts`. |
| `security/session/sessionVault.ts` | Session vault facade. |
| `security/vault/` | SecureStore wrappers and the device-only refresh token vault. |
| `security/gates/` | Auth gate predicates for route protection. |
| `security/biometric/` | Opt-in app lock and fingerprint sign-in. Not a token vault. |
| `session/switchClinic.ts` | Clinic switch orchestration. |
| `session/removeClinic.ts` | Clinic removal orchestration. |
| `security/clinicSwitch/switchClinic.ts` | Alias of `session/switchClinic.ts`. |

Auth HTTP stays in `api/functions/auth.ts`. Session mappers and persist helpers stay in `helpers/auth/auth.ts`. Vault, gates, and biometrics stay under `security/`. `@/security` re-exports gates, vault, biometrics, the device-id and token-recycle aliases, and clinic switch and removal. Live callers of device id and of refresh/restore import the helper implementations. Live callers of clinic switch and removal import `session/`.

## Transport

Release builds call the API only over public HTTPS. `API_BASE_URL` defaults to `https://mobile.dentrooper.com`. `EXPO_PUBLIC_API_URL` is accepted in a release build only when it is a public HTTPS URL. HTTP, localhost, LAN addresses, and tunnels are ignored and the production origin is used, so a development address left in `.env.local` cannot crash launch or receive clinic traffic. Android cleartext is off for those builds. Debuggable builds, and the EAS `development` profile, may still use HTTP for Metro and a local API. `.env` is gitignored.

## Token policy

- Access token: **memory only**, 10 minutes (`WriteDeviceToken` access expiry). After unpair there is no denylist, so a token already issued can still be presented until that expiry. Mobile pull and push require a live pairing, so they fail as soon as the pairing row is gone. Logout clears the local tokens.
- Refresh token: device-only SecureStore, one copy per clinic, plus the active clinic in memory after restore. Never behind `requireAuthentication` (a read would prompt on every token recycle). A device refresh is a stateless JWT. It stays valid until the pairing is removed or the 7-day expiry (`RefreshTokenLifetimeDays`). `RevokeFamilyByRawTokenAsync` does not revoke it. The next refresh fails when the pairing is gone.
- The device JWT (`token_kind` device or device refresh) carries `sub` (customer id), `customer_id`, `product_id`, `device_id`, and `session_id`. It does not carry `role` or `sync_scope`.
- Sync scope for a paired device is full-clinic. The client does not store a pairing API key; `pairDevice` keeps the device id, customer id, and the device tokens only.
- App lock: local biometric or device-passcode gate over the UI. Cancelling does not clear the refresh token.
- Fingerprint sign-in: after a password login, a later cold start can restore the saved session with a fingerprint. Cancelling falls back to the password form and does not clear the refresh token.
- Privacy shield: native app-switcher protection for the whole app (`expo-screen-capture`), plus a full-screen cover while inactive.
- Persist blob never stores access or refresh tokens
- Clinic SQLite (patients, appointments, photos) is SQLCipher on iOS and Android. The 32-byte key is one device key in SecureStore, `clinic.sqliteKey.v1`, with `WHEN_UNLOCKED_THIS_DEVICE_ONLY`. It is deleted on a full local wipe, not when a single clinic is removed. A plaintext file is exported in place on upgrade; if that export fails, the app does not open the file. SQLCipher is publicly available encryption and stays under the existing exempt-encryption App Store answer (`usesNonExemptEncryption: false`).
- Those database files, including WAL sidecars, are excluded from iOS backup and marked complete-protected. Android Auto Backup is off, and backup/transfer rules exclude app data so `watermelon.db` and `clinic_*.db` at the app data root are not transferred.

## RBAC (Phase 8)

- Role and sync scope for the UI come from the signed-in provider profile, not from the device JWT
- `rbac/authRole.ts` exposes UI helpers (`useAuthRole`, `useSyncScope`, `matchUiRole`) — presentation only
- Server membership and the pairing check remain the source of truth for sync and authorization
