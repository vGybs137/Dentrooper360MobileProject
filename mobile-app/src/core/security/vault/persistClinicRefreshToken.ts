import * as SecureStore from "expo-secure-store";

import { canonicalCustomerId } from "@/shared";

import { canCommitCredentialWrite } from "../session/canCommitCredentialWrite";
import { useAuthStore } from "../state/authStore";

import { CLINIC_REFRESH_PREFIX } from "./refreshTokenVault.constants";
import type { SecureStorageOptions } from "./secureStorage.types";
import { setItem } from "./setItem";

const DEVICE_ONLY_OPTIONS: SecureStorageOptions = {
  keychainAccessible: SecureStore.WHEN_UNLOCKED_THIS_DEVICE_ONLY,
};

export async function persistClinicRefreshToken(
  customerId: string,
  token: string,
  capturedEpoch?: number,
): Promise<boolean> {
  const state = useAuthStore.getState();
  const epoch = capturedEpoch ?? state.sessionEpoch;
  if (!canCommitCredentialWrite(state, epoch)) {
    return false;
  }

  const id = canonicalCustomerId(customerId);
  if (!id || !token.trim()) {
    return true;
  }
  const key = `${CLINIC_REFRESH_PREFIX}${id}`;
  await setItem(key, null);
  await setItem(key, token, DEVICE_ONLY_OPTIONS);
  return true;
}
