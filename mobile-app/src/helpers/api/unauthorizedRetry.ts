export type UnauthorizedRetryConfig = {
  skipAuth?: boolean;
  _retry?: boolean;
};

export type UnauthorizedRetryTokens = {
  capturedAccessToken?: string | null;
  liveAccessToken: string | null | undefined;
};

/**
 * Current 401 retry gate. Credential requests that omit skipAuth, including
 * login, still enter this path.
 */
export function shouldRetryUnauthorizedRequest(
  config: UnauthorizedRetryConfig | undefined,
  status: number,
): boolean {
  return Boolean(config && !config.skipAuth && !config._retry && status === 401);
}

/**
 * Current retry rebinds Authorization from the live session after refresh.
 * Captured request tokens are ignored, so a clinic switch during recycle can
 * attach a different clinic token.
 */
export function accessTokenForUnauthorizedRetry(
  tokens: UnauthorizedRetryTokens,
): string | null {
  return tokens.liveAccessToken ?? null;
}
