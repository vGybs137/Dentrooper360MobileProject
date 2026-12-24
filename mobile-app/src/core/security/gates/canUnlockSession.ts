import { useAuthStore } from "../state/authStore";

import { isSessionAuthenticated } from "./isSessionAuthenticated";

/** The saved device session and provider can be restored from the vault. */
export function canUnlockSession(): boolean {
  const { hasRefreshCredential, user, customerId } = useAuthStore.getState();
  return (
    Boolean(hasRefreshCredential && user && customerId) && !isSessionAuthenticated()
  );
}
