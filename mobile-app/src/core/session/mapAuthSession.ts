import type { AuthSession } from "@/core/security";

import type { WireAuthSession } from "./authWire.types";
import { mapAuthUser } from "./mapAuthUser";

export function mapAuthSession(session: WireAuthSession): AuthSession {
  return {
    accessToken: session.access_token,
    refreshToken: session.refresh_token,
    expiresAt: new Date(session.expires_at),
    user: session.user ? mapAuthUser(session.user) : null,
  };
}
