import type { ApiRequestCredentials } from "@/core/api";

import { useAuthStore } from "../state/authStore";
import { useProviderSessionStore } from "../state/providerSessionStore";

import { isProviderSessionBound } from "./isProviderSessionBound";

/**
 * Credentials for the next request and the scope they belong to: the active
 * registration, operator identity, provider session generation and session epoch.
 * The provider token is withheld during logout and for another clinic or operator.
 */
export function readRequestCredentials(): ApiRequestCredentials {
  const auth = useAuthStore.getState();
  const provider = useProviderSessionStore.getState();
  const bound =
    !provider.logoutInProgress &&
    isProviderSessionBound(provider.session, {
      customerId: auth.customerId,
      providerId: auth.user?.id ?? null,
      operatorId: auth.user?.operatorId ?? null,
    });

  return {
    accessToken: auth.accessToken,
    providerSessionToken: bound ? (provider.session?.token ?? null) : null,
    scopeKey: `${auth.customerId ?? "-"}|${auth.user?.operatorId ?? "-"}|${provider.generation}|${auth.sessionEpoch}`,
  };
}
