import * as SecureStore from "expo-secure-store";

import { setItem } from "@/core/security";

import { PENDING_OPERATOR_SQLITE_KEY_DELETES_KEY } from "./sqlcipher/clinicSqliteKeyStorage.constants";
import { clinicSqliteKeyStorageOptions } from "./sqlcipher/clinicSqliteKeyStorageOptions";
import type { PendingClinicSqliteKeyDelete } from "./readPendingClinicSqliteKeyDeletes";

export async function writePendingClinicSqliteKeyDeletes(
  entries: readonly PendingClinicSqliteKeyDelete[],
): Promise<void> {
  const options = clinicSqliteKeyStorageOptions(SecureStore);
  if (entries.length === 0) {
    await setItem(PENDING_OPERATOR_SQLITE_KEY_DELETES_KEY, null, options);
    return;
  }
  await setItem(
    PENDING_OPERATOR_SQLITE_KEY_DELETES_KEY,
    JSON.stringify(entries),
    options,
  );
}
