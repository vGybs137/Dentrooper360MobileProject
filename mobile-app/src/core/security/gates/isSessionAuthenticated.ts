import { useAuthStore } from "../state/authStore";

import { hasActiveProviderSession } from "./hasActiveProviderSession";

/** A device access token alone is not provider authentication. */
export function isSessionAuthenticated(): boolean {
  return Boolean(useAuthStore.getState().accessToken) && hasActiveProviderSession();
}
