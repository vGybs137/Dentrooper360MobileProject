import { refreshSession } from "@/core/session/api/auth";
import { readAccessTokenCustomerId } from "@/core/database/readAccessTokenCustomerId";
import { isTerminalRefreshFailure } from "@/core/session/refresh/refreshFailure";
import { clearSession } from "@/core/security/session/sessionVault";
import { readStoredRefreshToken } from "@/core/security/vault/refreshTokenVault";
import { CredentialWriteRejectedError } from "@/core/security";
import { t } from "@/localization/i18n";
import { hydrateAuthStore, useAuthStore } from "@/stores";
import { ApiError } from "@/core/api/types";
import type { AuthSession } from "@/core/session/types";

let recyclePromise: Promise<AuthSession> | null = null;
let unlockPromise: Promise<AuthSession | null> | null = null;

export function isRecyclingTokens(): boolean {
  return recyclePromise !== null;
}

export async function recycleTokens(): Promise<AuthSession> {
  if (recyclePromise) {
    return recyclePromise;
  }

  recyclePromise = performSessionRefresh().finally(() => {
    recyclePromise = null;
  });

  return recyclePromise;
}

async function performSessionRefresh(): Promise<AuthSession> {
  await hydrateAuthStore();
  if (useAuthStore.getState().logoutInProgress) {
    throw new CredentialWriteRejectedError(null);
  }

  const refreshToken = useAuthStore.getState().refreshToken;
  if (!refreshToken) {
    throw new ApiError(t("errors:auth.sessionRefresh"), 401);
  }

  const capturedCustomerId = readAccessTokenCustomerId(refreshToken);

  try {
    return await refreshSession({ refreshToken, capturedCustomerId });
  } catch (error) {
    if (error instanceof CredentialWriteRejectedError) {
      throw error;
    }

    if (isTerminalRefreshFailure(error)) {
      await clearSession({ capturedCustomerId });
    }

    throw error;
  }
}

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
      "@/core/session/deviceLogout"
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
