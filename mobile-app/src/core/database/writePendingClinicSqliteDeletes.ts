import { setItem } from "@/core/security";

import { PENDING_SQLITE_DELETES_KEY } from "./clinicDbNames.constants";

export async function writePendingClinicSqliteDeletes(
  dbNames: string[],
): Promise<void> {
  const unique = [
    ...new Set(dbNames.map((name) => name.trim()).filter(Boolean)),
  ];
  if (unique.length === 0) {
    await setItem(PENDING_SQLITE_DELETES_KEY, null);
    return;
  }
  await setItem(PENDING_SQLITE_DELETES_KEY, JSON.stringify(unique));
}
