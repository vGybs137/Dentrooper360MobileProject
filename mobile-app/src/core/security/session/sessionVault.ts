import {
  shouldDiscardStaleRefresh,
  withSessionWriteLock,
} from "@/core/security/session/sessionLock";
import {
  hydrateAuthStore,
  useAccessToken,
  useAuthStore,
  useAuthUser,
  useCanUnlockSession,
  useCustomerId,
  useHasRefreshCredential,
  useIsAuthenticated,
  useRefreshToken,
} from "@/core/security/state/authStore";
import { revokeRefreshTokenBestEffort } from "@/core/security/session/revokeRefreshToken";
import {
  clearRefreshTokenSecurely,
  persistRefreshTokenSecurely,
} from "@/core/security/vault/refreshTokenVault";
import {
  commitCredentialWrite,
  CredentialWriteRejectedError,
} from "@/core/security/session/deviceLogoutCore";
import type { AuthSession } from "@/core/security/types/authSession";
import type { AuthUser } from "@/core/security/types/authUser";

/**
 * Session vault facade.
 * Access token: memory only. Refresh: device-only SecureStore, cached in memory after login.
 */
export function getSessionSnapshot() {
  const state = useAuthStore.getState();
  return {
    user: state.user,
    customerId: state.customerId,
    accessToken: state.accessToken,
    refreshToken: state.refreshToken,
    expiresAt: state.expiresAt,
    hasRefreshCredential: state.hasRefreshCredential,
  };
}

export async function setSession(session: AuthSession): Promise<void> {
  const capturedEpoch = useAuthStore.getState().sessionEpoch;
  await withSessionWriteLock(() => {
    const state = useAuthStore.getState();
    return commitCredentialWrite({
      logoutInProgress: state.logoutInProgress,
      sessionEpoch: state.sessionEpoch,
      capturedEpoch,
      refreshToken: session.refreshToken || null,
      revoke: revokeRefreshTokenBestEffort,
      commit: async () => {
        const wrote = await persistRefreshTokenSecurely(
          session.refreshToken,
          capturedEpoch,
        );
        if (!wrote) {
          throw new CredentialWriteRejectedError(session.refreshToken || null);
        }
        useAuthStore.getState().setSession(session);
      },
    });
  });
}

/** Caller already holds the session write lock. */
export async function clearSessionWithinLock(options?: {
  capturedCustomerId?: string | null;
}): Promise<void> {
  await hydrateAuthStore();
  if (
    shouldDiscardStaleRefresh(
      useAuthStore.getState().customerId,
      options?.capturedCustomerId,
    )
  ) {
    return;
  }

  await clearRefreshTokenSecurely();
  useAuthStore.getState().clearSession();
}

export async function clearSession(options?: {
  capturedCustomerId?: string | null;
}): Promise<void> {
  await withSessionWriteLock(() => clearSessionWithinLock(options));
}

export async function clearAllSecurityState(): Promise<void> {
  await clearRefreshTokenSecurely();
  useAuthStore.getState().clearAll();
}

export function setPairedCustomerId(customerId: string | null): void {
  useAuthStore.getState().setCustomerId(customerId);
}

export {
  hydrateAuthStore,
  useAccessToken,
  useAuthStore,
  useAuthUser,
  useCanUnlockSession,
  useCustomerId,
  useHasRefreshCredential,
  useIsAuthenticated,
  useRefreshToken,
};

export type { AuthSession, AuthUser };
