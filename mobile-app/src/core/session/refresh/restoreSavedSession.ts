import {
  clearSession,
  CredentialWriteRejectedError,
  hydrateAuthStore,
  readStoredRefreshToken,
  restoreProviderSession,
  useAuthStore,
  type AuthSession,
} from "@/core/security";

import { refreshSession } from "../api/refreshSession";
import { resumePendingProviderLogout } from "../resumePendingProviderLogout";
import { retryPendingProviderRevocations } from "../retryPendingProviderRevocations";
import { isTerminalRefreshFailure } from "./refreshFailure";

let unlockPromise: Promise<AuthSession | null> | null = null;

async function restoreStoredProvider(): Promise<void> {
  try {
    await resumePendingProviderLogout();
    try {
      await retryPendingProviderRevocations();
    } catch {
      // The pending revocation record stays for a later launch.
    }
  } catch {
    // The marker stays; the provider session is not restored while it is set.
  }

  try {
    await restoreProviderSession();
  } catch {
    // Keychain read failure. The provider stays signed out in memory until the next attempt.
  }
}

function currentDeviceSession(): AuthSession | null {
  const state = useAuthStore.getState();
  if (!state.accessToken) {
    return null;
  }
  return {
    accessToken: state.accessToken,
    refreshToken: state.refreshToken ?? "",
    expiresAt: new Date(state.expiresAt ?? Date.now()),
    user: state.user,
  };
}

/**
 * Cold start: restores the provider session saved for the saved provider (no
 * network, never a new identity), then mints a device access JWT from the
 * device-only refresh token. Returns null when nothing usable is stored or the
 * server permanently rejected the device credential. A timeout or server error
 * leaves the stored token in place and rejects.
 */
export async function restoreSavedSession(): Promise<AuthSession | null> {
  if (unlockPromise) {
    return unlockPromise;
  }

  unlockPromise = (async () => {
    await hydrateAuthStore();
    await restoreStoredProvider();

    const existing = currentDeviceSession();
    if (existing) {
      return existing;
    }

    if (!useAuthStore.getState().hasRefreshCredential) {
      return null;
    }

    const refreshToken = await readStoredRefreshToken();
    if (!refreshToken) {
      await clearSession();
      return null;
    }

    const capturedCustomerId = useAuthStore.getState().customerId;
    useAuthStore.getState().setRefreshToken(refreshToken);

    try {
      return await refreshSession({ refreshToken, capturedCustomerId });
    } catch (error) {
      if (error instanceof CredentialWriteRejectedError) {
        return null;
      }

      if (isTerminalRefreshFailure(error)) {
        await clearSession({ capturedCustomerId });
        return null;
      }

      throw error;
    }
  })().finally(() => {
    unlockPromise = null;
  });

  return unlockPromise;
}
