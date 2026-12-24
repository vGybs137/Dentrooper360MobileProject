import { sameCustomerId } from "@/shared";

import { useAuthStore } from "../state/authStore";
import { useProviderSessionStore } from "../state/providerSessionStore";
import { clearProviderSession } from "../vault/clearProviderSession";

/**
 * Removes a clinic's provider session from the vault and memory, and drops the
 * saved provider when that clinic is active. Device credentials are untouched.
 */
export async function forgetProviderSession(
  customerId: string | null,
): Promise<void> {
  if (customerId) {
    await clearProviderSession(customerId);
  }

  const provider = useProviderSessionStore.getState();
  if (
    provider.session &&
    (!customerId || sameCustomerId(provider.session.customerId, customerId))
  ) {
    provider.clearSession();
  }

  const auth = useAuthStore.getState();
  if (!customerId || sameCustomerId(auth.customerId, customerId)) {
    auth.setUser(null);
    auth.setOfflineAccessGranted(false);
  }
}
