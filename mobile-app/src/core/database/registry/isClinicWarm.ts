import { canonicalCustomerId, canonicalOperatorId } from "@/shared";

import { readSavedOperatorIdentity } from "../readSavedOperatorIdentity";
import { lookupClinicRegistryEntry } from "./lookupClinicRegistryEntry";

export async function isClinicWarm(
  customerId: string,
  operatorId?: string | null,
): Promise<boolean> {
  const id = canonicalCustomerId(customerId);
  const saved = readSavedOperatorIdentity();
  const resolvedOperatorId =
    canonicalOperatorId(operatorId) ??
    (saved?.customerId === id ? saved.operatorId : null);
  if (!id || !resolvedOperatorId) {
    return false;
  }

  const entry = await lookupClinicRegistryEntry(id, resolvedOperatorId);
  return entry?.isWarm === true && entry.operatorId === resolvedOperatorId;
}
