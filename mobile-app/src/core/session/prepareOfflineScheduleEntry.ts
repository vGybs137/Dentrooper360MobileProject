import { clinicHasSuccessfulSync } from "@/core/database";
import {
  clearSession,
  hydrateAuthStore,
  readStoredRefreshToken,
  restoreProviderSession,
  useAuthStore,
} from "@/core/security";
import { canonicalCustomerId } from "@/shared";

/**
 * Confirm this clinic can be opened from local data by the provider whose
 * unexpired session is still stored. Caches the vault refresh token in memory
 * for a later real refresh. Does not grant access, does not create an access
 * token and never establishes a provider. An empty vault clears the saved session.
 */
export async function prepareOfflineScheduleEntry(
  customerId: string,
): Promise<boolean> {
  try {
    await hydrateAuthStore();
    const state = useAuthStore.getState();
    const requested = canonicalCustomerId(customerId);
    if (
      state.logoutInProgress ||
      !requested ||
      state.customerId !== requested ||
      state.accessToken ||
      !state.user ||
      !state.hasRefreshCredential
    ) {
      return false;
    }

    if (!(await clinicHasSuccessfulSync(requested))) {
      return false;
    }

    if (!(await restoreProviderSession())) {
      return false;
    }

    const refreshToken = await readStoredRefreshToken();
    if (!refreshToken) {
      await clearSession();
      return false;
    }

    useAuthStore.getState().setRefreshToken(refreshToken);
    return true;
  } catch {
    return false;
  }
}
