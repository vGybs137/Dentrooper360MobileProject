import { sameCustomerId } from "@/shared";

import { useAuthStore } from "../state/authStore";
import { useProviderSessionStore } from "../state/providerSessionStore";
import type { AuthUser, ProviderSession } from "../types";
import { persistProviderSession } from "../vault/persistProviderSession";

import { CredentialWriteRejectedError } from "./CredentialWriteRejectedError";
import { revokeProviderSessionBestEffort } from "./revokeProviderSessionBestEffort";

/**
 * Commits a provider session issued by login for the active clinic. A session
 * issued for another clinic or provider, or after a logout or provider change
 * began, is revoked instead of stored.
 */
export async function establishProviderSession(
  user: AuthUser,
  session: ProviderSession,
  capturedGeneration: number,
): Promise<void> {
  const activeCustomerId = useAuthStore.getState().customerId;
  const matches =
    session.providerId === user.id &&
    session.operatorId === user.operatorId &&
    Boolean(user.operatorId) &&
    sameCustomerId(session.customerId, activeCustomerId) &&
    sameCustomerId(user.customerId, session.customerId);

  if (!matches || !(await persistProviderSession(session, capturedGeneration))) {
    await revokeProviderSessionBestEffort(session.token);
    throw new CredentialWriteRejectedError(null);
  }

  const provider = useProviderSessionStore.getState();
  if (provider.logoutInProgress || provider.generation !== capturedGeneration) {
    await revokeProviderSessionBestEffort(session.token);
    throw new CredentialWriteRejectedError(null);
  }

  provider.setSession(session);
  const auth = useAuthStore.getState();
  auth.setUser(user);
  auth.setOfflineAccessGranted(false);
}
