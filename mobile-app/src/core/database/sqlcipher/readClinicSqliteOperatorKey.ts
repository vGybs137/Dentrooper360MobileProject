import * as SecureStore from "expo-secure-store";

import { getItem } from "@/core/security";

import { clinicSqliteKeyStorageOptions } from "./clinicSqliteKeyStorageOptions";
import { clinicSqliteOperatorKeyName } from "./clinicSqliteOperatorKeyName";
import { isClinicSqliteKeyHex } from "./isClinicSqliteKeyHex";

/**
 * Reads one operator-scoped SQLCipher key.
 * Missing keys return null. Malformed keys and storage failures throw.
 */
export async function readClinicSqliteOperatorKey(
  customerId: string,
  operatorId: string,
): Promise<string | null> {
  const stored = await getItem(
    clinicSqliteOperatorKeyName(customerId, operatorId),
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
