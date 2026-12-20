import { clinicHasSuccessfulSync } from "@/core/database/clinicRegistry";
import { canonicalCustomerId } from "@/helpers/auth/customerId";
import { clearSession } from "@/core/security/session/sessionVault";
import { readStoredRefreshToken } from "@/core/security/vault/refreshTokenVault";
import { hydrateAuthStore, useAuthStore } from "@/core/security";

/**
 * Confirm this clinic can be opened from local data.
 * Caches the vault refresh token in memory for a later real refresh.
 * Does not grant access and does not create an access token.
 * An empty vault clears the saved session.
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

/** Allow local clinic screens. No-op once a real access token exists. */
export function grantOfflineAccess(): boolean {
  const state = useAuthStore.getState();
  if (
    state.logoutInProgress ||
    state.accessToken ||
    !state.user ||
    !state.customerId ||
    !state.hasRefreshCredential ||
    !state.refreshToken
  ) {
    return false;
  }

  state.setOfflineAccessGranted(true);
  return true;
}
