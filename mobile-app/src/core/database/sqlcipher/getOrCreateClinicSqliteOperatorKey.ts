import * as Crypto from "expo-crypto";
import * as SecureStore from "expo-secure-store";

import { setItem } from "@/core/security";

import { bytesToClinicSqliteKeyHex } from "./bytesToClinicSqliteKeyHex";
import { clinicSqliteKeyStorageOptions } from "./clinicSqliteKeyStorageOptions";
import { clinicSqliteOperatorKeyName } from "./clinicSqliteOperatorKeyName";
import { readClinicSqliteOperatorKey } from "./readClinicSqliteOperatorKey";
import { readClinicSqliteOperatorKeyIndex } from "./readClinicSqliteOperatorKeyIndex";
import { withClinicSqliteKeyLock } from "./withClinicSqliteKeyLock";
import { writeClinicSqliteOperatorKeyIndex } from "./writeClinicSqliteOperatorKeyIndex";

/**
 * Creates a v2 operator key only when none exists.
 * Callers must not use this for an existing encrypted database.
 */
export async function getOrCreateClinicSqliteOperatorKey(
  customerId: string,
  operatorId: string,
): Promise<string> {
  return withClinicSqliteKeyLock(async () => {
    const existing = await readClinicSqliteOperatorKey(customerId, operatorId);
    if (existing) {
      return existing;
    }

    const hex = bytesToClinicSqliteKeyHex(await Crypto.getRandomBytesAsync(32));
    const name = clinicSqliteOperatorKeyName(customerId, operatorId);
    await setItem(name, hex, clinicSqliteKeyStorageOptions(SecureStore));
    const index = await readClinicSqliteOperatorKeyIndex();
    if (!index.includes(name)) {
      await writeClinicSqliteOperatorKeyIndex([...index, name]);
    }
    return hex;
  });
}
