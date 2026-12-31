import { sameCustomerId } from "@/shared";

import { hydrateAuthStore, useAuthStore } from "../state/authStore";
import { useProviderSessionStore } from "../state/providerSessionStore";
import { readProviderSession } from "../vault/readProviderSession";

import { forgetProviderSession } from "./forgetProviderSession";
import { isProviderSessionBound } from "./isProviderSessionBound";
import { isProviderSessionExpired } from "./isProviderSessionExpired";

function isStillCurrent(
  capturedGeneration: number,
  customerId: string,
  providerId: string,
  operatorId: string,
): boolean {
  const current = useProviderSessionStore.getState();
  const auth = useAuthStore.getState();
  return (
    !current.logoutInProgress &&
    current.generation === capturedGeneration &&
    sameCustomerId(auth.customerId, customerId) &&
    auth.user?.id === providerId &&
    auth.user?.operatorId === operatorId
  );
}

/**
 * Loads the active clinic's stored provider session into memory for the saved
 * provider. Never calls the network and never selects a provider by itself.
 * A missing session, one for a different provider, or one past its absolute
 * expiry drops the saved provider so the next step is a password login.
 */
export async function restoreProviderSession(nowMs = Date.now()): Promise<boolean> {
  await hydrateAuthStore();
  const { customerId, user } = useAuthStore.getState();
  const provider = useProviderSessionStore.getState();
  if (provider.logoutInProgress || !customerId || !user?.operatorId) {
    return false;
  }
  if (
    isProviderSessionBound(provider.session, {
      customerId,
      providerId: user.id,
      operatorId: user.operatorId,
    })
  ) {
    return true;
  }

  const capturedGeneration = provider.generation;
  const stored = await readProviderSession(customerId, user.operatorId);
  if (!isStillCurrent(capturedGeneration, customerId, user.id, user.operatorId)) {
    return false;
  }
  if (
    !stored ||
    stored.providerId !== user.id ||
    stored.operatorId !== user.operatorId ||
    isProviderSessionExpired(stored, nowMs)
  ) {
    await forgetProviderSession(customerId);
    return false;
  }

  useProviderSessionStore.getState().setSession(stored);
  return true;
}
