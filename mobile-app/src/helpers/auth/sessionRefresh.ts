import { refreshSession } from "@/api/functions/auth";
import { readAccessTokenCustomerId } from "@/database/readAccessTokenCustomerId";
import { persistSession } from "@/helpers/auth/auth";
import { isTerminalRefreshFailure } from "@/helpers/auth/refreshFailure";
import { clearSession } from "@/security/session/sessionVault";
import { readStoredRefreshToken } from "@/security/vault/refreshTokenVault";
import { CredentialWriteRejectedError } from "@/session/deviceLogoutCore";
import { t } from "@/i18n";
import { hydrateAuthStore, useAuthStore } from "@/stores";
import { ApiError } from "@/types/api";
import type { AuthSession } from "@/types/auth";

let recyclePromise: Promise<AuthSession> | null = null;
let unlockPromise: Promise<AuthSession | null> | null = null;
let refreshMutex: Promise<unknown> = Promise.resolve();

export function isRecyclingTokens(): boolean {
  return recyclePromise !== null;
}

/** Serializes refresh HTTP so startup, recycle, and clinic-switch refresh cannot overlap. */
export function withSessionRefreshLock<T>(action: () => Promise<T>): Promise<T> {
  const run = refreshMutex.then(action, action);
  refreshMutex = run.then(
    () => undefined,
    () => undefined,
  );
  return run;
}

export async function recycleTokens(): Promise<AuthSession> {
  if (recyclePromise) {
    return recyclePromise;
  }

  recyclePromise = withSessionRefreshLock(performSessionRefresh).finally(() => {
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
  const capturedEpoch = useAuthStore.getState().sessionEpoch;

  try {
    const session = await refreshSession({ refreshToken });
    return await persistSession(session, undefined, {
      capturedCustomerId,
      capturedEpoch,
    });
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
      "@/session/deviceLogout"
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

    useAuthStore.getState().setRefreshToken(refreshToken);

    try {
      return await recycleTokens();
    } catch (error) {
      if (error instanceof CredentialWriteRejectedError) {
        return null;
      }

      if (isTerminalRefreshFailure(error)) {
        return null;
      }

      throw error;
    }
  })().finally(() => {
    unlockPromise = null;
  });

  return unlockPromise;
}
