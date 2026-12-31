import { canonicalCustomerId } from "@/shared";

import {
  readActiveOperatorScope,
  type ActiveOperatorScope,
} from "./readActiveOperatorScope";

/** Captures the live clinical scope or throws. Callers revalidate after awaits. */
export function captureClinicalDatabaseScope(
  customerId: string,
): ActiveOperatorScope {
  const id = canonicalCustomerId(customerId);
  if (!id) {
    throw new Error("customerId is required to open a clinic database.");
  }

  const scope = readActiveOperatorScope();
  if (!scope || scope.customerId !== id) {
    throw new Error(
      "A signed-in operator is required to open a clinical database.",
    );
  }

  return scope;
}
