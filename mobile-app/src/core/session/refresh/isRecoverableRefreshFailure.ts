import { AUTH_ERROR_CODES, hasApiErrorCode } from "@/core/api";

const RECOVERABLE_REFRESH_CODES: readonly string[] = [
  AUTH_ERROR_CODES.refreshTokenExpired,
  AUTH_ERROR_CODES.sessionExpired,
];

/** The device session expired without being revoked; registration recovery may restore it. */
export function isRecoverableRefreshFailure(error: unknown): boolean {
  return hasApiErrorCode(error, RECOVERABLE_REFRESH_CODES);
}
