import * as Crypto from "expo-crypto";
import * as SecureStore from "expo-secure-store";

import { setItem } from "@/core/security";

import { bytesToClinicSqliteKeyHex } from "./bytesToClinicSqliteKeyHex";
import { CLINIC_SQLITE_KEY_STORAGE_KEY } from "./clinicSqliteKeyStorage.constants";
import { clinicSqliteKeyStorageOptions } from "./clinicSqliteKeyStorageOptions";
import { readClinicSqliteKey } from "./readClinicSqliteKey";
import { withClinicSqliteKeyLock } from "./withClinicSqliteKeyLock";

/**
 * Legacy device-wide key. New operator databases must not create this key.
 * Existing P1-05 files may still open with it when encryption metadata records v1.
 */
export async function getOrCreateClinicSqliteKey(): Promise<string> {
  return withClinicSqliteKeyLock(async () => {
    const existing = await readClinicSqliteKey();
    if (existing) {
      return existing;
    }

    const hex = bytesToClinicSqliteKeyHex(
      await Crypto.getRandomBytesAsync(32),
    );
    await setItem(
      CLINIC_SQLITE_KEY_STORAGE_KEY,
      hex,
      clinicSqliteKeyStorageOptions(SecureStore),
    );
    return hex;
  });
}
