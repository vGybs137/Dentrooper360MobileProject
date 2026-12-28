import { ApiError, httpClient, PROVIDER_SESSION_HEADER } from "@/core/api";

import { AUTH_LOGOUT_PATH } from "../constants/auth.constants";

/**
 * Revokes one provider session on the server. Sends no refresh token, so the
 * device registration and every other provider session stay valid.
 * Returns true when the server accepted the revocation or the session is already gone.
 */
export async function revokeProviderSessionBestEffort(
  token: string | null | undefined,
): Promise<boolean> {
  const trimmed = token?.trim();
  if (!trimmed) {
    return true;
  }

  try {
    await httpClient.post(
      AUTH_LOGOUT_PATH,
      {},
      { skipAuth: true, headers: { [PROVIDER_SESSION_HEADER]: trimmed } },
    );
    return true;
  } catch (error) {
    if (error instanceof ApiError && (error.status === 401 || error.status === 404)) {
      return true;
    }
    // Local deletion still proceeds when the network call fails.
    return false;
  }
}
