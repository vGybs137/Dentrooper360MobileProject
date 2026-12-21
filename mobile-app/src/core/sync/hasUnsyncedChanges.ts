import { hasUnsyncedChanges as watermelonHasUnsyncedChanges } from "@nozbe/watermelondb/sync";

import { clinicDatabaseManager } from "@/core/database";

export async function hasUnsyncedChanges(
  customerId?: string | null,
): Promise<boolean> {
  if (customerId) {
    return clinicDatabaseManager.hasUnsyncedChanges(customerId);
  }

  const active = clinicDatabaseManager.tryGetActive();
  if (!active) {
    return false;
  }

  return watermelonHasUnsyncedChanges({ database: active });
}
