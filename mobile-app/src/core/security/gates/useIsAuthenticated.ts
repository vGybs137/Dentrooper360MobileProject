import { useAuthStore } from "../state/authStore";

import { useHasActiveProviderSession } from "./useHasActiveProviderSession";

/** Device access token and a provider session for the saved provider are both present. */
export function useIsAuthenticated(): boolean {
  const hasDeviceSession = useAuthStore((state) => Boolean(state.accessToken));
  const hasProviderSession = useHasActiveProviderSession();
  return hasDeviceSession && hasProviderSession;
}
