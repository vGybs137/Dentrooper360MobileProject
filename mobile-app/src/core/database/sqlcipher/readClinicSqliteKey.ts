import * as SecureStore from "expo-secure-store";

import { getItem } from "@/core/security";

import { CLINIC_SQLITE_KEY_STORAGE_KEY } from "./clinicSqliteKeyStorage.constants";
import { clinicSqliteKeyStorageOptions } from "./clinicSqliteKeyStorageOptions";
import { isClinicSqliteKeyHex } from "./isClinicSqliteKeyHex";

/**
 * Reads the legacy device-wide SQLCipher key.
 * Missing keys return null. Malformed keys and storage failures throw.
 */
export async function readClinicSqliteKey(): Promise<string | null> {
  const stored = await getItem(
    CLINIC_SQLITE_KEY_STORAGE_KEY,
    clinicSqliteKeyStorageOptions(SecureStore),
  );
  if (!stored) {
    return null;
  }
  if (!isClinicSqliteKeyHex(stored)) {
    throw new Error(
      "Stored clinic database key is malformed. The file was left in place.",
    );
  }

  return stored;
}
