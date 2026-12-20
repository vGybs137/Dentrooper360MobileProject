/**
 * Public security module surface.
 * Prefer importing from `@/core/security` for new code.
 */

export {
  clearRefreshTokenSecurely,
  persistRefreshTokenSecurely,
} from "./vault/refreshTokenVault";
export {
  canEnterApp,
  canUnlockSession,
  isDevicePaired,
  isSessionAuthenticated,
  resolveAuthGateState,
  type AuthGateState,
} from "./gates/authGate";
export {
  clearDeviceId,
  getDeviceInfo,
  getOrCreateDeviceId,
  getPairedCustomerId,
  setPairedCustomerId,
} from "./pairing/pairingVault";
export {
  clearAllSecurityState,
  clearSession,
  getSessionSnapshot,
  hydrateAuthStore,
  setSession,
  useAccessToken,
  useAuthStore,
  useAuthUser,
  useCanUnlockSession,
  useCustomerId,
  useHasRefreshCredential,
  useIsAuthenticated,
  useRefreshToken,
} from "./session/sessionVault";
export {
  hasUiRole,
  matchUiRole,
  useAuthRole,
  useScopeVersion,
  useSyncScope,
} from "./rbac/authRole";
export {
  authenticateDeviceOwner,
  canOfferBiometricLock,
  canUseDeviceAuth,
} from "./biometric/deviceAuth";
export {
  APP_LOCK_TIMEOUT_15_MIN_MS,
  APP_LOCK_TIMEOUT_5_MIN_MS,
  APP_LOCK_TIMEOUT_IMMEDIATE_MS,
  DEFAULT_APP_LOCK_TIMEOUT_MS,
  shouldLockSession,
} from "./biometric/shouldLockSession";
export { getItem, setItem } from "./vault/secureStorage";
export { persistClinicRefreshToken } from "./vault/clinicRefreshTokenVault";
export { AUTH_REFRESH_TOKEN_KEY } from "./vault/refreshTokenVault";
export {
  ACCESS_TOKEN_LIFETIME_MS,
  AUTH_CLINICS_PATH,
  AUTH_LOGIN_PATH,
  AUTH_LOGOUT_PATH,
  AUTH_ME_PATH,
  AUTH_PAIR_PATH,
  AUTH_REFRESH_PATH,
  AUTH_SWITCH_CLINIC_PATH,
  AUTH_UNPAIR_CLINIC_PATH,
  TOKEN_REFRESH_CHECK_INTERVAL_MS,
  TOKEN_REFRESH_LEAD_MS,
} from "./constants/auth";
export {
  commitCredentialWrite,
  CredentialWriteRejectedError,
  resumePendingLogout,
  wipeDeviceCredentials,
  type DeviceCredentialSnapshot,
} from "./session/deviceLogoutCore";
export { shouldDiscardStaleRefresh, withSessionWriteLock } from "./session/sessionLock";
export {
  lockApp,
  markAppUnlocked,
  useAppLockHasHydrated,
  useAppLockStore,
} from "./state/appLockStore";
export { useHasHydrated, useOfflineAccessGranted } from "./state/authStore";
export type { AuthSession } from "./types/authSession";
export type { AuthUser } from "./types/authUser";
