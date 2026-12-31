import * as SecureStore from "expo-secure-store";

import { getItem } from "@/core/security";

import { clinicSqliteEncryptionBindingName } from "./clinicSqliteEncryptionBindingName";
import type { ClinicSqliteEncryptionBinding } from "./clinicSqliteEncryption.types";
import { clinicSqliteKeyStorageOptions } from "./clinicSqliteKeyStorageOptions";
import { isClinicSqliteEncryptionBinding } from "./isClinicSqliteEncryptionBinding";

/**
 * Reads persisted encryption-version metadata.
 * Missing records return null. Malformed records fail closed.
 */
export async function readClinicSqliteEncryptionBinding(
  customerId: string,
  operatorId: string,
): Promise<ClinicSqliteEncryptionBinding | null> {
  const stored = await getItem(
    clinicSqliteEncryptionBindingName(customerId, operatorId),
    clinicSqliteKeyStorageOptions(SecureStore),
  );
  if (!stored) {
    return null;
  }

  try {
    const parsed: unknown = JSON.parse(stored);
    if (!isClinicSqliteEncryptionBinding(parsed)) {
      throw new Error("malformed");
    }
    return parsed;
  } catch {
    throw new Error(
      "Stored clinic database encryption metadata is malformed. The file was left in place.",
    );
  }
}
