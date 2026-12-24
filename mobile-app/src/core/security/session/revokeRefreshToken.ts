import { httpClient } from "@/core/api";

import { AUTH_LOGOUT_PATH } from "../constants/auth.constants";

/**
 * Best-effort server revoke of the whole registration the refresh token belongs to:
 * device sessions, provider sessions and recovery credential. Only for a device
 * credential this client must not keep; provider logout never calls this.
 */
export async function revokeRefreshTokenBestEffort(
  token: string,
): Promise<void> {
  const trimmed = token.trim();
  if (!trimmed) {
    return;
  }

  try {
    await httpClient.post(
      AUTH_LOGOUT_PATH,
      { refresh_token: trimmed },
      { skipAuth: true },
    );
  } catch {
    // Local deletion still proceeds when the network call fails.
  }
}
