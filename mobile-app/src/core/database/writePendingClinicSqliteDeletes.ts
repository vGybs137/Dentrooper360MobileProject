import { setItem } from "@/core/security";

import { PENDING_SQLITE_DELETES_KEY } from "./clinicDbNames.constants";
import type { PendingClinicSqliteFileDelete } from "./readPendingClinicSqliteDeletes";

export async function writePendingClinicSqliteDeletes(
  entries: readonly PendingClinicSqliteFileDelete[],
): Promise<void> {
  const unique: PendingClinicSqliteFileDelete[] = [];
  const seen = new Set<string>();
  for (const entry of entries) {
    const dbName = entry.dbName.trim();
    if (!dbName) {
      continue;
    }
    const key = `${entry.customerId ?? ""}|${entry.operatorId ?? ""}|${dbName}|${entry.incarnation ?? ""}`;
    if (seen.has(key)) {
      continue;
    }
    seen.add(key);
    unique.push({ ...entry, dbName });
  }
  if (unique.length === 0) {
    await setItem(PENDING_SQLITE_DELETES_KEY, null);
    return;
  }
  await setItem(PENDING_SQLITE_DELETES_KEY, JSON.stringify(unique));
}
