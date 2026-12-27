import { sameCustomerId } from "@/shared";

import { clearPendingProviderRevocation } from "./clearPendingProviderRevocation";
import { useProviderSessionStore } from "../state/providerSessionStore";
import { clearClinicRefreshToken } from "../vault/clearClinicRefreshToken";
import { clearProviderSession } from "../vault/clearProviderSession";
import { clearRegistrationRecoveryToken } from "../vault/clearRegistrationRecoveryToken";

/** Deletes every stored credential of one clinic registration: refresh, recovery and provider session. */
export async function clearClinicCredentials(customerId: string): Promise<void> {
  await clearClinicRefreshToken(customerId);
  await clearRegistrationRecoveryToken(customerId);
  await clearProviderSession(customerId);
  await clearPendingProviderRevocation({ customerId });

  const provider = useProviderSessionStore.getState();
  if (provider.session && sameCustomerId(provider.session.customerId, customerId)) {
    provider.clearSession();
  }
}
