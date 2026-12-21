# Security boundaries
Status: active permanent policy.

`src/core/security/MODULE.md` is the detailed client security specification for `mobile-app/`. Never import obsolete pairing API-key patterns from legacy standalone prototypes.

Non-negotiable security invariants:
- **Access tokens**: memory only (10-minute lifetime); never persisted to disk, AsyncStorage, or SecureStore.
- **Refresh tokens**: device-only SecureStore per clinic (`auth.refreshToken.v1`, `auth.refreshToken.clinic.v1.<id>`) plus active clinic in memory after restore; never stored in generic Zustand persist blobs and never gated behind `requireAuthentication` (which would prompt on background token recycle).
- **Identity & RBAC**: device JWT and signed-in provider profile have distinct roles; UI RBAC helpers (`useAuthRole`, `useSyncScope`, `hasUiRole`, `matchUiRole`) are presentation-only and never replace server authorization or live pairing enforcement.
- **Session & lifecycle guards**: preserve live pairing checks, monotonic `sessionEpoch` guards against stale refresh/switch writes (`shouldDiscardStaleRefresh`, `canCommitCredentialWrite`), pending logout recovery (`auth.logoutPending.v1`), offline app lock (`app.lock.store`), and native privacy shield (`expo-screen-capture` + inactive overlay).
- **Database encryption**: SQLCipher keys (`clinic.sqliteKey.v1` with `WHEN_UNLOCKED_THIS_DEVICE_ONLY`), database filenames (`watermelon`, `clinic_<id>`), in-place plaintext-to-SQLCipher upgrade behavior, iOS backup exclusion/complete file protection, and Android Auto Backup exclusion must remain unchanged. Never fall back to opening plaintext SQLite if encryption or key retrieval fails.
- **Transport & logging**: preserve release public HTTPS enforcement (`assertReleaseApiUrl.ts`), header/body redaction, token revocation semantics, and the distinction between single-clinic removal and full device wipe. Never log clinical payloads, tokens, encryption keys, or unnecessary identifiers, including in debug logs.

Module ownership:
- `core/security` owns credential vaults, biometrics, auth gates, session write locks, and RBAC helpers (`core/security -> api, shared`).
- `core/session` owns session refresh, biometric login, offline unlock, clinic switch, clinic removal, and device logout orchestration (`core/session -> api, database, security, sync, shared`).
- `core/database` owns encrypted WatermelonDB/SQLCipher storage (`core/database -> security, shared`).
- `bootstrap` composes dependencies (`bindCoreServices.ts`, `bindFeatureServices.ts`, `RootProviders.tsx`). No feature or route may bypass public module entry points.

Security-sensitive changes require explicit maintainer authorization, dedicated tests, and verification on real iOS and Android development builds. No compliance certification is implied.
