import * as SecureStore from "expo-secure-store";

import { getItem } from "@/core/security";

import { clinicSqliteKeyStorageOptions } from "./clinicSqliteKeyStorageOptions";
import { clinicSqliteOperatorKeyName } from "./clinicSqliteOperatorKeyName";
import { isClinicSqliteKeyHex } from "./isClinicSqliteKeyHex";

/** Reads one operator-scoped SQLCipher key. Returns null when missing or malformed. */
export async function readClinicSqliteOperatorKey(
  customerId: string,
  operatorId: string,
): Promise<string | null> {
  const stored = await getItem(
    clinicSqliteOperatorKeyName(customerId, operatorId),
    clinicSqliteKeyStorageOptions(SecureStore),
  );
  if (!stored || !isClinicSqliteKeyHex(stored)) {
    return null;
  }

  return stored;
}
