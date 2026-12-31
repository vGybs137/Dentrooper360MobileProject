import { getItem } from "@/core/security";

import { PENDING_SQLITE_DELETES_KEY } from "./clinicDbNames.constants";

export type PendingClinicSqliteFileDelete = {
  dbName: string;
  customerId: string | null;
  operatorId: string | null;
  incarnation: string | null;
};

export async function readPendingClinicSqliteDeletes(): Promise<
  PendingClinicSqliteFileDelete[]
> {
  const raw = await getItem(PENDING_SQLITE_DELETES_KEY);
  if (!raw) {
    return [];
  }
  try {
    const parsed: unknown = JSON.parse(raw);
    if (!Array.isArray(parsed)) {
      throw new Error("malformed");
    }
    return parsed.map((value) => {
      const entry = normalizePendingFileDelete(value);
      if (!entry) {
        throw new Error("malformed");
      }
      return entry;
    });
  } catch {
    throw new Error(
      "Stored pending clinic file deletions are malformed. Database files were left in place.",
    );
  }
}

function normalizePendingFileDelete(
  value: unknown,
): PendingClinicSqliteFileDelete | null {
  if (typeof value === "string" && value.trim()) {
    return {
      dbName: value.trim(),
      customerId: null,
      operatorId: null,
      incarnation: null,
    };
  }
  if (!value || typeof value !== "object") {
    return null;
  }
  const entry = value as PendingClinicSqliteFileDelete;
  if (typeof entry.dbName !== "string" || !entry.dbName.trim()) {
    return null;
  }
  return {
    dbName: entry.dbName.trim(),
    customerId:
      typeof entry.customerId === "string" ? entry.customerId : null,
    operatorId:
      typeof entry.operatorId === "string" ? entry.operatorId : null,
    incarnation:
      typeof entry.incarnation === "string" ? entry.incarnation : null,
  };
}
