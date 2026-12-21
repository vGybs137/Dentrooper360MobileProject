import * as SecureStore from "expo-secure-store";

import { setItem } from "@/core/security";

import { CLINIC_SQLITE_KEY_STORAGE_KEY } from "./clinicSqliteKeyStorage.constants";
import { clinicSqliteKeyStorageOptions } from "./clinicSqliteKeyStorageOptions";

/** Full device wipe only. Removing one clinic leaves the key in place. */
export async function deleteClinicSqliteKey(): Promise<void> {
  await setItem(
    CLINIC_SQLITE_KEY_STORAGE_KEY,
    null,
    clinicSqliteKeyStorageOptions(SecureStore),
  );
}
