import { hasActiveProviderSession, useAuthStore } from "@/core/security";

/**
 * Allow local clinic screens for the provider whose stored session was restored.
 * No-op once a real access token exists.
 */
export function grantOfflineAccess(): boolean {
  const state = useAuthStore.getState();
  if (
    !hasActiveProviderSession() ||
    state.logoutInProgress ||
    state.accessToken ||
    !state.user ||
    !state.customerId ||
    !state.hasRefreshCredential ||
    !state.refreshToken
  ) {
    return false;
  }

  state.setOfflineAccessGranted(true);
  return true;
}
