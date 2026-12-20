export type ApiAuthPort = {
  /** Current access token after the persisted session has hydrated. */
  getAccessToken: () => Promise<string | null>;
  /** Rotates the session after a 401. Rejects when the refresh fails. */
  refreshTokens: () => Promise<void>;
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
