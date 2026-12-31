import * as SecureStore from "expo-secure-store";

import { setItem } from "@/core/security";

import { clinicSqliteKeyStorageOptions } from "./clinicSqliteKeyStorageOptions";
import { clinicSqliteOperatorKeyName } from "./clinicSqliteOperatorKeyName";
import { deleteClinicSqliteEncryptionBinding } from "./deleteClinicSqliteEncryptionBinding";
import { readClinicSqliteOperatorKeyIndex } from "./readClinicSqliteOperatorKeyIndex";
import { withClinicSqliteKeyLock } from "./withClinicSqliteKeyLock";
import { writeClinicSqliteOperatorKeyIndex } from "./writeClinicSqliteOperatorKeyIndex";

/**
 * Destroys one operator key after its encrypted files are confirmed gone.
 * Logout and session expiry must not call this.
 */
export async function deleteClinicSqliteOperatorKey(
  customerId: string,
  operatorId: string,
): Promise<void> {
  await withClinicSqliteKeyLock(async () => {
    const name = clinicSqliteOperatorKeyName(customerId, operatorId);
    await setItem(name, null, clinicSqliteKeyStorageOptions(SecureStore));
    await deleteClinicSqliteEncryptionBinding(customerId, operatorId);
    const index = await readClinicSqliteOperatorKeyIndex();
    await writeClinicSqliteOperatorKeyIndex(
      index.filter((entry) => entry !== name),
    );
  });
}
