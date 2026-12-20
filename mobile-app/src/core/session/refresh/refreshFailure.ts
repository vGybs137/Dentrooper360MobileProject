import { ApiError } from "@/core/api/types";

/**
 * The server rejected the refresh token (invalid, expired, unpaired, or locked).
 * Timeouts are status 0. Server failures stay 5xx. Neither deletes the stored token.
 */
export function isTerminalRefreshFailure(error: unknown): boolean {
  return error instanceof ApiError && error.status === 401;
}
