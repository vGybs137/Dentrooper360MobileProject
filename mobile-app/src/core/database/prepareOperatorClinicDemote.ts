import { waitForClinicSyncIdle } from "./clinicSyncLock";
import type { OpenClinicHandle } from "./openClinicHandle.types";
import {
  readActiveOperatorScope,
  type ActiveOperatorScope,
} from "./readActiveOperatorScope";
import { readDemoteTargetHandle } from "./readDemoteTargetHandle";
import { readDemoteTargetIdentity } from "./readDemoteTargetIdentity";
import { readWarmOperatorClinicDbName } from "./readWarmOperatorClinicDbName";
import { sameOperatorScope } from "./sameOperatorScope";
import { recordDemoteSkippedActive } from "./warmClinicMetrics";

type PrepareContext = {
  openDatabases: Map<string, OpenClinicHandle>;
  readActiveStoreKey: () => string | null;
};

export type PreparedOperatorClinicDemote =
  | {
      status: "ready";
      captured: ActiveOperatorScope;
      customerId: string;
      operatorId: string;
      targetKey: string;
      dbName: string;
      generation: number;
    }
  | { status: "not_warm" | "skipped_active" };

function liveScope(
  captured: ActiveOperatorScope,
  customerId: string,
  operatorId: string,
): boolean {
  const live = readActiveOperatorScope();
  return Boolean(
    live &&
      sameOperatorScope(captured, live) &&
      captured.customerId === customerId &&
      captured.operatorId === operatorId,
  );
}

/** Resolves a demotion target after session, handle and registry checks. */
export async function prepareOperatorClinicDemote(
  context: PrepareContext,
  customerId: string,
  operatorId: string,
): Promise<PreparedOperatorClinicDemote> {
  const identity = readDemoteTargetIdentity(customerId, operatorId);
  if (!identity) return { status: "not_warm" };
  const { captured, targetKey } = identity;
  if (context.readActiveStoreKey() === targetKey) {
    recordDemoteSkippedActive();
    return { status: "skipped_active" };
  }

  if (
    !readDemoteTargetHandle(
      context.openDatabases,
      captured,
      targetKey,
      identity.customerId,
      identity.operatorId,
    )
  ) {
    return { status: "not_warm" };
  }

  await waitForClinicSyncIdle(identity.customerId);
  if (!liveScope(captured, identity.customerId, identity.operatorId)) {
    return { status: "not_warm" };
  }
  if (context.readActiveStoreKey() === targetKey) {
    recordDemoteSkippedActive();
    return { status: "skipped_active" };
  }

  const dbName = await readWarmOperatorClinicDbName(
    identity.customerId,
    identity.operatorId,
  );
  const liveHandle = readDemoteTargetHandle(
    context.openDatabases,
    captured,
    targetKey,
    identity.customerId,
    identity.operatorId,
  );
  if (
    !liveScope(captured, identity.customerId, identity.operatorId) ||
    !dbName ||
    !liveHandle
  ) {
    return { status: "not_warm" };
  }

  return {
    status: "ready",
    captured,
    customerId: identity.customerId,
    operatorId: identity.operatorId,
    targetKey,
    dbName,
    generation: liveHandle.scope.generation,
  };
}
