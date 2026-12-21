# App security module

Canonical client security surface for Dentrooper360 (iOS/Android).

## Layout

Paths are under `src/core/`. Runtime modules follow single-responsibility file boundaries and are exposed through `src/core/security/index.ts` and `src/core/session/index.ts`.

| Path | Responsibility |
|------|----------------|
| `security/pairing/{getOrCreateDeviceId,clearDeviceId,getDeviceInfo,getPairedCustomerId}.ts` | Device identifier persistence (`device_id`), device metadata, and paired `customerId` read access. |
| `security/session/{getSessionSnapshot,setSession,clearSession,clearSessionWithinLock,setPairedCustomerId,clearAllSecurityState}.ts` | In-memory access-token + session snapshot state and paired-clinic binding mutations. |
| `security/session/{sessionLock,canCommitCredentialWrite,commitCredentialWrite,shouldDiscardStaleRefresh,CredentialWriteRejectedError}.ts` | Serialized session write lock and monotonic `sessionEpoch` / logout guards preventing stale refresh or clinic-switch credential writes. |
| `security/session/{markLogoutPending,clearLogoutPending,isLogoutPending,resumePendingLogout,wipeDeviceCredentials,collectRefreshTokens,revokeRefreshToken}.ts` | Crash-safe `auth.logoutPending.v1` marker, device credential wipe, and best-effort refresh-token revocation. |
| `security/state/{authStore,appLockStore,privacyPreferencesStore}.ts` | Persisted auth metadata, biometric app-lock preferences, and privacy-shield preferences. Persisted Zustand blobs never store access or refresh tokens. |
| `security/vault/{getItem,setItem,readStoredRefreshToken,persistRefreshTokenSecurely,clearRefreshTokenSecurely,readClinicRefreshToken,persistClinicRefreshToken,clearClinicRefreshToken}.ts` | SecureStore wrappers and per-clinic device-only refresh-token vault (`auth.refreshToken.v1`, `auth.refreshToken.clinic.v1.<id>`). |
| `security/gates/{canEnterApp,canUnlockSession,isDevicePaired,isOfflineAccessGranted,isSessionAuthenticated,resolveAuthGateState}.ts` | Pure auth gate predicates for route protection and offline access. |
| `security/biometric/{authenticateDeviceOwner,canOfferBiometricLock,canUseDeviceAuth,isAppLockTimeoutMs,shouldLockSession,appLockTimeouts.constants}.ts` | Device-owner biometric/passcode verification and app-lock timeout policy (not a token vault). |
| `security/rbac/{useAuthRole,useSyncScope,useScopeVersion,hasUiRole,matchUiRole}.ts` | Presentation-only role and sync-scope helpers derived from the signed-in provider profile. |
| `session/api/{login,logout,refreshSession,issueDeviceAccessToken,pairDevice,listClinics,switchClinicSession,unpairClinic,getCurrentUser}.ts` | Auth, pairing, refresh, and clinic-session HTTP endpoint adapters. |
| `session/{mapAuthSession,mapAuthUser,mapClinicMembership,mapClinicsResponse,persistSession,rememberActiveClinicSession,sessionUser}.ts` | Wire-to-domain auth mappers and session persistence helpers. |
| `session/refresh/{sessionRefresh,restoreSavedSession,tokenRefresh,tokenRefreshPolicy,refreshFailure,shouldRefreshAccessToken,getNextRefreshAt}.ts` | Token recycle, saved-session restore, background refresh scheduling, and terminal vs. transient refresh classification. |
| `session/{loginWithBiometrics,offerBiometricLogin,unlockForOfflineEntry,grantOfflineAccess,prepareOfflineScheduleEntry}.ts` | Biometric sign-in and offline unlock orchestration. |
| `session/{switchClinic,activateClinicFromStoredRefresh,finishClinicHandoff,removeClinic,resumePendingClinicRemovals,completeDeviceLogout,resumePendingDeviceLogout}.ts` | Multi-clinic switch, clinic removal, and full device logout orchestration. |

`@/core/security` exports auth gates, SecureStore/refresh-token vault operations, device-owner biometric checks, app-lock policy, auth/privacy stores, credential-write guards, RBAC helpers, and auth constants. `@/core/session` exports auth HTTP adapters, token recycle/restore, biometric sign-in, offline entry, and clinic switch/removal/logout workflows. `core/security` never imports `core/session`; the directed core dependency graph is enforced by `architecture-policy.json`.

## Transport

Release builds call the API only over public HTTPS (`src/core/api/constants/assertReleaseApiUrl.ts`). `API_BASE_URL` defaults to `https://mobile.dentrooper.com`. `EXPO_PUBLIC_API_URL` is accepted in a release build only when it is a public HTTPS URL; HTTP, localhost, private IPv4/IPv6 LAN addresses, and developer tunnels are ignored in release builds and fall back to the production origin so a development address left in `.env.local` cannot crash launch or receive clinic traffic. Android cleartext traffic is disabled for release builds. Debuggable builds and the EAS `development` profile may use HTTP for Metro and a local API. `.env` and `.env.local` are gitignored.

## Token policy

- **Access token**: **memory only**, 10 minutes (`WriteDeviceToken` access expiry). After unpair there is no denylist, so an already-issued access token expires naturally within 10 minutes; mobile pull and push require a live pairing row on the server and fail immediately once unpaired. Logout clears local tokens immediately.
- **Refresh token**: device-only SecureStore, one key per clinic (`auth.refreshToken.clinic.v1.<id>`) plus `auth.refreshToken.v1` and active clinic in memory after restore. Never stored behind `requireAuthentication` (which would prompt on routine background token recycle). Device refresh tokens remain valid until pairing removal or the 7-day expiry (`RefreshTokenLifetimeDays`).
- **Device JWT claims**: carries `sub` (customer id), `customer_id`, `product_id`, `device_id`, and `session_id`; it does not carry `role` or `sync_scope`.
- **Sync scope**: full-clinic for a paired device. `pairDevice` stores only `device_id`, `customerId`, and device tokens (never a pairing API key).
- **App lock**: local biometric or device-passcode gate over the UI; cancelling does not clear stored refresh tokens.
- **Biometric sign-in**: after a password login, cold start can restore the saved session via device owner authentication; cancelling falls back to password sign-in without clearing refresh tokens.
- **Privacy shield**: native app-switcher screen-capture protection (`expo-screen-capture`) plus a full-screen cover while inactive (`PrivacyShield.tsx`).
- **Encrypted local database**: per-clinic WatermelonDB SQLite (`watermelon`, `clinic_<id>`) uses SQLCipher on iOS and Android with a single 32-byte device key in SecureStore (`clinic.sqliteKey.v1`, `WHEN_UNLOCKED_THIS_DEVICE_ONLY`). The key is deleted only on full local device wipe, not single-clinic removal. Plaintext SQLite files are exported to SQLCipher in place on upgrade; if encryption fails, the database is never opened in plaintext. Database and WAL sidecar files are excluded from iOS backups with complete protection, and Android Auto Backup / transfer rules exclude app data.

## RBAC

- UI role and sync scope come from the signed-in provider profile, not from the device JWT.
- `security/rbac/{useAuthRole,useSyncScope,useScopeVersion,hasUiRole,matchUiRole}.ts` provide presentation-only helpers.
- Server membership and live device pairing checks remain the authoritative enforcement boundary for synchronization and API operations.
