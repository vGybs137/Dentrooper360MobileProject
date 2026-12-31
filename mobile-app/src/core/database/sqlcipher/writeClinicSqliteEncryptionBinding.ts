import * as SecureStore from "expo-secure-store";

import { setItem } from "@/core/security";

import { clinicSqliteEncryptionBindingName } from "./clinicSqliteEncryptionBindingName";
import type { ClinicSqliteEncryptionBinding } from "./clinicSqliteEncryption.types";
import { clinicSqliteKeyStorageOptions } from "./clinicSqliteKeyStorageOptions";

export async function writeClinicSqliteEncryptionBinding(
  customerId: string,
  operatorId: string,
  binding: ClinicSqliteEncryptionBinding,
): Promise<void> {
  await setItem(
    clinicSqliteEncryptionBindingName(customerId, operatorId),
    JSON.stringify(binding),
    clinicSqliteKeyStorageOptions(SecureStore),
  );
}
