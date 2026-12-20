/**
 * Public session module surface: authentication API, session lifecycle,
 * clinic switching and removal. Prefer importing from `@/core/session`.
 */

export {
  getCurrentUser,
  listClinics,
  login,
  logout,
  pairDevice,
  refreshSession,
  switchClinicSession,
  unpairClinic,
} from "./api/auth";
export {
  ClinicSwitchError,
  switchClinic,
  activateClinicFromStoredRefresh,
  type SwitchClinicOptions,
} from "./switchClinic";
export {
  RemoveClinicError,
  removeClinic,
  type RemoveClinicResult,
  type RemoveClinicOptions,
} from "./removeClinic";
export {
  isRecyclingTokens,
  recycleTokens,
  restoreSavedSession,
} from "./refresh/tokenRecycle";
export {
  loginWithBiometrics,
  offerBiometricLogin,
  unlockForOfflineEntry,
} from "./biometricLogin";
export { sessionUiBinding, type SessionUiPort } from "./sessionUiBinding";
export { grantOfflineAccess, prepareOfflineScheduleEntry } from "./offlineEntry";
export { isTerminalRefreshFailure } from "./refresh/refreshFailure";
export { resumePendingDeviceLogout } from "./deviceLogout";
export { resumePendingClinicRemovals } from "./removeClinic";
export { reconcilePairedClinicBinding } from "./reconcilePairedClinicBinding";
export { rememberActiveClinicSession } from "./rememberActiveClinicSession";
export { useTokenRefresh } from "./hooks/useTokenRefresh";
