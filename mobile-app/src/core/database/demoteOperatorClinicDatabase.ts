import { hasUnsyncedChanges as watermelonHasUnsyncedChanges } from "@nozbe/watermelondb/sync";

import { canonicalCustomerId, canonicalOperatorId } from "@/shared";

import { deleteClinicSqliteFiles } from "./deleteClinicSqliteFiles";
import { isLegacyClinicDbName } from "./isLegacyClinicDbName";
import type { OpenClinicHandle } from "./openClinicHandle.types";
import { operatorStoreKey } from "./operatorStoreKey";
import { readActiveOperatorScope } from "./readActiveOperatorScope";
import { lookupClinicRegistryEntry } from "./registry/lookupClinicRegistryEntry";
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
  openDatabases: Map<string, OpenClinicHandle>;
  drainBeforeDemote:
    | ((customerId: string, operatorId: string) => Promise<void>)
    | null;
  closeOpenHandle: (storeKey: string, generation?: number) => Promise<void>;
};

/**
 * Demotes a non-active warm operator store. Closed foreign-operator files are
 * left sealed so pending work is not opened under another session.
 */
export async function demoteOperatorClinicDatabase(
  context: DemoteContext,
  customerId: string,
  operatorId: string,
): Promise<DemoteClinicResult> {
  const scope = readActiveOperatorScope();
  const normalized = canonicalCustomerId(customerId);
  const targetOperatorId = canonicalOperatorId(operatorId);
  if (!normalized || !targetOperatorId) {
    return "not_warm";
  }
  if (!scope || scope.operatorId !== targetOperatorId) {
    return "not_warm";
  }

  const targetKey = operatorStoreKey(normalized, targetOperatorId);
  if (!targetKey) {
    return "not_warm";
  }
  if (context.activeStoreKey === targetKey) {
    recordDemoteSkippedActive();
    return "skipped_active";
  }

  const handle = context.openDatabases.get(targetKey);
  if (!handle) {
    return "not_warm";
  }
  if (
    handle.scope.customerId !== normalized ||
    handle.scope.operatorId !== targetOperatorId
  ) {
    return "not_warm";
  }

  await waitForClinicSyncIdle(normalized);

  const entry = await lookupClinicRegistryEntry(normalized, targetOperatorId);
  if (!entry?.isWarm) {
    return "not_warm";
  }
  if (isLegacyClinicDbName(entry.dbName) || !entry.dbName) {
    return "not_warm";
  }

  const unsynced = await watermelonHasUnsyncedChanges({
    database: handle.database,
  });
  if (unsynced) {
    const canDrain =
      Boolean(scope) &&
      scope?.customerId === normalized &&
      scope.operatorId === targetOperatorId &&
      context.drainBeforeDemote;
    if (canDrain && context.drainBeforeDemote) {
      try {
        await context.drainBeforeDemote(normalized, targetOperatorId);
      } catch {
        // fall through to re-check
      }
    }

    const stillUnsynced = await watermelonHasUnsyncedChanges({
      database: handle.database,
    });
    if (stillUnsynced) {
      recordDemoteBlockedUnsynced();
      return "blocked_unsynced";
    }
  }

  await context.closeOpenHandle(targetKey, handle.scope.generation);
  await deleteClinicSqliteFiles(entry.dbName);
  await markClinicCold(normalized, targetOperatorId);
  recordDemoteSucceeded();
  return "demoted";
}
