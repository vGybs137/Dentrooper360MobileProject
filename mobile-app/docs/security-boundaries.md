# Security boundaries
Status: active permanent policy.

`src/core/security/MODULE.md` is the detailed client security specification for `mobile-app/`. Never import obsolete pairing API-key patterns from legacy standalone prototypes.

Non-negotiable security invariants:
- **Access tokens**: memory only (10-minute lifetime); never persisted to disk, AsyncStorage, or SecureStore.
- **Refresh tokens**: device-only SecureStore per clinic (`auth.refreshToken.v1`, `auth.refreshToken.clinic.v1.<id>`, 30-day server inactivity lifetime) plus active clinic in memory after restore; never stored in generic Zustand persist blobs and never gated behind `requireAuthentication` (which would prompt on background token recycle).
- **Registration recovery and provider session tokens**: device-only SecureStore (`auth.registrationRecovery.v1.<id>` with 365-day inactivity for expired-session recovery; `auth.providerSession.v1.<clinic>.<operator>` with `auth.providerSession.active.v1.<clinic>` and 7-day idle / 30-day absolute server lifetime); never persisted in Zustand blobs or logged.
- **Identity & RBAC**: device authentication (device JWT) and clinical authentication (operator session) are separate. `AuthUser.id` is the linked provider. `AuthUser.operatorId` is the internal operator UUID used for local storage. A device access token alone never authenticates an operator, and local verification (biometrics, app lock, offline entry) never establishes an operator identity. Missing or malformed `operator_id` fails closed. UI RBAC helpers (`useAuthRole`, `useSyncScope`, `hasUiRole`, `matchUiRole`) are presentation-only and never replace server authorization or live pairing enforcement.
- **Provider logout**: revokes only the selected provider session (`X-Provider-Session`, no refresh token) and keeps device, recovery and pairing credentials. An offline logout keeps a revocation-only obligation until the server accepts it; that record is never used as a live session. Sending a refresh token to logout revokes the whole registration and is reserved for credentials the client must not keep.
- **Request authentication**: the provider header is opt-in per request and bound to the active clinic, saved provider and operator. Refresh and retry decisions use backend error codes and the request's credential scope `<clinic>|<operator>|<generation>|<sessionEpoch>`; a 401 or 403 is never retried blindly.
- **Session & lifecycle guards**: preserve live pairing checks, monotonic `sessionEpoch` guards against stale refresh/switch writes (`shouldDiscardStaleRefresh`, `canCommitCredentialWrite`), provider `generation` guards against stale provider session writes, pending logout recovery (`auth.logoutPending.v1`), offline app lock (`app.lock.store`), and native privacy shield (`expo-screen-capture` + inactive overlay).
- **Database encryption**: SQLCipher keys (`clinic.sqliteKey.v1` with `WHEN_UNLOCKED_THIS_DEVICE_ONLY`) remain a device key until P1-06. Operator-scoped filenames are `clinic_<customer>_<operator>`. Legacy `watermelon` and `clinic_<customer>` files stay inaccessible. In-place plaintext-to-SQLCipher upgrade behavior, iOS backup exclusion/complete file protection, and Android Auto Backup exclusion must remain unchanged. Never fall back to opening plaintext SQLite if encryption or key retrieval fails. Never open another operator's database with the current operator session.
- **Transport & logging**: preserve release public HTTPS enforcement (`assertReleaseApiUrl.ts`), header/body redaction, token revocation semantics, and the distinction between single-clinic removal and full device wipe. Never log clinical payloads, tokens, encryption keys, or unnecessary identifiers, including in debug logs.

Module ownership:
- `core/security` owns credential vaults, biometrics, auth gates, session write locks, and RBAC helpers (`core/security -> api, shared`).
- `core/session` owns session refresh, registration recovery, biometric unlock, offline unlock, clinic switch, clinic removal, and provider logout orchestration (`core/session -> api, database, security, sync, shared`).
- `core/database` owns encrypted WatermelonDB/SQLCipher storage (`core/database -> security, shared`).
- `bootstrap` composes dependencies (`bindCoreServices.ts`, `bindFeatureServices.ts`, `RootProviders.tsx`). No feature or route may bypass public module entry points.

Security-sensitive changes require explicit maintainer authorization, dedicated tests, and verification on real iOS and Android development builds. No compliance certification is implied.
