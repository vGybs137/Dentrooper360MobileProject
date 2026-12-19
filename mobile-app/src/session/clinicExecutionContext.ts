import type { Database } from "@nozbe/watermelondb";

import { clinicDatabaseManager } from "@/database/ClinicDatabaseManager";
import { sameCustomerId } from "@/helpers/auth/customerId";
import { useAuthStore } from "@/stores";
import { ClinicContextChangedError } from "@/types/errors";

import { clinicExecutionContextMatches } from "./clinicExecutionContextMatch";

export type ClinicExecutionContext = {
  readonly customerId: string;
  readonly userId: string;
  readonly providerId: string;
  readonly database: Database;
  readonly sessionEpoch: number;
};

function liveClinicExecutionState() {
  const auth = useAuthStore.getState();
  return {
    customerId: auth.customerId,
    userId: auth.user?.id ?? null,
    sessionEpoch: auth.sessionEpoch,
    database: clinicDatabaseManager.tryGetActive(),
    logoutInProgress: auth.logoutInProgress,
  };
}

/**
 * Snapshot the active clinic session before a clinical read or write.
 * Later asserts fail the operation if that snapshot is no longer current.
 */
export function captureClinicExecutionContext(): ClinicExecutionContext {
  const auth = useAuthStore.getState();
  const database = clinicDatabaseManager.tryGetActive();
  const managerCustomerId = clinicDatabaseManager.getActiveCustomerId();

  if (
    !auth.customerId ||
    !auth.user?.id ||
    auth.logoutInProgress ||
    !database ||
    !sameCustomerId(managerCustomerId, auth.customerId)
  ) {
    throw new ClinicContextChangedError();
  }

  return {
    customerId: auth.customerId,
    userId: auth.user.id,
    providerId: auth.user.id,
    database,
    sessionEpoch: auth.sessionEpoch,
  };
}

export function assertClinicExecutionContext(
  context: ClinicExecutionContext,
): void {
  if (!clinicExecutionContextMatches(context, liveClinicExecutionState())) {
    throw new ClinicContextChangedError();
  }
}
