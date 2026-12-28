import { useAuthStore } from "../state/authStore";

import { hasActiveProviderSession } from "./hasActiveProviderSession";

/**
 * Local schedule access. Not a credential and not sent on requests. Requires the
 * saved provider's stored session, so local verification never names a provider.
 */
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
    !accessToken &&
    hasActiveProviderSession()
  );
}
