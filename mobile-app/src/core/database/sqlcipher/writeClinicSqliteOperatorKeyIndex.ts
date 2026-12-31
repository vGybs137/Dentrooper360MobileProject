import * as SecureStore from "expo-secure-store";

import { setItem } from "@/core/security";

import { CLINIC_SQLITE_OPERATOR_KEY_INDEX } from "./clinicSqliteKeyStorage.constants";
import { clinicSqliteKeyStorageOptions } from "./clinicSqliteKeyStorageOptions";

export async function writeClinicSqliteOperatorKeyIndex(
  names: readonly string[],
): Promise<void> {
  const unique = [...new Set(names.map((name) => name.trim()).filter(Boolean))];
  await setItem(
    CLINIC_SQLITE_OPERATOR_KEY_INDEX,
    unique.length === 0 ? null : JSON.stringify(unique),
    clinicSqliteKeyStorageOptions(SecureStore),
  );
}
