import { hasUnsyncedChanges as watermelonHasUnsyncedChanges } from "@nozbe/watermelondb/sync";

import { canonicalCustomerId, canonicalOperatorId } from "@/shared";

import { assertOperatorClinicDbName } from "./assertOperatorClinicDbName";
import { waitForClinicSyncIdle } from "./clinicSyncLock";
import { deleteClinicSqliteFiles } from "./deleteClinicSqliteFiles";
import type { OpenClinicHandle } from "./openClinicHandle.types";
import { operatorStoreKey } from "./operatorStoreKey";
import {
  readActiveOperatorScope,
  type ActiveOperatorScope,
} from "./readActiveOperatorScope";
import { lookupClinicRegistryEntry } from "./registry/lookupClinicRegistryEntry";
import { markClinicCold } from "./registry/markClinicCold";
import { sameOperatorScope } from "./sameOperatorScope";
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
  readActiveStoreKey: () => string | null;
};

function liveDemoteScope(
  captured: ActiveOperatorScope,
  customerId: string,
  operatorId: string,
): ActiveOperatorScope | null {
  const live = readActiveOperatorScope();
  if (
    !sameOperatorScope(captured, live) ||
    captured.customerId !== customerId ||
    captured.operatorId !== operatorId
  ) {
    return null;
  }
  return live;
}

/**
 * Demotes a non-active warm operator store. Closed foreign-operator files are
 * left sealed so pending work is not opened under another session.
 */
export async function demoteOperatorClinicDatabase(
  context: DemoteContext,
  customerId: string,
  operatorId: string,
): Promise<DemoteClinicResult> {
  const captured = readActiveOperatorScope();
  const normalized = canonicalCustomerId(customerId);
  const targetOperatorId = canonicalOperatorId(operatorId);
  if (!normalized || !targetOperatorId || !captured) {
    return "not_warm";
  }
  if (captured.operatorId !== targetOperatorId) {
    return "not_warm";
  }

  const targetKey = operatorStoreKey(normalized, targetOperatorId);
  if (!targetKey) {
    return "not_warm";
  }
  if (context.readActiveStoreKey() === targetKey) {
    recordDemoteSkippedActive();
    return "skipped_active";
  }

  const handle = context.openDatabases.get(targetKey);
  if (!handle) {
    return "not_warm";
  }
  if (
    handle.scope.customerId !== normalized ||
    handle.scope.operatorId !== targetOperatorId ||
    !sameOperatorScope(handle.scope, captured)
  ) {
    return "not_warm";
  }

  await waitForClinicSyncIdle(normalized);
  if (!liveDemoteScope(captured, normalized, targetOperatorId)) {
    return "not_warm";
  }
  if (context.readActiveStoreKey() === targetKey) {
    recordDemoteSkippedActive();
    return "skipped_active";
  }

  const entry = await lookupClinicRegistryEntry(normalized, targetOperatorId);
  if (!liveDemoteScope(captured, normalized, targetOperatorId)) {
    return "not_warm";
  }
  if (!entry?.isWarm) {
    return "not_warm";
  }
  const dbName = assertOperatorClinicDbName(
    normalized,
    targetOperatorId,
    entry.dbName,
  );

  const liveHandle = context.openDatabases.get(targetKey);
  if (!liveHandle || !sameOperatorScope(liveHandle.scope, captured)) {
    return "not_warm";
  }

  const unsynced = await watermelonHasUnsyncedChanges({
    database: liveHandle.database,
  });
  if (!liveDemoteScope(captured, normalized, targetOperatorId)) {
    return "not_warm";
  }
  if (unsynced) {
    const canDrain =
      Boolean(context.drainBeforeDemote) &&
      captured.customerId === normalized &&
      captured.operatorId === targetOperatorId;
    if (canDrain && context.drainBeforeDemote) {
      try {
        await context.drainBeforeDemote(normalized, targetOperatorId);
      } catch {
        // fall through to re-check
      }
    }
    if (!liveDemoteScope(captured, normalized, targetOperatorId)) {
      return "not_warm";
    }

    const stillHandle = context.openDatabases.get(targetKey);
    if (!stillHandle || !sameOperatorScope(stillHandle.scope, captured)) {
      return "not_warm";
    }
    const stillUnsynced = await watermelonHasUnsyncedChanges({
      database: stillHandle.database,
    });
    if (!liveDemoteScope(captured, normalized, targetOperatorId)) {
      return "not_warm";
    }
    if (stillUnsynced) {
      recordDemoteBlockedUnsynced();
      return "blocked_unsynced";
    }
  }

  if (context.readActiveStoreKey() === targetKey) {
    recordDemoteSkippedActive();
    return "skipped_active";
  }

  await context.closeOpenHandle(targetKey, liveHandle.scope.generation);
  if (!liveDemoteScope(captured, normalized, targetOperatorId)) {
    return "not_warm";
  }
  if (context.readActiveStoreKey() === targetKey) {
    recordDemoteSkippedActive();
    return "skipped_active";
  }

  await deleteClinicSqliteFiles(dbName);
  if (!liveDemoteScope(captured, normalized, targetOperatorId)) {
    return "not_warm";
  }
  await markClinicCold(normalized, targetOperatorId);
  recordDemoteSucceeded();
  return "demoted";
}
