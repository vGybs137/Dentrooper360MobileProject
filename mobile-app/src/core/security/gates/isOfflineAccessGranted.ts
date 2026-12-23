import { useAuthStore } from "../state/authStore";

/** Local schedule access. Not a credential and not sent on requests. */
export function isOfflineAccessGranted(): boolean {
  const {
    offlineAccessGranted,
    user,
    customerId,
    hasRefreshCredential,
    accessToken,
  } = useAuthStore.getState();
  return (
    offlineAccessGranted &&
    Boolean(user && customerId && hasRefreshCredential) &&
    !accessToken
  );
}
