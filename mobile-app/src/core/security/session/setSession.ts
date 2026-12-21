import { useAuthStore } from "../state/authStore";
import type { AuthSession } from "../types/authSession";
import { persistRefreshTokenSecurely } from "../vault/persistRefreshTokenSecurely";

import { commitCredentialWrite } from "./commitCredentialWrite";
import { CredentialWriteRejectedError } from "./CredentialWriteRejectedError";
import { revokeRefreshTokenBestEffort } from "./revokeRefreshToken";
import { withSessionWriteLock } from "./sessionLock";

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
