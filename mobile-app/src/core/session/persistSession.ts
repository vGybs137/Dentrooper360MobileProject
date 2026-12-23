import { rememberClinicUserProfile } from "@/core/database";
import {
  commitCredentialWrite,
  CredentialWriteRejectedError,
  hydrateAuthStore,
  persistClinicRefreshToken,
  persistRefreshTokenSecurely,
  revokeRefreshTokenBestEffort,
  shouldDiscardStaleRefresh,
  useAuthStore,
  withSessionWriteLock,
  type AuthSession,
} from "@/core/security";
import { canonicalCustomerId, sameCustomerId } from "@/shared";

import { userForDeviceSession } from "./sessionUser";

async function writeSession(
  session: AuthSession,
  customerId: string | null | undefined,
  capturedCustomerId: string | null | undefined,
  capturedEpoch: number,
): Promise<AuthSession> {
  await hydrateAuthStore();

  const store = useAuthStore.getState();
  if (store.logoutInProgress || store.sessionEpoch !== capturedEpoch) {
    throw new CredentialWriteRejectedError(session.refreshToken || null);
  }

  if (shouldDiscardStaleRefresh(store.customerId, capturedCustomerId)) {
    return {
      accessToken: store.accessToken ?? session.accessToken,
      refreshToken: store.refreshToken ?? session.refreshToken,
      expiresAt: store.expiresAt ? new Date(store.expiresAt) : session.expiresAt,
      user: store.user,
    };
  }

  const previousCustomerId = store.customerId;
  const previousRefresh = store.refreshToken;
  const resolvedCustomerId =
    canonicalCustomerId(session.user?.customerId) ??
    canonicalCustomerId(customerId);
  const customerChanged = Boolean(
    previousCustomerId &&
      resolvedCustomerId &&
      !sameCustomerId(previousCustomerId, resolvedCustomerId),
  );
  const merged: AuthSession = {
    ...session,
    user: userForDeviceSession(session.user, store.user, customerChanged),
  };

  if (customerChanged && previousCustomerId && previousRefresh) {
    const savedPrevious = await persistClinicRefreshToken(
      previousCustomerId,
      previousRefresh,
      capturedEpoch,
    );
    if (!savedPrevious) {
      throw new CredentialWriteRejectedError(session.refreshToken || null);
    }
  }

  if (resolvedCustomerId) {
    store.setCustomerId(resolvedCustomerId);
  } else if (customerId !== undefined) {
    store.setCustomerId(customerId);
  }

  store.setSession(merged);

  if (resolvedCustomerId && merged.user) {
    await rememberClinicUserProfile(resolvedCustomerId, {
      fullName: merged.user.fullName,
      email: merged.user.email,
    });
  }

  const savedActive = await persistRefreshTokenSecurely(
    merged.refreshToken,
    capturedEpoch,
  );
  if (!savedActive) {
    throw new CredentialWriteRejectedError(merged.refreshToken || null);
  }

  if (resolvedCustomerId) {
    const savedClinic = await persistClinicRefreshToken(
      resolvedCustomerId,
      merged.refreshToken,
      capturedEpoch,
    );
    if (!savedClinic) {
      throw new CredentialWriteRejectedError(merged.refreshToken || null);
    }
  }

  return merged;
}

export async function persistSession(
  session: AuthSession,
  customerId?: string | null,
  options?: { capturedCustomerId?: string | null; capturedEpoch?: number },
): Promise<AuthSession> {
  const capturedEpoch =
    options?.capturedEpoch ?? useAuthStore.getState().sessionEpoch;

  return withSessionWriteLock(() => {
    const state = useAuthStore.getState();
    return commitCredentialWrite({
      logoutInProgress: state.logoutInProgress,
      sessionEpoch: state.sessionEpoch,
      capturedEpoch,
      refreshToken: session.refreshToken || null,
      revoke: revokeRefreshTokenBestEffort,
      commit: () =>
        writeSession(
          session,
          customerId,
          options?.capturedCustomerId,
          capturedEpoch,
        ),
    });
  });
}
