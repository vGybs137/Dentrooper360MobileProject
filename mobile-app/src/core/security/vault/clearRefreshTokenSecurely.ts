import { useAuthStore } from "../state/authStore";

import {
  AUTH_REFRESH_TOKEN_KEY,
  LEGACY_BIOMETRIC_KEY,
} from "./refreshTokenVault.constants";
import { setItem } from "./setItem";

async function deleteLegacyBiometricKey(): Promise<void> {
  try {
    await setItem(LEGACY_BIOMETRIC_KEY, null);
  } catch {
    // Already gone, or stored behind a prompt we must not trigger.
  }
}

export async function clearRefreshTokenSecurely(): Promise<void> {
  await setItem(AUTH_REFRESH_TOKEN_KEY, null);
  await deleteLegacyBiometricKey();
  useAuthStore.getState().setRefreshToken(null);
  useAuthStore.getState().setHasRefreshCredential(false);
}
