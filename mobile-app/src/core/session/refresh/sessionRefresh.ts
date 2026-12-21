import { ApiError } from "@/core/api";
import { readAccessTokenCustomerId } from "@/core/database";
import {
  clearSession,
  CredentialWriteRejectedError,
  hydrateAuthStore,
  useAuthStore,
  type AuthSession,
} from "@/core/security";

import { refreshSession } from "../api/refreshSession";
import { sessionMessagesBinding } from "../sessionMessagesBinding";
import { isTerminalRefreshFailure } from "./refreshFailure";

let recyclePromise: Promise<AuthSession> | null = null;

export function isRecyclingTokens(): boolean {
  return recyclePromise !== null;
}

async function performSessionRefresh(): Promise<AuthSession> {
  await hydrateAuthStore();
  if (useAuthStore.getState().logoutInProgress) {
    throw new CredentialWriteRejectedError(null);
  }

  const refreshToken = useAuthStore.getState().refreshToken;
  if (!refreshToken) {
    throw new ApiError(
      sessionMessagesBinding.get().sessionRefreshFailed(),
      401,
    );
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

export async function recycleTokens(): Promise<AuthSession> {
  if (recyclePromise) {
    return recyclePromise;
  }

  recyclePromise = performSessionRefresh().finally(() => {
    recyclePromise = null;
  });

  return recyclePromise;
}
