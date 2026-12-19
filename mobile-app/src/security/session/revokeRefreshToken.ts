import { revokeRefreshToken } from "@/api/functions/auth";

/** Best-effort server revoke. Missing tokens are already success on the server. */
export async function revokeRefreshTokenBestEffort(
  token: string,
): Promise<void> {
  const trimmed = token.trim();
  if (!trimmed) {
    return;
  }

  try {
    await revokeRefreshToken(trimmed);
  } catch {
    // Local deletion still proceeds when the network call fails.
  }
}
