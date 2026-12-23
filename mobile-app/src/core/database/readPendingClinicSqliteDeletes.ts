import { getItem } from "@/core/security";

import { PENDING_SQLITE_DELETES_KEY } from "./clinicDbNames.constants";

export async function readPendingClinicSqliteDeletes(): Promise<string[]> {
  const raw = await getItem(PENDING_SQLITE_DELETES_KEY);
  if (!raw) {
    return [];
  }
  try {
    const parsed: unknown = JSON.parse(raw);
    if (!Array.isArray(parsed)) {
      return [];
    }
    return parsed.filter(
      (value): value is string =>
        typeof value === "string" && value.trim().length > 0,
    );
  } catch {
    return [];
  }
}
