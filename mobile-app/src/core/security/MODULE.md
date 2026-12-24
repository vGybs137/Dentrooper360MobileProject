# App security module

Canonical client security surface for Dentrooper360 (iOS/Android).

## Layout

Paths are under `src/core/`. Runtime modules follow single-responsibility file boundaries and are exposed through `src/core/security/index.ts` and `src/core/session/index.ts`.

| Path | Responsibility |
|------|----------------|
| `security/pairing/{getOrCreateDeviceId,clearDeviceId,getDeviceInfo,getPairedCustomerId}.ts` | Device identifier persistence (`device_id`), device metadata, and paired `customerId` read access. |
| `security/session/{getSessionSnapshot,setSession,clearSession,clearSessionWithinLock,setPairedCustomerId,clearAllSecurityState}.ts` | In-memory access-token + session snapshot state and paired-clinic binding mutations. |
| `security/session/{sessionLock,canCommitCredentialWrite,commitCredentialWrite,shouldDiscardStaleRefresh,CredentialWriteRejectedError}.ts` | Serialized session write lock and monotonic `sessionEpoch` / logout guards preventing stale refresh or clinic-switch credential writes. |
| `security/session/{markLogoutPending,clearLogoutPending,isLogoutPending,resumePendingLogout,runProviderLogout,revokeProviderSessionBestEffort,revokeRefreshToken}.ts` | Crash-safe `auth.logoutPending.v1` marker, provider logout ordering, single provider-session revocation, and registration-wide refresh-token revocation (used only for a device credential the client must not keep). |
| `security/session/{establishProviderSession,restoreProviderSession,forgetProviderSession,readRequestCredentials,isProviderSessionBound,isProviderSessionExpired,clearClinicCredentials}.ts` | Provider session lifecycle: commit after login, local restore for the saved provider only, removal, the credentials and scope attached to each request, and per-clinic credential removal. |
| `security/state/{authStore,providerSessionStore,appLockStore,privacyPreferencesStore}.ts` | Persisted auth metadata, the memory-only provider session with its `generation` and `logoutInProgress` guards, biometric app-lock preferences, and privacy-shield preferences. Persisted Zustand blobs never store access, refresh, recovery or provider tokens. |
| `security/vault/{getItem,setItem,readStoredRefreshToken,persistRefreshTokenSecurely,clearRefreshTokenSecurely,readClinicRefreshToken,persistClinicRefreshToken,clearClinicRefreshToken}.ts` | SecureStore wrappers and per-clinic device-only refresh-token vault (`auth.refreshToken.v1`, `auth.refreshToken.clinic.v1.<id>`). |
| `security/vault/{persistRegistrationRecoveryToken,readRegistrationRecoveryToken,clearRegistrationRecoveryToken}.ts` | Per-clinic registration recovery credential (`auth.registrationRecovery.v1.<id>`). |
| `security/vault/{persistProviderSession,readProviderSession,clearProviderSession,toProviderSessionKey}.ts` | Provider sessions keyed by clinic and provider (`auth.providerSession.v1.<clinic>.<provider>`) with an active pointer per clinic (`auth.providerSession.active.v1.<clinic>`). Writes are refused and rolled back when provider logout or another provider transition happened after the captured generation. |
| `security/gates/{canEnterApp,canUnlockSession,hasActiveProviderSession,isDevicePaired,isOfflineAccessGranted,isSessionAuthenticated,useIsAuthenticated,useCanUnlockSession,useHasActiveProviderSession}.ts` | Auth gate predicates and hooks for route protection and offline access. Authentication requires the device access token and an active provider session for the saved provider on the active clinic. |
| `security/biometric/{authenticateDeviceOwner,canOfferBiometricLock,canUseDeviceAuth,isAppLockTimeoutMs,shouldLockSession,appLockTimeouts.constants}.ts` | Device-owner biometric/passcode verification and app-lock timeout policy (not a token vault). |
| `security/rbac/{useAuthRole,useSyncScope,useScopeVersion,hasUiRole,matchUiRole}.ts` | Presentation-only role and sync-scope helpers derived from the signed-in provider profile. |
| `session/api/{login,logout,refreshSession,recoverRegistration,issueDeviceAccessToken,pairDevice,listClinics,switchClinicSession,unpairClinic,getCurrentUser}.ts` | Auth, pairing, refresh, registration recovery, and clinic-session HTTP endpoint adapters. |
| `session/{mapAuthSession,mapAuthUser,mapProviderSession,mapClinicMembership,mapClinicsResponse,persistSession,rememberActiveClinicSession,sessionUser}.ts` | Wire-to-domain auth mappers and session persistence helpers. |
| `session/refresh/{sessionRefresh,restoreSavedSession,refreshForRequestScope,runScopedRefresh,runRefreshWithRecovery,isRecoverableRefreshFailure,tokenRefresh,tokenRefreshPolicy,refreshFailure,shouldRefreshAccessToken,getNextRefreshAt}.ts` | Token recycle, saved-session restore, request-scoped refresh, recovery fallback, background refresh scheduling, and terminal vs. transient refresh classification. |
| `session/{loginWithBiometrics,runBiometricLogin,offerBiometricLogin,unlockForOfflineEntry,grantOfflineAccess,prepareOfflineScheduleEntry}.ts` | Biometric unlock of the stored provider and offline unlock orchestration. |
| `session/{completeProviderLogout,resumePendingProviderLogout,rejectProviderSession,restoreClinicProviderSession}.ts` | Provider logout, interrupted-logout recovery, local sign-out after a server rejection, and provider resume after a clinic handoff. |
| `session/{switchClinic,activateClinicFromStoredRefresh,finishClinicHandoff,removeClinic,resumePendingClinicRemovals}.ts` | Multi-clinic switch and clinic removal. |

`@/core/security` exports auth gates, SecureStore/refresh-token vault operations, device-owner biometric checks, app-lock policy, auth/privacy stores, credential-write guards, RBAC helpers, and auth constants. `@/core/session` exports auth HTTP adapters, token recycle/restore, biometric sign-in, offline entry, and clinic switch/removal/logout workflows. `core/security` never imports `core/session`; the directed core dependency graph is enforced by `architecture-policy.json`.

## Transport

Release builds call the API only over public HTTPS (`src/core/api/constants/assertReleaseApiUrl.ts`). `API_BASE_URL` defaults to `https://mobile.dentrooper.com`. `EXPO_PUBLIC_API_URL` is accepted in a release build only when it is a public HTTPS URL; HTTP, localhost, private IPv4/IPv6 LAN addresses, and developer tunnels are ignored in release builds and fall back to the production origin so a development address left in `.env.local` cannot crash launch or receive clinic traffic. Android cleartext traffic is disabled for release builds. Debuggable builds and the EAS `development` profile may use HTTP for Metro and a local API. `.env` and `.env.local` are gitignored.

## Credential states

Device registration (paired `customerId`), device authentication (device access and refresh tokens), the provider session, and the local app lock are separate states. A device access token alone never means a provider is signed in.

- **Provider login** requires the device access token and returns a provider session (`provider_session_token`, idle and absolute expiry). The session is stored in the provider vault and kept in memory. Login after a provider logout needs no pairing.
- **Requests**: the API client attaches the device JWT to every authenticated request. `X-Provider-Session` is attached only to requests that opt in (`withProviderSession`: `/me`, `/clinics`, mobile pull, push and photo sync) and only when the session belongs to the active clinic and saved provider and no provider logout is running.
- **Failure handling** uses backend error codes (`classifyAuthFailure`). Only `ACCESS_TOKEN_EXPIRED`, `SESSION_EXPIRED`, or `AUTHENTICATION_REQUIRED` with no access token sent cause a single device refresh and retry. Provider codes (`PROVIDER_SESSION_EXPIRED`, `PROVIDER_SESSION_REVOKED`, `PROVIDER_SESSION_INVALID`, `PROVIDER_SESSION_MISMATCH`, `PROVIDER_DEACTIVATED`) sign the provider out locally and keep device credentials. Revoked, locked, invalid, uncoded and network failures are returned unchanged.
- **Scope**: each request records `<clinic>|<provider generation>|<session epoch>`. A refresh or retry runs only while that scope is current, so a response from an earlier clinic or provider never affects the current one. A request that failed with an access token that has since been replaced retries without rotating the refresh token again.
- **Registration recovery**: pairing stores `registration_recovery_token` per clinic. When a device refresh fails with `REFRESH_TOKEN_EXPIRED` or `SESSION_EXPIRED`, `recoverRegistration` restores the device session and stores both rotated credentials. Revoked or reused credentials are never recovered.
- **Provider logout** marks `auth.logoutPending.v1`, stops synchronization, attempts a final sync, withholds the provider credential, waits for sync to go idle, revokes only that provider session (`POST /api/auth/logout` with `{}` and `X-Provider-Session`), deletes it locally and returns to the login screen. If local deletion fails, the marker and the in-progress flag stay set and the next launch finishes the logout. Device refresh, recovery and pairing state are untouched.
- **Startup and biometric unlock** restore only the provider session stored for the saved provider. Neither selects a provider by itself. A missing, expired or mismatched stored session drops the saved provider and leads to the password login. Network and server errors never sign anyone out.
- **Clinic switching** sends the target clinic's own device refresh token. After the handoff, the target clinic's stored provider session is resumed only when `GET /api/auth/me` confirms the same provider; otherwise the clinic opens on the password login.

## Token policy

- **Access token**: **memory only**, 10 minutes (`WriteDeviceToken` access expiry). After unpair there is no denylist, so an already-issued access token expires naturally within 10 minutes; mobile pull and push require a live pairing row on the server and fail immediately once unpaired. Provider logout keeps the device access token; it removes the provider session.
- **Provider session token**: device-only SecureStore record per clinic and provider, plus memory. Idle and absolute lifetimes are enforced by the server; the client discards a stored session past its absolute expiry without calling the network.
- **Registration recovery token**: device-only SecureStore, one key per clinic. Sent only to `POST /api/auth/recover-registration`.
- **Refresh token**: device-only SecureStore, one key per clinic (`auth.refreshToken.clinic.v1.<id>`) plus `auth.refreshToken.v1` and active clinic in memory after restore. Never stored behind `requireAuthentication` (which would prompt on routine background token recycle). Device refresh tokens remain valid until pairing removal or the 7-day expiry (`RefreshTokenLifetimeDays`).
- **Device JWT claims**: carries `sub` (customer id), `customer_id`, `product_id`, `device_id`, and `session_id`; it does not carry `role` or `sync_scope`.
- **Sync scope**: full-clinic for a paired device. `pairDevice` stores only `device_id`, `customerId`, and device tokens (never a pairing API key).
- **App lock**: local biometric or device-passcode gate over the UI; cancelling does not clear stored refresh tokens.
- **Biometric sign-in**: after a password login, cold start can unlock the stored provider session via device owner authentication; it never establishes a provider. Cancelling falls back to password sign-in without clearing any credential.
- **Privacy shield**: native app-switcher screen-capture protection (`expo-screen-capture`) plus a full-screen cover while inactive (`PrivacyShield.tsx`).
- **Encrypted local database**: per-clinic WatermelonDB SQLite (`watermelon`, `clinic_<id>`) uses SQLCipher on iOS and Android with a single 32-byte device key in SecureStore (`clinic.sqliteKey.v1`, `WHEN_UNLOCKED_THIS_DEVICE_ONLY`). The key is deleted only on full local device wipe, not single-clinic removal. Plaintext SQLite files are exported to SQLCipher in place on upgrade; if encryption fails, the database is never opened in plaintext. Database and WAL sidecar files are excluded from iOS backups with complete protection, and Android Auto Backup / transfer rules exclude app data.

## RBAC

- UI role and sync scope come from the signed-in provider profile, not from the device JWT.
- `security/rbac/{useAuthRole,useSyncScope,useScopeVersion,hasUiRole,matchUiRole}.ts` provide presentation-only helpers.
- Server membership and live device pairing checks remain the authoritative enforcement boundary for synchronization and API operations.
