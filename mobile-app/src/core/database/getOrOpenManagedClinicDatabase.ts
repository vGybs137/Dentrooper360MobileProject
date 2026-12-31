import type { Database } from "@nozbe/watermelondb";

import { captureClinicalDatabaseScope } from "./captureClinicalDatabaseScope";
import { openCapturedOperatorStore } from "./openCapturedOperatorStore";
import type { OpenClinicHandle } from "./openClinicHandle.types";
import type { ActiveOperatorScope } from "./readActiveOperatorScope";
import { sameOperatorScope } from "./sameOperatorScope";
import {
  withOperatorClinicLifecycleLock,
  type OperatorClinicLifecycleLease,
} from "./withOperatorClinicLifecycleLock";

type GetOrOpenContext = {
  exclusiveWipe: () => boolean;
  openDatabases: Map<string, OpenClinicHandle>;
  inFlightOpens: Map<string, Promise<Database>>;
  closeOpenHandle: (
    storeKey: string,
    generation?: number,
    lease?: OperatorClinicLifecycleLease,
  ) => Promise<void>;
  notify: () => void;
};

function inFlightOpenKey(scope: ActiveOperatorScope): string {
  return `${scope.storeKey}|${scope.sessionEpoch}|${scope.generation}`;
}

async function getOrOpenManagedClinicDatabaseUnlocked(
  context: GetOrOpenContext,
  captured: ActiveOperatorScope,
  lease: OperatorClinicLifecycleLease,
): Promise<Database> {
  if (context.exclusiveWipe()) {
    throw new Error(
      "Clinic database opens are suspended while local data is being cleared.",
    );
  }

  const existing = context.openDatabases.get(captured.storeKey);
  if (existing && sameOperatorScope(existing.scope, captured)) {
    return existing.database;
  }
  if (existing) {
    await context.closeOpenHandle(
      captured.storeKey,
      existing.scope.generation,
      lease,
    );
  }

  const flightKey = inFlightOpenKey(captured);
  const inFlight = context.inFlightOpens.get(flightKey);
  if (inFlight) {
    return inFlight;
  }

  const openPromise = openCapturedOperatorStore(
    {
      isExclusiveWipe: context.exclusiveWipe,
      openDatabases: context.openDatabases,
      notify: context.notify,
    },
    captured,
    lease,
  ).finally(() => {
    if (context.inFlightOpens.get(flightKey) === openPromise) {
      context.inFlightOpens.delete(flightKey);
    }
  });

  context.inFlightOpens.set(flightKey, openPromise);
  return openPromise;
}

/** Opens or reuses one operator database under the per-store lifecycle lock. */
export async function getOrOpenManagedClinicDatabase(
  context: GetOrOpenContext,
  customerId: string,
  lease?: OperatorClinicLifecycleLease,
): Promise<Database> {
  if (context.exclusiveWipe()) {
    throw new Error(
      "Clinic database opens are suspended while local data is being cleared.",
    );
  }

  const captured = captureClinicalDatabaseScope(customerId);
  return withOperatorClinicLifecycleLock(
    captured.storeKey,
    (held) => getOrOpenManagedClinicDatabaseUnlocked(context, captured, held),
    lease,
  );
}
