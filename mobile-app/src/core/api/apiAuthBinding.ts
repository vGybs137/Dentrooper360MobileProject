export type ApiRequestCredentials = {
  /** Device access JWT held in memory. */
  accessToken: string | null;
  /** Provider session for the active clinic. Sent only on requests that opt in. */
  providerSessionToken: string | null;
  /**
   * Identifies the registration, provider session and session generation the
   * credentials belong to. A retry is allowed only while this value is unchanged.
   */
  scopeKey: string;
};

export type ApiAuthPort = {
  /** Current credentials after the persisted session has hydrated. */
  getRequestCredentials: () => Promise<ApiRequestCredentials>;
  /**
   * Refreshes the device session a request was sent with, unless the access
   * token has already been replaced since `sentAccessToken`. Resolves true only
   * when that scope is still current afterwards. Rejects when the refresh fails.
   */
  refreshForScope: (
    scopeKey: string,
    sentAccessToken: string | null,
  ) => Promise<boolean>;
  /** The server rejected the provider session sent under this scope. */
  rejectProviderSession: (scopeKey: string, code: string) => Promise<void>;
};

let boundPort: ApiAuthPort | null = null;

/**
 * Credential access for the HTTP client. Bootstrap binds it before the first request,
 * so core/api never imports session or security state.
 */
export const apiAuthBinding = {
  bind(port: ApiAuthPort): void {
    boundPort = port;
  },
  require(): ApiAuthPort {
    if (!boundPort) {
      throw new Error("API authentication is not bound. Bootstrap must bind it before requests.");
    }
    return boundPort;
  },
};
