import { httpClient } from "@/core/api";

import { AUTH_LOGOUT_PATH } from "../constants/auth.constants";

/** Best-effort server revoke. Missing tokens are already success on the server. */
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
