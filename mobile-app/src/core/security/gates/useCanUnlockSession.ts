import { useAuthStore } from "../state/authStore";

import { useIsAuthenticated } from "./useIsAuthenticated";

/** The saved device session and provider can be restored from the vault (cold start). */
export function useCanUnlockSession(): boolean {
  const restorable = useAuthStore((state) =>
    Boolean(state.hasRefreshCredential && state.user && state.customerId),
  );
  const isAuthenticated = useIsAuthenticated();
  return restorable && !isAuthenticated;
}
