import {
  ACCESS_TOKEN_LIFETIME_MS,
  getAccessTokenExpiresAt,
  TOKEN_REFRESH_LEAD_MS,
} from "@/core/security";

export function getNextRefreshAt(): Date | null {
  const expiresAt = getAccessTokenExpiresAt();
  if (!expiresAt) {
    return new Date(
      Date.now() + ACCESS_TOKEN_LIFETIME_MS - TOKEN_REFRESH_LEAD_MS,
    );
  }

  return new Date(expiresAt.getTime() - TOKEN_REFRESH_LEAD_MS);
}
