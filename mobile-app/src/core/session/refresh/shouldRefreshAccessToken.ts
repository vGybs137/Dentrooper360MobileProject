import {
  getAccessTokenExpiresAt,
  TOKEN_REFRESH_LEAD_MS,
  useAuthStore,
} from "@/core/security";

import { isAccessTokenRefreshDue } from "./tokenRefreshPolicy";

export function shouldRefreshAccessToken(now = Date.now()): boolean {
  const { refreshToken, hasRefreshCredential, accessToken } =
    useAuthStore.getState();
  const expiresAt = getAccessTokenExpiresAt();

  return isAccessTokenRefreshDue({
    hasRefreshMaterial: Boolean(refreshToken || hasRefreshCredential),
    hasAccessToken: Boolean(accessToken),
    hasCachedRefreshToken: Boolean(refreshToken),
    expiresAtMs: expiresAt?.getTime() ?? null,
    now,
    leadMs: TOKEN_REFRESH_LEAD_MS,
  });
}
