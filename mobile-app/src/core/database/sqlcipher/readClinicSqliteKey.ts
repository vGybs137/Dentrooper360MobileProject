import * as SecureStore from "expo-secure-store";

import { getItem } from "@/core/security";

import { CLINIC_SQLITE_KEY_STORAGE_KEY } from "./clinicSqliteKeyStorage.constants";
import { clinicSqliteKeyStorageOptions } from "./clinicSqliteKeyStorageOptions";
import { isClinicSqliteKeyHex } from "./isClinicSqliteKeyHex";

export async function readClinicSqliteKey(): Promise<string | null> {
  const stored = await getItem(
    CLINIC_SQLITE_KEY_STORAGE_KEY,
    clinicSqliteKeyStorageOptions(SecureStore),
  );
  if (!stored || !isClinicSqliteKeyHex(stored)) {
    return null;
  }

  return stored;
}
