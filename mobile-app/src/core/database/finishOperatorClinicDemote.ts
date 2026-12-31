import { deleteClinicSqliteFiles } from "./deleteClinicSqliteFiles";
import type { ActiveOperatorScope } from "./readActiveOperatorScope";
import { markClinicCold } from "./registry/markClinicCold";
import { confirmClinicSqliteArtifactsAbsent } from "./sqlcipher/confirmClinicSqliteArtifactsAbsent";
import type { OperatorClinicLifecycleLease } from "./withOperatorClinicLifecycleLock";
import {
  recordDemoteSkippedActive,
  recordDemoteSucceeded,
} from "./warmClinicMetrics";

type FinishDemoteContext = {
  closeOpenHandle: (
    storeKey: string,
    generation?: number,
    lease?: OperatorClinicLifecycleLease,
  ) => Promise<void>;
  readActiveStoreKey: () => string | null;
};

/** Closes a drained warm store and removes its files only while the session is live. */
export async function finishOperatorClinicDemote(
  context: FinishDemoteContext,
  captured: ActiveOperatorScope,
  targetKey: string,
  dbName: string,
  generation: number,
  lease: OperatorClinicLifecycleLease,
  liveScope: () => ActiveOperatorScope | null,
): Promise<"demoted" | "skipped_active" | "not_warm"> {
  if (context.readActiveStoreKey() === targetKey) {
    recordDemoteSkippedActive();
    return "skipped_active";
  }

  await context.closeOpenHandle(targetKey, generation, lease);
  if (!liveScope()) {
    return "not_warm";
  }
  if (context.readActiveStoreKey() === targetKey) {
    recordDemoteSkippedActive();
    return "skipped_active";
  }

  await deleteClinicSqliteFiles(dbName);
  if (!liveScope()) {
    return "not_warm";
  }
  if (!confirmClinicSqliteArtifactsAbsent(dbName)) {
    return "not_warm";
  }
  await markClinicCold(captured.customerId, captured.operatorId);
  recordDemoteSucceeded();
  return "demoted";
}
