import { canonicalCustomerId, canonicalOperatorId } from "@/shared";

import { drainDemoteUnsyncedChanges } from "./drainDemoteUnsyncedChanges";
import { finishOperatorClinicDemote } from "./finishOperatorClinicDemote";
import type { OpenClinicHandle } from "./openClinicHandle.types";
import { operatorStoreKey } from "./operatorStoreKey";
import { prepareOperatorClinicDemote } from "./prepareOperatorClinicDemote";
import {
  readActiveOperatorScope,
  type ActiveOperatorScope,
} from "./readActiveOperatorScope";
import { sameOperatorScope } from "./sameOperatorScope";
import {
  withOperatorClinicLifecycleLock,
  type OperatorClinicLifecycleLease,
} from "./withOperatorClinicLifecycleLock";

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
  closeOpenHandle: (
    storeKey: string,
    generation?: number,
    lease?: OperatorClinicLifecycleLease,
  ) => Promise<void>;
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

async function demoteOperatorClinicDatabaseUnlocked(
  context: DemoteContext,
  customerId: string,
  operatorId: string,
  lease: OperatorClinicLifecycleLease,
): Promise<DemoteClinicResult> {
  const prepared = await prepareOperatorClinicDemote(
    context,
    customerId,
    operatorId,
  );
  if (prepared.status !== "ready") {
    return prepared.status;
  }

  const drain = await drainDemoteUnsyncedChanges(
    context,
    prepared.captured,
    prepared.targetKey,
    () =>
      liveDemoteScope(
        prepared.captured,
        prepared.customerId,
        prepared.operatorId,
      ),
  );
  if (drain !== "ready") {
    return drain;
  }

  return finishOperatorClinicDemote(
    context,
    prepared.captured,
    prepared.targetKey,
    prepared.dbName,
    prepared.generation,
    lease,
    () =>
      liveDemoteScope(
        prepared.captured,
        prepared.customerId,
        prepared.operatorId,
      ),
  );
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
  const normalized = canonicalCustomerId(customerId);
  const targetOperatorId = canonicalOperatorId(operatorId);
  const targetKey =
    normalized && targetOperatorId
      ? operatorStoreKey(normalized, targetOperatorId)
      : null;
  if (!targetKey) {
    return "not_warm";
  }

  return withOperatorClinicLifecycleLock(targetKey, (lease) =>
    demoteOperatorClinicDatabaseUnlocked(
      context,
      customerId,
      operatorId,
      lease,
    ),
  );
}
