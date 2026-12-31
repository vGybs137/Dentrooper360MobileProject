import * as SecureStore from "expo-secure-store";

import { setItem } from "@/core/security";

import { clinicSqliteKeyStorageOptions } from "./clinicSqliteKeyStorageOptions";
import { deleteClinicSqliteKey } from "./deleteClinicSqliteKey";
import { readClinicSqliteOperatorKeyIndex } from "./readClinicSqliteOperatorKeyIndex";
import { withClinicSqliteKeyLock } from "./withClinicSqliteKeyLock";
import { writeClinicSqliteOperatorKeyIndex } from "./writeClinicSqliteOperatorKeyIndex";

/** Full device wipe only. Removes v2 operator keys and the legacy v1 device key. */
export async function deleteAllClinicSqliteOperatorKeys(): Promise<void> {
  await withClinicSqliteKeyLock(async () => {
    const index = await readClinicSqliteOperatorKeyIndex();
    for (const name of index) {
      await setItem(name, null, clinicSqliteKeyStorageOptions(SecureStore));
    }
    await writeClinicSqliteOperatorKeyIndex([]);
  });
  await deleteClinicSqliteKey();
}
