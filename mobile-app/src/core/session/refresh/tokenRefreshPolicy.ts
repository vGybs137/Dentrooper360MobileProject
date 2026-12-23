/**
 * When the access token is missing, a cached refresh token is due immediately.
 * A future expiry must not skip that refresh: the expiry is persisted, the
 * access token is not.
 */
export function isAccessTokenRefreshDue(input: {
  hasRefreshMaterial: boolean;
  hasAccessToken: boolean;
  hasCachedRefreshToken: boolean;
  expiresAtMs: number | null;
  now: number;
  leadMs: number;
}): boolean {
  if (!input.hasRefreshMaterial) {
    return false;
  }

  if (!input.hasAccessToken) {
    return input.hasCachedRefreshToken;
  }

  if (input.expiresAtMs == null) {
    return true;
  }

  return input.now >= input.expiresAtMs - input.leadMs;
}
