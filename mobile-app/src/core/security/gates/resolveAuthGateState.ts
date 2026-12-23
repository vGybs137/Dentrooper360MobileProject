import { canUnlockSession } from "./canUnlockSession";
import { isDevicePaired } from "./isDevicePaired";
import { isOfflineAccessGranted } from "./isOfflineAccessGranted";
import { isSessionAuthenticated } from "./isSessionAuthenticated";

export type AuthGateState =
  | "needs_pairing"
  | "needs_login"
  | "needs_unlock"
  | "authenticated";

export function resolveAuthGateState(): AuthGateState {
  if (!isDevicePaired()) {
    return "needs_pairing";
  }

  if (isSessionAuthenticated() || isOfflineAccessGranted()) {
    return "authenticated";
  }

  if (canUnlockSession()) {
    return "needs_unlock";
  }

  return "needs_login";
}
