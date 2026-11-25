import type { AuthUser } from "../../types/auth/authUser";

/**
 * Device refresh and pairing responses have no provider.
 * Keep the provider saved at login for the same clinic, and drop it when the clinic changes.
 */
export function userForDeviceSession(
  incoming: AuthUser | null,
  current: AuthUser | null,
  customerChanged: boolean,
): AuthUser | null {
  if (incoming) {
    return incoming;
  }

  if (customerChanged) {
    return null;
  }

  return current;
}
