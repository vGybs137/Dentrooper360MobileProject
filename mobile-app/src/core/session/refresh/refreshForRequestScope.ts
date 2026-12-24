import { hydrateAuthStore, readRequestCredentials, useAuthStore } from "@/core/security";

import { restoreSavedSession } from "./restoreSavedSession";
import { runScopedRefresh } from "./runScopedRefresh";
import { recycleTokens } from "./sessionRefresh";

/** Binds the scoped device refresh used by the API client retry policy. */
export async function refreshForRequestScope(
  scopeKey: string,
  sentAccessToken: string | null,
): Promise<boolean> {
  await hydrateAuthStore();
  return runScopedRefresh(
    {
      readScopeKey: () => readRequestCredentials().scopeKey,
      readAccessToken: () => useAuthStore.getState().accessToken,
      hasMemoryRefreshToken: () => Boolean(useAuthStore.getState().refreshToken),
      recycle: recycleTokens,
      restore: restoreSavedSession,
    },
    scopeKey,
    sentAccessToken,
  );
}
