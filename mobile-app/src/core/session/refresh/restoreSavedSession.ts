import { readAccessTokenCustomerId } from "@/core/database";
import {
  clearSession,
  CredentialWriteRejectedError,
  hydrateAuthStore,
  readStoredRefreshToken,
  useAuthStore,
  type AuthSession,
} from "@/core/security";

import { refreshSession } from "../api/refreshSession";
import { isTerminalRefreshFailure } from "./refreshFailure";

let unlockPromise: Promise<AuthSession | null> | null = null;

/**
 * Cold start: read the device-only refresh token and mint an access JWT.
 * Returns null when nothing usable is stored, or the server rejected the token.
 * A timeout or a server error leaves the stored token in place and rejects.
 */
export async function restoreSavedSession(): Promise<AuthSession | null> {
  if (unlockPromise) {
    return unlockPromise;
  }

  unlockPromise = (async () => {
    await hydrateAuthStore();

    const { resumePendingDeviceLogout } = await import(
      "../resumePendingDeviceLogout"
    );
    try {
      if (await resumePendingDeviceLogout()) {
        return null;
      }
    } catch {
      return null;
    }

    if (useAuthStore.getState().accessToken && useAuthStore.getState().user) {
      return {
        accessToken: useAuthStore.getState().accessToken!,
        refreshToken: useAuthStore.getState().refreshToken ?? "",
        expiresAt: new Date(useAuthStore.getState().expiresAt ?? Date.now()),
        user: useAuthStore.getState().user!,
      };
    }

    if (!useAuthStore.getState().hasRefreshCredential) {
      return null;
    }

    const refreshToken = await readStoredRefreshToken();
    if (!refreshToken) {
      await clearSession();
      return null;
    }

    const capturedCustomerId = readAccessTokenCustomerId(refreshToken);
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
