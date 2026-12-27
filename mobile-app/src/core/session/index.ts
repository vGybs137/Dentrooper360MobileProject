/**
 * Public session module surface: authentication API, session lifecycle,
 * clinic switching and removal. Prefer importing from `@/core/session`.
 */

export { getCurrentUser } from "./api/getCurrentUser";
export { listClinics } from "./api/listClinics";
export { login } from "./api/login";
export { logout } from "./api/logout";
export { pairDevice } from "./api/pairDevice";
export { refreshSession } from "./api/refreshSession";
export { switchClinicSession } from "./api/switchClinicSession";
export { unpairClinic } from "./api/unpairClinic";
export {
  AUTH_CLINIC_REGISTRY_QUERY_KEY,
  AUTH_CLINICS_QUERY_KEY,
  AUTH_ME_QUERY_KEY,
} from "./constants/authQueryKeys.constants";
export { activateClinicFromStoredRefresh } from "./activateClinicFromStoredRefresh";
export { ensureClinicDeviceSession } from "./ensureClinicDeviceSession";
export { ClinicSwitchError } from "./ClinicSwitchError";
export { switchClinic } from "./switchClinic";
export type { SwitchClinicOptions } from "./switchClinic.types";
export { RemoveClinicError } from "./RemoveClinicError";
export {
  removeClinic,
  type RemoveClinicOptions,
  type RemoveClinicResult,
} from "./removeClinic";
export { restoreSavedSession } from "./refresh/restoreSavedSession";
export { isRecyclingTokens, recycleTokens } from "./refresh/sessionRefresh";
export { loginWithBiometrics } from "./loginWithBiometrics";
export { offerBiometricLogin } from "./offerBiometricLogin";
export { unlockForOfflineEntry } from "./unlockForOfflineEntry";
export {
  sessionMessagesBinding,
  type SessionMessagesPort,
} from "./sessionMessagesBinding";
export { sessionUiBinding, type SessionUiPort } from "./sessionUiBinding";
export {
  useClinicSwitchError,
  useClinicSwitchStore,
  useIsSwitchingClinic,
} from "./state/clinicSwitchStore";
export { grantOfflineAccess } from "./grantOfflineAccess";
export { prepareOfflineScheduleEntry } from "./prepareOfflineScheduleEntry";
export { isTerminalRefreshFailure } from "./refresh/refreshFailure";
export { resumePendingProviderLogout } from "./resumePendingProviderLogout";
export { retryPendingProviderRevocations } from "./retryPendingProviderRevocations";
export { rejectProviderSession } from "./rejectProviderSession";
export { refreshForRequestScope } from "./refresh/refreshForRequestScope";
export { resumePendingClinicRemovals } from "./resumePendingClinicRemovals";
export { reconcilePairedClinicBinding } from "./reconcilePairedClinicBinding";
export { rememberActiveClinicSession } from "./rememberActiveClinicSession";
export { useTokenRefresh } from "./hooks/useTokenRefresh";
export type {
  ClinicMembership,
  ClinicsList,
  LoginRequest,
  PairRequest,
  PairResponse,
  SwitchClinicRequest,
  UnpairClinicRequest,
} from "./types";
