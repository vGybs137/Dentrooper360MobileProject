import * as SecureStore from "expo-secure-store";

import { getItem } from "@/core/security";

import { PENDING_OPERATOR_SQLITE_KEY_DELETES_KEY } from "./sqlcipher/clinicSqliteKeyStorage.constants";
import { clinicSqliteKeyStorageOptions } from "./sqlcipher/clinicSqliteKeyStorageOptions";

export type PendingClinicSqliteKeyDelete = {
  customerId: string;
  operatorId: string;
  dbName: string;
  incarnation: string;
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
      throw new Error("malformed");
    }
    const entries = parsed.map((value) => {
      const entry = normalizePendingDelete(value);
      if (!entry) {
        throw new Error("malformed");
      }
      return entry;
    });
    return entries;
  } catch {
    throw new Error(
      "Stored pending clinic key deletions are malformed. Key material was left in place.",
    );
  }
}

function normalizePendingDelete(
  value: unknown,
): PendingClinicSqliteKeyDelete | null {
  if (!value || typeof value !== "object") {
    return null;
  }
  const entry = value as PendingClinicSqliteKeyDelete;
  if (
    typeof entry.customerId !== "string" ||
    typeof entry.operatorId !== "string" ||
    typeof entry.dbName !== "string"
  ) {
    return null;
  }
  const incarnation =
    typeof entry.incarnation === "string" && entry.incarnation.trim()
      ? entry.incarnation.trim()
      : "unbound";
  return {
    customerId: entry.customerId,
    operatorId: entry.operatorId,
    dbName: entry.dbName,
    incarnation,
  };
}
