import * as SecureStore from "expo-secure-store";

import { canCommitCredentialWrite } from "../session/canCommitCredentialWrite";
import { useAuthStore } from "../state/authStore";

import {
  AUTH_REFRESH_TOKEN_KEY,
  LEGACY_BIOMETRIC_KEY,
} from "./refreshTokenVault.constants";
import type { SecureStorageOptions } from "./secureStorage.types";
import { setItem } from "./setItem";

const DEVICE_ONLY_OPTIONS: SecureStorageOptions = {
  keychainAccessible: SecureStore.WHEN_UNLOCKED_THIS_DEVICE_ONLY,
};

async function deleteLegacyBiometricKey(): Promise<void> {
  try {
    await setItem(LEGACY_BIOMETRIC_KEY, null);
  } catch {
    // Already gone, or stored behind a prompt we must not trigger.
  }
}

export async function persistRefreshTokenSecurely(
  token: string,
  capturedEpoch?: number,
): Promise<boolean> {
  const state = useAuthStore.getState();
  const epoch = capturedEpoch ?? state.sessionEpoch;
  if (!canCommitCredentialWrite(state, epoch)) {
    return false;
  }

  state.setRefreshToken(token);
  state.setHasRefreshCredential(true);
  await setItem(AUTH_REFRESH_TOKEN_KEY, null);
  await setItem(AUTH_REFRESH_TOKEN_KEY, token, DEVICE_ONLY_OPTIONS);
  await deleteLegacyBiometricKey();
  return true;
}
