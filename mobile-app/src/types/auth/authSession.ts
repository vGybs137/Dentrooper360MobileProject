import type { AuthUser } from "./authUser";

export type AuthSession = {
  accessToken: string;
  refreshToken: string;
  expiresAt: Date;
  /** Present after password login. Pairing and refresh carry the device session only. */
  user: AuthUser | null;
};
