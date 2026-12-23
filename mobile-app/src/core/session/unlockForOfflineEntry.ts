import {
  authenticateDeviceOwner,
  canOfferBiometricLock,
  markAppUnlocked,
} from "@/core/security";

import { sessionMessagesBinding } from "./sessionMessagesBinding";

export type OfflineUnlockStatus = "unlocked" | "cancelled" | "unavailable";

/**
 * Fingerprint / Face ID gate for offline entry. Does not call the network.
 * Success marks the app unlocked. Cancelling leaves the refresh token in place.
 */
export async function unlockForOfflineEntry(): Promise<OfflineUnlockStatus> {
  if (!(await canOfferBiometricLock())) {
    return "unavailable";
  }

  const unlocked = await authenticateDeviceOwner(
    sessionMessagesBinding.get().biometricPrompt(),
  );
  if (!unlocked) {
    return "cancelled";
  }

  markAppUnlocked();
  return "unlocked";
}
