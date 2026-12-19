import { sameCustomerId } from "@/helpers/auth/customerId";

export type UnauthorizedRetryConfig = {
  skipAuth?: boolean;
  _retry?: boolean;
};

export type UnauthorizedRetrySession = {
  capturedSessionEpoch?: number;
  capturedCustomerId?: string | null;
  liveSessionEpoch: number;
  liveCustomerId: string | null;
};

export type UnauthorizedRetryTokens = {
  capturedAccessToken?: string | null;
  liveAccessToken: string | null | undefined;
  sessionUnchanged: boolean;
};

export function shouldRetryUnauthorizedRequest(
  config: UnauthorizedRetryConfig | undefined,
  status: number,
): boolean {
  return Boolean(config && !config.skipAuth && !config._retry && status === 401);
}

/**
 * A 401 retry may continue only on the same session generation and clinic
 * that issued the original request.
 */
export function canRetryUnauthorizedSession(
  session: UnauthorizedRetrySession,
): boolean {
  if (
    session.capturedSessionEpoch === undefined ||
    session.capturedSessionEpoch !== session.liveSessionEpoch
  ) {
    return false;
  }

  if (!session.capturedCustomerId && !session.liveCustomerId) {
    return true;
  }

  return sameCustomerId(session.capturedCustomerId, session.liveCustomerId);
}

/**
 * After a successful same-session refresh, retry with the live access token.
 * A clinic or session change must not attach the new clinic token.
 */
export function accessTokenForUnauthorizedRetry(
  tokens: UnauthorizedRetryTokens,
): string | null {
  if (!tokens.sessionUnchanged) {
    return null;
  }

  return tokens.liveAccessToken ?? null;
}
