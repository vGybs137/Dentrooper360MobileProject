import type { ProviderSession } from "../types";

/**
 * Local check against the absolute expiry only. The inactivity expiry is extended
 * by the server on every validated request, so the stored copy may be stale; the
 * server remains the authority and rejects an inactive session when it is used.
 */
export function isProviderSessionExpired(
  session: ProviderSession,
  nowMs: number,
): boolean {
  if (!session.absoluteExpiresAt) {
    return false;
  }

  const absoluteMs = Date.parse(session.absoluteExpiresAt);
  return Number.isFinite(absoluteMs) && absoluteMs <= nowMs;
}
