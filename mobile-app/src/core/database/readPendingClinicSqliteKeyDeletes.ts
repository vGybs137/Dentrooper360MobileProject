import * as SecureStore from "expo-secure-store";

import { getItem } from "@/core/security";

import { PENDING_OPERATOR_SQLITE_KEY_DELETES_KEY } from "./sqlcipher/clinicSqliteKeyStorage.constants";
import { clinicSqliteKeyStorageOptions } from "./sqlcipher/clinicSqliteKeyStorageOptions";

export type PendingClinicSqliteKeyDelete = {
  customerId: string;
  operatorId: string;
  dbName: string;
};

export async function readPendingClinicSqliteKeyDeletes(): Promise<
  PendingClinicSqliteKeyDelete[]
> {
  const raw = await getItem(
    PENDING_OPERATOR_SQLITE_KEY_DELETES_KEY,
    clinicSqliteKeyStorageOptions(SecureStore),
  );
  if (!raw) {
    return [];
  }

  try {
    const parsed: unknown = JSON.parse(raw);
    if (!Array.isArray(parsed)) {
      return [];
    }
    return parsed.filter(isPendingDelete);
  } catch {
    return [];
  }
}

function isPendingDelete(
  value: unknown,
): value is PendingClinicSqliteKeyDelete {
  if (!value || typeof value !== "object") {
    return false;
  }
  const entry = value as PendingClinicSqliteKeyDelete;
  return (
    typeof entry.customerId === "string" &&
    typeof entry.operatorId === "string" &&
    typeof entry.dbName === "string"
  );
}
