import type { Database } from "@nozbe/watermelondb";
import { hasUnsyncedChanges as watermelonHasUnsyncedChanges } from "@nozbe/watermelondb/sync";

import { useAuthStore } from "@/core/security";
import { canonicalCustomerId } from "@/shared";

import { deleteClinicSqliteFiles } from "./deleteClinicSqliteFiles";
import { isLegacyClinicDbName } from "./isLegacyClinicDbName";
import { operatorStoreKey } from "./operatorStoreKey";
import { readActiveOperatorScope } from "./readActiveOperatorScope";
import { getOrCreateClinicRegistryEntry } from "./registry/getOrCreateClinicRegistryEntry";
import { markClinicCold } from "./registry/markClinicCold";
import { waitForClinicSyncIdle } from "./clinicSyncLock";
import {
  recordDemoteBlockedUnsynced,
  recordDemoteSkippedActive,
  recordDemoteSucceeded,
} from "./warmClinicMetrics";

export type DemoteClinicResult =
  | "demoted"
  | "blocked_unsynced"
  | "skipped_active"
  | "not_warm";

type DemoteContext = {
  activeStoreKey: string | null;
  openDatabases: Map<string, Database>;
  drainBeforeDemote: ((customerId: string) => Promise<void>) | null;
  closeOpenHandle: (storeKey: string) => Promise<void>;
};

/**
 * Demotes a non-active warm operator store. Closed foreign-operator files are
 * left sealed so pending work is not opened under another session.
 */
export async function demoteOperatorClinicDatabase(
  context: DemoteContext,
  customerId: string,
  operatorId?: string | null,
): Promise<DemoteClinicResult> {
  const scope = readActiveOperatorScope();
  const normalized = canonicalCustomerId(customerId);
  if (!normalized || !scope) {
    return "not_warm";
  }

  const targetOperatorId = operatorId ?? scope.operatorId;
  const targetKey = operatorStoreKey(normalized, targetOperatorId);
  if (!targetKey) {
    return "not_warm";
  }
  if (context.activeStoreKey === targetKey) {
    recordDemoteSkippedActive();
    return "skipped_active";
  }

  if (targetKey !== scope.storeKey && !context.openDatabases.has(targetKey)) {
    return "not_warm";
  }

  await waitForClinicSyncIdle(normalized);

  const entry = await getOrCreateClinicRegistryEntry(
    normalized,
    targetOperatorId,
  );
  if (!entry.isWarm) {
    return "not_warm";
  }
  if (isLegacyClinicDbName(entry.dbName) || !entry.dbName) {
    return "not_warm";
  }

  const database = context.openDatabases.get(targetKey);
  if (!database) {
    return "not_warm";
  }

  const unsynced = await watermelonHasUnsyncedChanges({ database });
  if (unsynced) {
    const sessionCustomerId = canonicalCustomerId(
      useAuthStore.getState().customerId,
    );
    if (sessionCustomerId === normalized && context.drainBeforeDemote) {
      try {
        await context.drainBeforeDemote(normalized);
      } catch {
        // fall through to re-check
      }
    }

    const stillUnsynced = await watermelonHasUnsyncedChanges({ database });
    if (stillUnsynced) {
      recordDemoteBlockedUnsynced();
      return "blocked_unsynced";
    }
  }

  await context.closeOpenHandle(targetKey);
  await deleteClinicSqliteFiles(entry.dbName);
  await markClinicCold(normalized, entry.operatorId);
  recordDemoteSucceeded();
  return "demoted";
}
