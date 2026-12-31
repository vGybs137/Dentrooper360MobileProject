import * as SecureStore from "expo-secure-store";

import { setItem } from "@/core/security";

import { loadClinicRegistry } from "../registry/loadClinicRegistry";
import { CLINIC_SQLITE_ENCRYPTION_BINDING_PREFIX } from "./clinicSqliteKeyStorage.constants";
import { clinicSqliteEncryptionBindingName } from "./clinicSqliteEncryptionBindingName";
import { clinicSqliteKeyStorageOptions } from "./clinicSqliteKeyStorageOptions";
import { clinicSqliteOperatorKeyName } from "./clinicSqliteOperatorKeyName";
import { deleteClinicSqliteKey } from "./deleteClinicSqliteKey";
import { readClinicSqliteOperatorKeyIndex } from "./readClinicSqliteOperatorKeyIndex";
import { withClinicSqliteKeyLock } from "./withClinicSqliteKeyLock";
import { writeClinicSqliteOperatorKeyIndex } from "./writeClinicSqliteOperatorKeyIndex";

async function registryOperatorKeyNames(): Promise<string[]> {
  const registry = await loadClinicRegistry();
  const names: string[] = [];
  for (const entry of Object.values(registry.clinics)) {
    if (!entry.customerId || !entry.operatorId) {
      continue;
    }
    try {
      names.push(
        clinicSqliteOperatorKeyName(entry.customerId, entry.operatorId),
      );
    } catch {
      // Ignore rows that cannot name a v2 key.
    }
  }
  return names;
}

/** Full device wipe only. Removes v2 operator keys and the legacy v1 device key. */
export async function deleteAllClinicSqliteOperatorKeys(): Promise<void> {
  await withClinicSqliteKeyLock(async () => {
    const names = [
      ...new Set([
        ...(await readClinicSqliteOperatorKeyIndex()),
        ...(await registryOperatorKeyNames()),
      ]),
    ];
    for (const name of names) {
      await setItem(name, null, clinicSqliteKeyStorageOptions(SecureStore));
      const bindingName = name.replace(
        "clinic.sqliteKey.v2.",
        `${CLINIC_SQLITE_ENCRYPTION_BINDING_PREFIX}.`,
      );
      await setItem(
        bindingName,
        null,
        clinicSqliteKeyStorageOptions(SecureStore),
      );
    }

    const registry = await loadClinicRegistry();
    for (const entry of Object.values(registry.clinics)) {
      if (!entry.customerId || !entry.operatorId) {
        continue;
      }
      try {
        await setItem(
          clinicSqliteEncryptionBindingName(entry.customerId, entry.operatorId),
          null,
          clinicSqliteKeyStorageOptions(SecureStore),
        );
      } catch {
        // Binding names that cannot be derived stay until a later wipe.
      }
    }

    await writeClinicSqliteOperatorKeyIndex([]);
  });
  await deleteClinicSqliteKey();
}
