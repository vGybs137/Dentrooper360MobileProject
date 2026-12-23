import { useAuthStore } from "../state/authStore";

export function canUnlockSession(): boolean {
  const { hasRefreshCredential, user, customerId, accessToken } =
    useAuthStore.getState();
  return (
    Boolean(hasRefreshCredential && user && customerId) && !accessToken
  );
}
