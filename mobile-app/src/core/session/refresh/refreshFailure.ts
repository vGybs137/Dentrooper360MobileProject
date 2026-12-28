import { AUTH_ERROR_CODES, hasApiErrorCode } from "@/core/api";

const TERMINAL_REFRESH_CODES: readonly string[] = [
  AUTH_ERROR_CODES.invalidRefreshToken,
  AUTH_ERROR_CODES.refreshTokenExpired,
  AUTH_ERROR_CODES.refreshTokenReuseDetected,
  AUTH_ERROR_CODES.sessionExpired,
  AUTH_ERROR_CODES.sessionRevoked,
  AUTH_ERROR_CODES.deviceNotPaired,
  AUTH_ERROR_CODES.deviceSessionMismatch,
  AUTH_ERROR_CODES.invalidRecoveryCredential,
  AUTH_ERROR_CODES.recoveryCredentialExpired,
  AUTH_ERROR_CODES.recoveryCredentialRevoked,
  AUTH_ERROR_CODES.recoveryCredentialReuseDetected,
];

/**
 * The server permanently rejected the device credential (revoked, reused,
 * unpaired, or expired with no successful registration recovery). Only these
 * codes delete the stored refresh token. Timeouts (status 0), 5xx, `DEVICE_LOCKED`
 * and responses without a recognised code are transient and keep it.
 */
export function isTerminalRefreshFailure(error: unknown): boolean {
  return hasApiErrorCode(error, TERMINAL_REFRESH_CODES);
}
