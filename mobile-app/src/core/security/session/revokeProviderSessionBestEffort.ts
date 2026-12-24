import { httpClient, PROVIDER_SESSION_HEADER } from "@/core/api";

import { AUTH_LOGOUT_PATH } from "../constants/auth.constants";

/**
 * Revokes one provider session on the server. Sends no refresh token, so the
 * device registration and every other provider session stay valid.
 */
export async function revokeProviderSessionBestEffort(
  token: string | null | undefined,
): Promise<void> {
  const trimmed = token?.trim();
  if (!trimmed) {
    return;
  }

  try {
    await httpClient.post(
      AUTH_LOGOUT_PATH,
      {},
      { skipAuth: true, headers: { [PROVIDER_SESSION_HEADER]: trimmed } },
    );
  } catch {
    // Local deletion still proceeds when the network call fails.
  }
}
