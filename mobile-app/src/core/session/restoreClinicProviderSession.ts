import {
  isProviderSessionExpired,
  readProviderSession,
  useAuthStore,
  useProviderSessionStore,
} from "@/core/security";
import { sameCustomerId } from "@/shared";

import { getCurrentUser } from "./api/getCurrentUser";

function isCurrent(customerId: string, generation: number): boolean {
  const provider = useProviderSessionStore.getState();
  return (
    !provider.logoutInProgress &&
    provider.generation === generation &&
    sameCustomerId(useAuthStore.getState().customerId, customerId)
  );
}

/**
 * After a clinic handoff, resumes the provider session stored for that clinic
 * only when the server confirms it for the same provider. Otherwise the clinic
 * opens on the password login. Never reuses another clinic's provider.
 */
export async function restoreClinicProviderSession(customerId: string): Promise<boolean> {
  const provider = useProviderSessionStore.getState();
  if (provider.logoutInProgress) {
    return false;
  }
  provider.clearSession();

  let candidateToken: string | null = null;
  try {
    const stored = await readProviderSession(customerId);
    if (!stored || isProviderSessionExpired(stored, Date.now())) {
      return false;
    }
    if (!isCurrent(customerId, useProviderSessionStore.getState().generation)) {
      return false;
    }

    candidateToken = stored.token;
    useProviderSessionStore.getState().setSession(stored);
    const generation = useProviderSessionStore.getState().generation;
    const user = await getCurrentUser();
    if (
      user.id !== stored.providerId ||
      user.operatorId !== stored.operatorId ||
      !isCurrent(customerId, generation)
    ) {
      dropCandidate(candidateToken);
      return false;
    }

    useAuthStore.getState().setUser(user);
    return true;
  } catch {
    dropCandidate(candidateToken);
    return false;
  }
}

function dropCandidate(token: string | null): void {
  const current = useProviderSessionStore.getState();
  if (token && current.session?.token === token) {
    current.clearSession();
  }
}
