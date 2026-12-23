import { useAuthStore } from "../state/authStore";

export function getSessionSnapshot() {
  const state = useAuthStore.getState();
  return {
    user: state.user,
    customerId: state.customerId,
    accessToken: state.accessToken,
    refreshToken: state.refreshToken,
    expiresAt: state.expiresAt,
    hasRefreshCredential: state.hasRefreshCredential,
  };
}
