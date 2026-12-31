import * as SecureStore from "expo-secure-store";

import { setItem } from "@/core/security";

import { clinicSqliteEncryptionBindingName } from "./clinicSqliteEncryptionBindingName";
import { clinicSqliteKeyStorageOptions } from "./clinicSqliteKeyStorageOptions";

export async function deleteClinicSqliteEncryptionBinding(
  customerId: string,
  operatorId: string,
): Promise<void> {
  await setItem(
    clinicSqliteEncryptionBindingName(customerId, operatorId),
    null,
    clinicSqliteKeyStorageOptions(SecureStore),
  );
}
