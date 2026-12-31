import type { Database } from "@nozbe/watermelondb";

import {
  customerIdFromOperatorStoreKey,
  operatorIdFromOperatorStoreKey,
} from "./operatorStoreKey";
import { readActiveOperatorScope } from "./readActiveOperatorScope";

/**
 * Opens the live operator store so pending-work status can be established.
 * A sealed or foreign scope fails closed.
 */
export async function openOperatorClinicForInspection(
  storeKey: string,
  getOrOpen: (customerId: string) => Promise<Database>,
): Promise<Database> {
  const customerId = customerIdFromOperatorStoreKey(storeKey);
  const operatorId = operatorIdFromOperatorStoreKey(storeKey);
  const scope = readActiveOperatorScope();
  if (!customerId || !operatorId || !scope || scope.storeKey !== storeKey) {
    throw new Error(
      "Cannot establish pending-work status for a sealed clinic database.",
    );
  }

  return getOrOpen(customerId);
}
