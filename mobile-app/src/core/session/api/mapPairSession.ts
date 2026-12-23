import type { AuthSession } from "@/core/security";

import type { WirePairResponse } from "./wirePairResponse.types";

/** Device JWT from pairing. The provider is stored later, by login. */
export function mapPairSession(response: WirePairResponse): AuthSession {
  return {
    accessToken: response.access_token,
    refreshToken: response.refresh_token,
    expiresAt: new Date(response.expires_at),
    user: null,
  };
}
