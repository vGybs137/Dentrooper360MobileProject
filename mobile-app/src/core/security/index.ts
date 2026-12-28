/**
 * Public security module surface.
 * Prefer importing from `@/core/security` for new code.
 */

export { AUTH_REFRESH_TOKEN_KEY } from "./vault/refreshTokenVault.constants";
export { clearRefreshTokenSecurely } from "./vault/clearRefreshTokenSecurely";
export { persistRefreshTokenSecurely } from "./vault/persistRefreshTokenSecurely";
export { readStoredRefreshToken } from "./vault/readStoredRefreshToken";
export { canEnterApp } from "./gates/canEnterApp";
export { canUnlockSession } from "./gates/canUnlockSession";
export { hasActiveProviderSession } from "./gates/hasActiveProviderSession";
export { isDevicePaired } from "./gates/isDevicePaired";
export { isSessionAuthenticated } from "./gates/isSessionAuthenticated";
export { useCanUnlockSession } from "./gates/useCanUnlockSession";
export { useHasActiveProviderSession } from "./gates/useHasActiveProviderSession";
export { useIsAuthenticated } from "./gates/useIsAuthenticated";
export {
  resolveAuthGateState,
  type AuthGateState,
} from "./gates/resolveAuthGateState";
export { clearDeviceId } from "./pairing/clearDeviceId";
export { getDeviceInfo } from "./pairing/getDeviceInfo";
export { getOrCreateDeviceId } from "./pairing/getOrCreateDeviceId";
export { getPairedCustomerId } from "./pairing/getPairedCustomerId";
export { setPairedCustomerId } from "./session/setPairedCustomerId";
export { clearAllSecurityState } from "./session/clearAllSecurityState";
export { clearClinicCredentials } from "./session/clearClinicCredentials";
export { clearSession } from "./session/clearSession";
export { establishProviderSession } from "./session/establishProviderSession";
export { forgetProviderSession } from "./session/forgetProviderSession";
export { isProviderSessionExpired } from "./session/isProviderSessionExpired";
export { readRequestCredentials } from "./session/readRequestCredentials";
export { restoreProviderSession } from "./session/restoreProviderSession";
export { revokeProviderSessionBestEffort } from "./session/revokeProviderSessionBestEffort";
export {
  runProviderLogout,
  type ProviderLogoutSteps,
} from "./session/runProviderLogout";
export { clearSessionWithinLock } from "./session/clearSessionWithinLock";
export { getSessionSnapshot } from "./session/getSessionSnapshot";
export { hasUiRole } from "./rbac/hasUiRole";
export { matchUiRole } from "./rbac/matchUiRole";
export { useAuthRole } from "./rbac/useAuthRole";
export { useScopeVersion } from "./rbac/useScopeVersion";
export { useSyncScope } from "./rbac/useSyncScope";
export { authenticateDeviceOwner } from "./biometric/authenticateDeviceOwner";
export { canOfferBiometricLock } from "./biometric/canOfferBiometricLock";
export { canUseDeviceAuth } from "./biometric/canUseDeviceAuth";
export {
  APP_LOCK_TIMEOUT_15_MIN_MS,
  APP_LOCK_TIMEOUT_5_MIN_MS,
  APP_LOCK_TIMEOUT_IMMEDIATE_MS,
  DEFAULT_APP_LOCK_TIMEOUT_MS,
} from "./biometric/appLockTimeouts.constants";
export { shouldLockSession } from "./biometric/shouldLockSession";
export { getItem } from "./vault/getItem";
export { setItem } from "./vault/setItem";
export { clearClinicRefreshToken } from "./vault/clearClinicRefreshToken";
export { clearProviderSession } from "./vault/clearProviderSession";
export { clearRegistrationRecoveryToken } from "./vault/clearRegistrationRecoveryToken";
export { persistClinicRefreshToken } from "./vault/persistClinicRefreshToken";
export { persistRegistrationRecoveryToken } from "./vault/persistRegistrationRecoveryToken";
export { archiveClinicRefreshToken } from "./vault/archiveClinicRefreshToken";
export { archiveRegistrationRecoveryToken } from "./vault/archiveRegistrationRecoveryToken";
export { readClinicRefreshToken } from "./vault/readClinicRefreshToken";
export { readProviderSession } from "./vault/readProviderSession";
export { readRegistrationRecoveryToken } from "./vault/readRegistrationRecoveryToken";
export { readPendingProviderRevocations } from "./vault/readPendingProviderRevocations";
export { persistPendingProviderRevocation } from "./session/persistPendingProviderRevocation";
export { clearPendingProviderRevocation } from "./session/clearPendingProviderRevocation";
export {
  ACCESS_TOKEN_LIFETIME_MS,
  AUTH_CLINICS_PATH,
  AUTH_LOGIN_PATH,
  AUTH_LOGOUT_PATH,
  AUTH_ME_PATH,
  AUTH_PAIR_PATH,
  AUTH_RECOVER_REGISTRATION_PATH,
  AUTH_REFRESH_PATH,
  AUTH_SWITCH_CLINIC_PATH,
  AUTH_UNPAIR_CLINIC_PATH,
  TOKEN_REFRESH_CHECK_INTERVAL_MS,
  TOKEN_REFRESH_LEAD_MS,
} from "./constants/auth.constants";
export { commitCredentialWrite } from "./session/commitCredentialWrite";
export { CredentialWriteRejectedError } from "./session/CredentialWriteRejectedError";
export { resumePendingLogout } from "./session/resumePendingLogout";
export { clearLogoutPending } from "./session/clearLogoutPending";
export { isLogoutPending } from "./session/isLogoutPending";
export { markLogoutPending } from "./session/markLogoutPending";
export { revokeRefreshTokenBestEffort } from "./session/revokeRefreshToken";
export { shouldDiscardStaleRefresh } from "./session/shouldDiscardStaleRefresh";
export { withSessionWriteLock } from "./session/sessionLock";
export {
  lockApp,
  markAppUnlocked,
  useAppLockHasHydrated,
  useAppLockStore,
} from "./state/appLockStore";
export {
  getAccessTokenExpiresAt,
  hydrateAuthStore,
  useAccessToken,
  useAccessTokenExpiresAt,
  useAuthStore,
  useAuthUser,
  useCustomerId,
  useHasHydrated,
  useHasRefreshCredential,
  useOfflineAccessGranted,
} from "./state/authStore";
export { useProviderSessionStore } from "./state/providerSessionStore";
export type { AuthSession } from "./types/authSession";
export type { AuthUser } from "./types/authUser";
export type { ProviderSession } from "./types/providerSession";
