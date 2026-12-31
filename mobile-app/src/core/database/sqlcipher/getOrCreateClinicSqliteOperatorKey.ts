import * as Crypto from "expo-crypto";
import * as SecureStore from "expo-secure-store";

import { setItem } from "@/core/security";

import { bytesToClinicSqliteKeyHex } from "./bytesToClinicSqliteKeyHex";
import { clinicSqliteKeyStorageOptions } from "./clinicSqliteKeyStorageOptions";
import { clinicSqliteOperatorKeyName } from "./clinicSqliteOperatorKeyName";
import { readClinicSqliteOperatorKey } from "./readClinicSqliteOperatorKey";
import { repairClinicSqliteOperatorKeyIndex } from "./repairClinicSqliteOperatorKeyIndex";
import { withClinicSqliteKeyLock } from "./withClinicSqliteKeyLock";

/**
 * Creates a v2 operator key only when none exists.
 * Callers must not use this for an existing encrypted database.
 * The index is registered before the key so a crash cannot hide key material.
 */
export async function getOrCreateClinicSqliteOperatorKey(
  customerId: string,
  operatorId: string,
): Promise<string> {
  return withClinicSqliteKeyLock(async () => {
    const name = clinicSqliteOperatorKeyName(customerId, operatorId);
    const existing = await readClinicSqliteOperatorKey(customerId, operatorId);
    if (existing) {
      await repairClinicSqliteOperatorKeyIndex(name);
      return existing;
    }

    await repairClinicSqliteOperatorKeyIndex(name);
    const hex = bytesToClinicSqliteKeyHex(await Crypto.getRandomBytesAsync(32));
    await setItem(name, hex, clinicSqliteKeyStorageOptions(SecureStore));
    return hex;
  });
}
