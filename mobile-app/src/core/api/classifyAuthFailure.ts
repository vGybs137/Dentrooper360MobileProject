import { AUTH_ERROR_CODES } from "./constants/authErrorCodes.constants";

export type AuthFailureAction =
  | "refresh_device_session"
  | "reject_provider_session"
  | "none";

const PROVIDER_REJECTION_CODES: readonly string[] = [
  AUTH_ERROR_CODES.providerSessionInvalid,
  AUTH_ERROR_CODES.providerSessionExpired,
  AUTH_ERROR_CODES.providerSessionRevoked,
  AUTH_ERROR_CODES.providerSessionMismatch,
  AUTH_ERROR_CODES.providerDeactivated,
];

const DEVICE_REFRESH_CODES: readonly string[] = [
  AUTH_ERROR_CODES.accessTokenExpired,
  AUTH_ERROR_CODES.sessionExpired,
];

/**
 * Maps a failed authenticated request to the only recovery it allows.
 * A device refresh runs for an expired access token or device session, or when
 * no access token was sent. A rejected provider session is never refreshed.
 * Every other failure (revoked, locked, invalid, forbidden, network) is returned as is.
 */
export function classifyAuthFailure(input: {
  status: number;
  codes: readonly string[];
  sentAccessToken: boolean;
  sentProviderSession: boolean;
}): AuthFailureAction {
  if (input.status !== 401 && input.status !== 403) {
    return "none";
  }

  if (input.codes.some((code) => PROVIDER_REJECTION_CODES.includes(code))) {
    return input.sentProviderSession ? "reject_provider_session" : "none";
  }

  if (input.status !== 401) {
    return "none";
  }

  if (input.codes.some((code) => DEVICE_REFRESH_CODES.includes(code))) {
    return "refresh_device_session";
  }

  const missingAccessToken =
    !input.sentAccessToken &&
    input.codes.includes(AUTH_ERROR_CODES.authenticationRequired);
  return missingAccessToken ? "refresh_device_session" : "none";
}
