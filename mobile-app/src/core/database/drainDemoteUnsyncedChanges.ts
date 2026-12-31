import { hasUnsyncedChanges as watermelonHasUnsyncedChanges } from "@nozbe/watermelondb/sync";

import type { OpenClinicHandle } from "./openClinicHandle.types";
import type { ActiveOperatorScope } from "./readActiveOperatorScope";
import { sameOperatorScope } from "./sameOperatorScope";
import { recordDemoteBlockedUnsynced } from "./warmClinicMetrics";

type DrainContext = {
  openDatabases: Map<string, OpenClinicHandle>;
  drainBeforeDemote:
    | ((customerId: string, operatorId: string) => Promise<void>)
    | null;
};

/** Revalidates pending work before a warm operator store is demoted. */
export async function drainDemoteUnsyncedChanges(
  context: DrainContext,
  captured: ActiveOperatorScope,
  targetKey: string,
  liveScope: () => ActiveOperatorScope | null,
): Promise<"ready" | "blocked_unsynced" | "not_warm"> {
  const liveHandle = context.openDatabases.get(targetKey);
  if (!liveHandle || !sameOperatorScope(liveHandle.scope, captured)) {
    return "not_warm";
  }

  const unsynced = await watermelonHasUnsyncedChanges({
    database: liveHandle.database,
  });
  if (!liveScope()) {
    return "not_warm";
  }
  if (!unsynced) {
    return "ready";
  }

  const canDrain =
    Boolean(context.drainBeforeDemote) &&
    captured.customerId === liveHandle.scope.customerId &&
    captured.operatorId === liveHandle.scope.operatorId;
  if (canDrain && context.drainBeforeDemote) {
    try {
      await context.drainBeforeDemote(
        captured.customerId,
        captured.operatorId,
      );
    } catch {
      // fall through to re-check
    }
  }
  if (!liveScope()) {
    return "not_warm";
  }

  const stillHandle = context.openDatabases.get(targetKey);
  if (!stillHandle || !sameOperatorScope(stillHandle.scope, captured)) {
    return "not_warm";
  }
  const stillUnsynced = await watermelonHasUnsyncedChanges({
    database: stillHandle.database,
  });
  if (!liveScope()) {
    return "not_warm";
  }
  if (stillUnsynced) {
    recordDemoteBlockedUnsynced();
    return "blocked_unsynced";
  }
  return "ready";
}
